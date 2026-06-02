using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace MitreSimulator
{
    internal static class AtomicRunner
    {
        private const string ModulePath =
            @"C:\AtomicRedTeam\invoke-atomicredteam\Invoke-AtomicRedTeam.psd1";
        private const string AtomicsPath = @"C:\AtomicRedTeam\atomics";
        private const string UnsignedHost = "AtomicRun.exe";

        public static int Run(Options o)
        {
            if (o.Details)
                return OpenDetails(o.Technique);

            if (o.ClearOnly)
            {
                int c = Launch(o, CleanupStatements(o.Technique, o.TestNumber), "Tozalash");
                RunLog.Remove(o.Technique, o.TestNumber);
                return c;
            }

            if (o.Prereqs)
                return Launch(o, PrereqStatements(o), "Talablarni tayyorlash");

            int code = Launch(o, RunStatements(o), "Ishga tushirish");
            if (code >= 0)
                RunLog.Append(o);
            return code;
        }

        private static int OpenDetails(string technique)
        {
            string md = Path.Combine(AtomicsPath, technique, technique + ".md");
            if (!File.Exists(md))
            {
                Console.Error.WriteLine($"[!] Tavsif fayli topilmadi: {md}");
                return 2;
            }

            Console.WriteLine($"[*] Ochilmoqda (Notepad): {md}");
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "notepad.exe",
                    Arguments = "\"" + md + "\"",
                    UseShellExecute = true
                });
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[!] Notepad ochishda xato: " + ex.Message);
                return 1;
            }
        }

        public static int CleanupAll()
        {
            var entries = RunLog.ReadAll();
            if (entries.Count == 0)
            {
                Console.WriteLine("[*] Tozalanadigan narsa yo'q (log bo'sh).");
                return 0;
            }

            Console.WriteLine($"[*] {entries.Count} ta yozuv tozalanadi  ({RunLog.FilePath})");

            int i = 0;
            foreach (var e in entries)
            {
                i++;
                string label = e.Technique + (e.TestNumber.HasValue ? " tn=" + e.TestNumber : "");
                Console.WriteLine();
                Console.WriteLine($"[{i}/{entries.Count}] Tozalanmoqda: {label}");

                var o = new Options { Technique = e.Technique, TestNumber = e.TestNumber };
                Launch(o, CleanupStatements(e.Technique, e.TestNumber), "Tozalash");
            }

            RunLog.Clear();
            Console.WriteLine();
            Console.WriteLine("[*] Hammasi tozalandi va log bo'shatildi.");
            return 0;
        }

        private static int Launch(Options o, List<string> statements, string actionLabel)
        {
            if (!File.Exists(ModulePath))
            {
                Console.Error.WriteLine($"[!] Atomic Red Team moduli topilmadi:\n    {ModulePath}");
                Console.Error.WriteLine("    O'rnatish: https://github.com/redcanaryco/invoke-atomicredteam");
                return -1;
            }

            string publicDir = Environment.GetEnvironmentVariable("PUBLIC") ?? @"C:\Users\Public";
            string hostExe;
            string deliver;
            string ps1 = null;

            if (o.Unsign)
            {
                hostExe = FindUnsignedHost(publicDir);
                if (hostExe == null)
                {
                    Console.Error.WriteLine($"[!] {UnsignedHost} topilmadi. Uni dastur yoniga,");
                    Console.Error.WriteLine($"    joriy papkaga yoki {publicDir} ga qo'ying.");
                    return -1;
                }

                string script = string.Join("; ", statements);
                deliver = o.User ? script : "\"" + script + "\"";
            }
            else
            {
                string sourcePwsh = Path.Combine(Environment.SystemDirectory,
                    "WindowsPowerShell", "v1.0", "powershell.exe");
                if (!File.Exists(sourcePwsh))
                {
                    Console.Error.WriteLine($"[!] powershell.exe topilmadi: {sourcePwsh}");
                    return -1;
                }

                hostExe = Path.Combine(publicDir, o.Technique + ".exe");
                try
                {
                    if (File.Exists(hostExe)) File.Delete(hostExe);
                    File.Copy(sourcePwsh, hostExe, true);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[!] Nusxalashda xato ({hostExe}): {ex.Message}");
                    return -1;
                }

                CleanupOldScripts(publicDir);
                ps1 = Path.Combine(publicDir, "mitre_sim_" + Guid.NewGuid().ToString("N") + ".ps1");
                File.WriteAllText(ps1, string.Join(Environment.NewLine, statements), new UTF8Encoding(false));

                deliver = o.User
                    ? $"-NoProfile -ExecutionPolicy Bypass -File {ps1}"
                    : $"-NoProfile -ExecutionPolicy Bypass -File \"{ps1}\"";
            }

            string sel = o.TestNumber.HasValue ? $" -TestNumbers {o.TestNumber.Value}" : "";
            Console.WriteLine();
            Console.WriteLine($"[*] Amal     : {actionLabel}");
            Console.WriteLine($"[*] Host     : {hostExe}{(o.Unsign ? "  (UNSIGNED - nusxa qilinmadi)" : "  (powershell nusxasi)")}");
            Console.WriteLine($"[*] Yetkazish: {(o.Unsign ? "to'g'ridan-to'g'ri buyruq (argument, hammasi bittada)" : "-File (.ps1)")}");
            Console.WriteLine($"[*] Rejim    : {(o.User ? "oddiy/cheklangan user (Basic User token)" : "admin (high integrity)")}");
            Console.WriteLine($"[*] Buyruq   : Invoke-AtomicTest {o.Technique}{sel}");
            Console.WriteLine();

            try
            {
                return o.User ? RunDeElevated(hostExe, deliver) : RunDirect(hostExe, deliver);
            }
            finally
            {
                if (ps1 != null && !o.User) { try { File.Delete(ps1); } catch { } }
            }
        }

        private static string FindUnsignedHost(string publicDir)
        {
            string[] candidates =
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, UnsignedHost),
                Path.Combine(Environment.CurrentDirectory, UnsignedHost),
                Path.Combine(publicDir, UnsignedHost)
            };
            foreach (var c in candidates)
                if (File.Exists(c)) return c;
            return null;
        }

        private static int RunDirect(string exe, string deliver)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = deliver,
                UseShellExecute = false
            };
            using (var p = Process.Start(psi))
            {
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        private static int RunDeElevated(string exe, string deliver)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "runas.exe",
                Arguments = $"/trustlevel:0x20000 \"{exe} {deliver}\"",
                UseShellExecute = false
            };
            using (var p = Process.Start(psi))
            {
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        private static void CleanupOldScripts(string dir)
        {
            try
            {
                foreach (var f in Directory.GetFiles(dir, "mitre_sim_*.ps1"))
                {
                    try { File.Delete(f); } catch { }
                }
            }
            catch { }
        }

        private static List<string> RunStatements(Options o)
        {
            string sel = Sel(o.TestNumber);
            var s = BaseStatements();
            s.Add(BannerStmt($"Talablarni tayyorlash: {o.Technique}{sel}"));
            s.Add($"Invoke-AtomicTest {o.Technique}{sel} -GetPrereqs");
            string what = o.TestNumber.HasValue
                ? $"{o.Technique} test #{o.TestNumber.Value}"
                : $"{o.Technique} (barcha testlar birma-bir)";
            s.Add(BannerStmt($"Ishga tushirilmoqda: {what}"));
            s.Add($"Invoke-AtomicTest {o.Technique}{sel}");
            return s;
        }

        private static List<string> PrereqStatements(Options o)
        {
            string sel = Sel(o.TestNumber);
            var s = BaseStatements();
            s.Add(BannerStmt($"Talablarni tayyorlash: {o.Technique}{sel}"));
            s.Add($"Invoke-AtomicTest {o.Technique}{sel} -GetPrereqs");
            return s;
        }

        private static List<string> CleanupStatements(string technique, int? tn)
        {
            string sel = Sel(tn);
            var s = BaseStatements();
            s.Add(BannerStmt($"Tozalash: {technique}{sel}"));
            s.Add($"Invoke-AtomicTest {technique}{sel} -Cleanup");
            return s;
        }

        private static List<string> BaseStatements()
        {
            return new List<string>
            {
                "$ErrorActionPreference = 'Continue'",
                $"Import-Module '{ModulePath}' -Force",
                "Write-Host ('[*] Bajarayotgan jarayon: ' + [System.Diagnostics.Process]::GetCurrentProcess().MainModule.FileName) -ForegroundColor Yellow"
            };
        }

        private static string BannerStmt(string text)
        {
            string safe = (text ?? "").Replace("'", "''");
            return $"Write-Host '==== {safe} ====' -ForegroundColor Cyan";
        }

        private static string Sel(int? tn)
        {
            return tn.HasValue ? $" -TestNumbers {tn.Value}" : "";
        }
    }
}

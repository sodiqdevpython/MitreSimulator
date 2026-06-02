using System;
using System.Collections.Generic;

namespace MitreSimulator
{
    internal static class Repl
    {
        public static void Run(IReadOnlyList<string> techniques)
        {
            PrintBanner(techniques.Count);

            while (true)
            {
                string line;
                try
                {
                    line = ConsoleInput.ReadCommand(techniques);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("[!] " + ex.Message);
                    return;
                }

                if (line == null) return;
                line = line.Trim();
                if (line.Length == 0) continue;

                string lower = line.ToLowerInvariant();
                if (lower == "exit" || lower == "quit" || lower == "q") return;
                if (lower == "help" || lower == "?") { PrintHelp(); continue; }
                if (lower == "cls") { TryClear(); continue; }

                if (lower == "clear" || lower == "-clear" || lower == "--clear")
                {
                    AtomicRunner.CleanupAll();
                    Console.WriteLine();
                    continue;
                }

                Options o = ArgParser.ParseLine(line);
                if (o.Error != null)
                {
                    Console.Error.WriteLine("[!] " + o.Error);
                    continue;
                }
                if (string.IsNullOrEmpty(o.Technique))
                {
                    Console.Error.WriteLine("[!] Texnika ID topilmadi. Misol: T1496  (yordam: help)");
                    continue;
                }

                AtomicRunner.Run(o);
                Console.WriteLine();
            }
        }

        private static void TryClear()
        {
            try { Console.Clear(); } catch { }
        }

        private static void PrintBanner(int count)
        {
            Console.WriteLine("====================================================");
            Console.WriteLine("  MitreSimulator - Atomic Red Team launcher (LAB ONLY)");
            Console.WriteLine($"  {count} ta texnika yuklandi (list.txt)");
            Console.WriteLine("  Yozing: T...  (Tab: tanlash, Enter: ishga tushirish)");
            Console.WriteLine("  Yordam: help   |   Chiqish: exit");
            Console.WriteLine("====================================================");
            Console.WriteLine();
        }

        public static void PrintHelp()
        {
            Console.WriteLine();
            Console.WriteLine("Foydalanish:");
            Console.WriteLine("  T1496            import -> prereqs -> ishga tushirish (avtomatik tozalanMAYDI)");
            Console.WriteLine("  T1496 tn=2       faqat 2-test");
            Console.WriteLine("  T1496 -user      admin emas, cheklangan (Basic User) jarayonda");
            Console.WriteLine("  T1496 -unsign    powershell nusxalamaydi; AtomicRun.exe orqali (to'g'ridan-to'g'ri buyruq)");
            Console.WriteLine("  T1496 --details  tegishli .md faylni Notepad'da ochadi");
            Console.WriteLine("  T1496 --prereqs  faqat talablarni tayyorlaydi (ishga tushirmaydi)");
            Console.WriteLine("  T1496 -clear     faqat shu texnikani tozalaydi");
            Console.WriteLine();
            Console.WriteLine("  clear / -clear   logdagi BARCHA bajarilgan texnikalarni bittalab tozalaydi");
            Console.WriteLine("  exit / quit      chiqish");
            Console.WriteLine("  cls              ekranni tozalash");
            Console.WriteLine();
            Console.WriteLine("Tozalash: har run avtomatik tozalanmaydi — bajarilganlar logga yoziladi");
            Console.WriteLine($"  ({RunLog.FilePath}), 'clear' desangiz hammasi bittalab tozalanadi.");
            Console.WriteLine();
            Console.WriteLine("Har ishga tushishda powershell.exe -> C:\\Users\\Public\\<ID>.exe ga");
            Console.WriteLine("nusxalanadi va buyruq o'sha nusxa orqali beriladi (renamed-binary,");
            Console.WriteLine("MITRE T1036.003 emulyatsiyasi). Faqat o'z lab muhitingizda ishlating.");
            Console.WriteLine();
        }
    }
}

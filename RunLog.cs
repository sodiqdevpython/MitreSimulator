using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MitreSimulator
{
    internal class LogEntry
    {
        public string Technique;
        public int? TestNumber;
    }

    internal static class RunLog
    {
        public static string FilePath
        {
            get
            {
                string dir = Environment.GetEnvironmentVariable("PUBLIC") ?? @"C:\Users\Public";
                return Path.Combine(dir, "mitre_executed.txt");
            }
        }

        public static void Append(Options o)
        {
            string cmd = o.Technique + (o.TestNumber.HasValue ? " tn=" + o.TestNumber.Value : "");
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {cmd}";
            try { File.AppendAllText(FilePath, line + Environment.NewLine); }
            catch { }
        }

        public static List<LogEntry> ReadAll()
        {
            var list = new List<LogEntry>();
            if (!File.Exists(FilePath)) return list;

            foreach (var raw in File.ReadAllLines(FilePath))
            {
                var e = Parse(raw);
                if (e != null) list.Add(e);
            }

            return list
                .GroupBy(e => e.Technique + "|" + (e.TestNumber?.ToString() ?? "all"))
                .Select(g => g.First())
                .ToList();
        }

        public static void Remove(string technique, int? testNumber)
        {
            if (!File.Exists(FilePath)) return;

            var keep = new List<string>();
            foreach (var raw in File.ReadAllLines(FilePath))
            {
                var e = Parse(raw);
                bool match = e != null
                    && string.Equals(e.Technique, technique, StringComparison.OrdinalIgnoreCase)
                    && e.TestNumber == testNumber;
                if (!match) keep.Add(raw);
            }
            try { File.WriteAllLines(FilePath, keep); }
            catch { }
        }

        public static void Clear()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch { }
        }

        private static LogEntry Parse(string raw)
        {
            if (raw == null) return null;
            string line = raw.Trim();
            if (line.Length == 0) return null;

            string cmd = line.Contains("|") ? line.Substring(line.IndexOf('|') + 1).Trim() : line;
            var parts = cmd.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !ArgParser.IsValidTechnique(parts[0])) return null;

            var e = new LogEntry { Technique = parts[0].ToUpperInvariant() };
            foreach (var p in parts.Skip(1))
            {
                if (p.StartsWith("tn=", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(p.Substring(3), out int n))
                    e.TestNumber = n;
            }
            return e;
        }
    }
}

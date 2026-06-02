using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MitreSimulator
{
    internal static class TechniqueList
    {
        private const string FileName = "list.txt";

        public static List<string> Load()
        {
            foreach (var path in CandidatePaths())
            {
                if (File.Exists(path))
                    return Read(path);
            }
            return new List<string>();
        }

        private static IEnumerable<string> CandidatePaths()
        {
            yield return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FileName);
            yield return Path.Combine(Environment.CurrentDirectory, FileName);

            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (int i = 0; i < 4 && dir != null; i++)
            {
                yield return Path.Combine(dir.FullName, FileName);
                dir = dir.Parent;
            }
        }

        private static List<string> Read(string path)
        {
            return File.ReadAllLines(path)
                .Select(l => l.Trim().TrimStart('﻿'))
                .Where(l => l.Length > 0 && !l.StartsWith("#"))
                .Distinct()
                .OrderBy(l => l, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}

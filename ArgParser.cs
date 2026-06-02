using System;
using System.Text.RegularExpressions;

namespace MitreSimulator
{
    internal static class ArgParser
    {
        private static readonly Regex TechniqueRegex =
            new Regex(@"^T\d{4}(\.\d{3})?$", RegexOptions.IgnoreCase);

        public static bool IsValidTechnique(string s)
        {
            return !string.IsNullOrWhiteSpace(s) && TechniqueRegex.IsMatch(s);
        }

        public static Options ParseLine(string line)
        {
            var tokens = (line ?? string.Empty)
                .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return Parse(tokens);
        }

        public static Options Parse(string[] args)
        {
            var o = new Options();

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string lower = a.ToLowerInvariant();

                if (o.Technique == null && IsValidTechnique(a))
                {
                    o.Technique = a.ToUpperInvariant();
                    continue;
                }

                switch (lower)
                {
                    case "-h":
                    case "--help":
                        o.ShowHelp = true;
                        break;

                    case "-user":
                    case "--user":
                        o.User = true;
                        break;

                    case "-unsign":
                    case "--unsign":
                        o.Unsign = true;
                        break;

                    case "-clear":
                    case "--clear":
                    case "-cleanup":
                    case "--cleanup":
                    case "-c":
                        o.ClearOnly = true;
                        break;

                    case "--details":
                    case "-d":
                        o.Details = true;
                        break;

                    case "--prereqs":
                    case "-p":
                        o.Prereqs = true;
                        break;

                    case "-tn":
                    case "-testnumbers":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int n1))
                        {
                            o.TestNumber = n1;
                            i++;
                        }
                        else
                        {
                            o.Error = $"'{a}' dan keyin test raqami kerak (masalan: {a} 2)";
                        }
                        break;

                    default:
                        if (lower.StartsWith("tn=") || lower.StartsWith("--tn="))
                        {
                            string val = a.Substring(a.IndexOf('=') + 1);
                            if (int.TryParse(val, out int n2))
                                o.TestNumber = n2;
                            else
                                o.Error = $"Noto'g'ri test raqami: '{val}'";
                        }
                        else
                        {
                            o.Error = $"Noma'lum argument: '{a}'";
                        }
                        break;
                }
            }

            return o;
        }
    }
}

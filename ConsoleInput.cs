using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MitreSimulator
{
    internal static class ConsoleInput
    {
        private const string Prompt = "ART> ";
        private const int MaxShow = 8;

        public static string ReadCommand(IReadOnlyList<string> candidates)
        {
            if (Console.IsInputRedirected)
            {
                Console.Write(Prompt);
                return Console.ReadLine();
            }

            var buffer = new StringBuilder();
            int sel = -1;

            Console.Write(Prompt);
            Console.WriteLine();
            int promptRow = Console.CursorTop - 1;
            Console.SetCursorPosition(Prompt.Length, promptRow);

            while (true)
            {
                string token = CurrentToken(buffer.ToString());
                var matches = ComputeMatches(candidates, token);
                if (sel >= matches.Count) sel = matches.Count - 1;

                Render(buffer.ToString(), matches, sel, promptRow);

                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    if (sel >= 0 && sel < matches.Count)
                        ReplaceToken(buffer, matches[sel]);
                    ClearLineAt(promptRow + 1);
                    Console.SetCursorPosition(0, promptRow + 1);
                    return buffer.ToString();
                }
                else if (key.Key == ConsoleKey.Tab)
                {
                    if (matches.Count > 0)
                    {
                        int idx = sel < 0 ? 0 : sel;
                        ReplaceToken(buffer, matches[idx]);
                        sel = -1;
                    }
                }
                else if (key.Key == ConsoleKey.DownArrow)
                {
                    if (matches.Count > 0)
                        sel = sel < 0 ? 0 : (sel + 1) % matches.Count;
                }
                else if (key.Key == ConsoleKey.UpArrow)
                {
                    if (matches.Count > 0)
                        sel = sel < 0 ? matches.Count - 1 : (sel - 1 + matches.Count) % matches.Count;
                }
                else if (key.Key == ConsoleKey.Backspace)
                {
                    if (buffer.Length > 0) buffer.Length--;
                    sel = -1;
                }
                else if (key.Key == ConsoleKey.Escape)
                {
                    buffer.Clear();
                    sel = -1;
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    buffer.Append(key.KeyChar);
                    sel = -1;
                }
            }
        }

        private static string CurrentToken(string s)
        {
            return s.Contains(" ") ? null : s;
        }

        private static List<string> ComputeMatches(IReadOnlyList<string> cands, string token)
        {
            if (token == null) return new List<string>();
            if (token.Length == 0) return cands.Take(50).ToList();
            return cands
                .Where(c => c.StartsWith(token, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private static void ReplaceToken(StringBuilder buffer, string value)
        {
            buffer.Clear();
            buffer.Append(value);
        }

        private static void Render(string text, List<string> matches, int sel, int promptRow)
        {
            ClearLineAt(promptRow);
            Console.Write(Prompt + text);

            ClearLineAt(promptRow + 1);
            if (matches.Count > 0)
            {
                Console.Write("  ");
                int col = 2;
                int width = Math.Max(20, Console.WindowWidth - 1);
                int shown = 0;

                for (int i = 0; i < matches.Count && shown < MaxShow; i++)
                {
                    string item = " " + matches[i] + " ";
                    if (col + item.Length + 4 >= width) break;

                    if (i == sel)
                    {
                        Console.BackgroundColor = ConsoleColor.Cyan;
                        Console.ForegroundColor = ConsoleColor.Black;
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                    }
                    Console.Write(item);
                    Console.ResetColor();
                    Console.Write(" ");
                    col += item.Length + 1;
                    shown++;
                }

                if (matches.Count > shown)
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write($"(+{matches.Count - shown})");
                    Console.ResetColor();
                }
            }

            Console.SetCursorPosition(Prompt.Length + text.Length, promptRow);
        }

        private static void ClearLineAt(int row)
        {
            if (row < 0) row = 0;
            Console.SetCursorPosition(0, row);
            Console.Write(new string(' ', Math.Max(0, Console.WindowWidth - 1)));
            Console.SetCursorPosition(0, row);
        }
    }
}

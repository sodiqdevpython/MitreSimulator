using System;

namespace MitreSimulator
{
    internal class Program
    {
        static int Main(string[] args)
        {
            try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }

            try
            {
                Options o = ArgParser.Parse(args);

                if (o.ShowHelp)
                {
                    Repl.PrintHelp();
                    return 0;
                }

                if (o.ClearOnly && string.IsNullOrEmpty(o.Technique))
                    return AtomicRunner.CleanupAll();

                if (!string.IsNullOrEmpty(o.Technique))
                {
                    if (o.Error != null)
                    {
                        Console.Error.WriteLine("[!] " + o.Error);
                        return 1;
                    }
                    return AtomicRunner.Run(o);
                }

                var techniques = TechniqueList.Load();
                if (techniques.Count == 0)
                    Console.Error.WriteLine("[!] Ogohlantirish: list.txt topilmadi yoki bo'sh — autocomplete ishlamaydi.");

                Repl.Run(techniques);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[!] Xato: " + ex.Message);
                return 1;
            }
        }
    }
}

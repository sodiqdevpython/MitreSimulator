namespace MitreSimulator
{
    internal class Options
    {
        public string Technique { get; set; }
        public int? TestNumber { get; set; }
        public bool User { get; set; }
        public bool Unsign { get; set; }
        public bool ClearOnly { get; set; }
        public bool Details { get; set; }
        public bool Prereqs { get; set; }
        public bool ShowHelp { get; set; }
        public string Error { get; set; }
    }
}

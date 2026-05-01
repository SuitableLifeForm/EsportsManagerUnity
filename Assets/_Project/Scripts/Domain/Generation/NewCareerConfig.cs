namespace EsportsManager.Domain.Generation
{
    public sealed class NewCareerConfig
    {
        public NewCareerConfig(string careerName, int startingSeason, int seed)
        {
            CareerName = careerName;
            StartingSeason = startingSeason;
            Seed = seed;
        }

        public string CareerName { get; }
        public int StartingSeason { get; }
        public int Seed { get; }
    }
}

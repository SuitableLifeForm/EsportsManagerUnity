namespace EsportsManager.Domain.Save
{
    public sealed class CareerState
    {
        public CareerState(string careerName, int currentSeason, int seed)
        {
            CareerName = careerName;
            CurrentSeason = currentSeason;
            Seed = seed;
        }

        public string CareerName { get; }
        public int CurrentSeason { get; }
        public int Seed { get; }
    }
}

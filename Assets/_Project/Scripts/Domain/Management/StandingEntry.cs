namespace EsportsManager.Domain.Management
{
    public sealed class StandingEntry
    {
        public StandingEntry(string organizationId, int seriesWins, int seriesLosses, int gameWins, int gameLosses)
        {
            OrganizationId = organizationId;
            SeriesWins = seriesWins;
            SeriesLosses = seriesLosses;
            GameWins = gameWins;
            GameLosses = gameLosses;
        }

        public string OrganizationId { get; }
        public int SeriesWins { get; }
        public int SeriesLosses { get; }
        public int GameWins { get; }
        public int GameLosses { get; }
        public int GameDifferential => GameWins - GameLosses;
    }
}


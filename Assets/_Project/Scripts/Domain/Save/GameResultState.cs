namespace EsportsManager.Domain.Save
{
    public sealed class GameResultState
    {
        public GameResultState(
            int gameIndex,
            string winnerOrganizationId,
            int simulationSeed,
            TeamLineupState teamALineup,
            TeamLineupState teamBLineup,
            DraftResultState draftResult)
        {
            GameIndex = gameIndex;
            WinnerOrganizationId = winnerOrganizationId;
            SimulationSeed = simulationSeed;
            TeamALineup = teamALineup;
            TeamBLineup = teamBLineup;
            DraftResult = draftResult;
        }

        public int GameIndex { get; }
        public string WinnerOrganizationId { get; }
        public int SimulationSeed { get; }
        public TeamLineupState TeamALineup { get; }
        public TeamLineupState TeamBLineup { get; }
        public DraftResultState DraftResult { get; }
    }
}


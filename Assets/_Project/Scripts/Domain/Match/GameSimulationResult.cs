namespace EsportsManager.Domain.Match
{
    public sealed class GameSimulationResult
    {
        public GameSimulationResult(
            string organizationAId,
            string organizationBId,
            string winnerOrganizationId,
            float simTime,
            int steps)
        {
            OrganizationAId = organizationAId;
            OrganizationBId = organizationBId;
            WinnerOrganizationId = winnerOrganizationId;
            SimTime = simTime;
            Steps = steps;
        }

        public string OrganizationAId { get; }
        public string OrganizationBId { get; }
        public string WinnerOrganizationId { get; }
        public float SimTime { get; }
        public int Steps { get; }
    }
}


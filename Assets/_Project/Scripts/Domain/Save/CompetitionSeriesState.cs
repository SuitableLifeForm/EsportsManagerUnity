namespace EsportsManager.Domain.Save
{
    public sealed class CompetitionSeriesState
    {
        public CompetitionSeriesState(int scheduledDay, string organizationAId, string organizationBId, bool resolved, SeriesResultState result)
        {
            ScheduledDay = scheduledDay;
            OrganizationAId = organizationAId;
            OrganizationBId = organizationBId;
            Resolved = resolved;
            Result = result;
        }

        public int ScheduledDay { get; }
        public string OrganizationAId { get; }
        public string OrganizationBId { get; }
        public bool Resolved { get; }
        public SeriesResultState Result { get; }
    }
}


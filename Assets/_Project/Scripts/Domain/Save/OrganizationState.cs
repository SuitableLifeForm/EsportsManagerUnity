namespace EsportsManager.Domain.Save
{
    public sealed class OrganizationState
    {
        public OrganizationState(string id, string displayName, string shortName)
        {
            Id = id;
            DisplayName = displayName;
            ShortName = shortName;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string ShortName { get; }
    }
}

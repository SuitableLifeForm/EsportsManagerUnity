using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Save
{
    public sealed class DraftResultState
    {
        public DraftResultState(
            string organizationAId,
            string organizationBId,
            IEnumerable<PlayerHeroAssignmentState> teamPicks,
            IEnumerable<DraftPickEventState> pickEvents,
            int draftSeed)
        {
            OrganizationAId = organizationAId;
            OrganizationBId = organizationBId;
            TeamPicks = teamPicks?.ToList() ?? throw new ArgumentNullException(nameof(teamPicks));
            PickEvents = pickEvents?.ToList() ?? throw new ArgumentNullException(nameof(pickEvents));
            DraftSeed = draftSeed;
        }

        public string OrganizationAId { get; }
        public string OrganizationBId { get; }
        public IReadOnlyList<PlayerHeroAssignmentState> TeamPicks { get; }
        public IReadOnlyList<DraftPickEventState> PickEvents { get; }
        public int DraftSeed { get; }
    }
}


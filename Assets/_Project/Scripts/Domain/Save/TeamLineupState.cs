using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Save
{
    public sealed class TeamLineupState
    {
        public TeamLineupState(string organizationId, IEnumerable<PlayerHeroAssignmentState> assignments)
        {
            OrganizationId = organizationId;
            Assignments = assignments?.ToList() ?? throw new ArgumentNullException(nameof(assignments));
        }

        public string OrganizationId { get; }
        public IReadOnlyList<PlayerHeroAssignmentState> Assignments { get; }
    }
}


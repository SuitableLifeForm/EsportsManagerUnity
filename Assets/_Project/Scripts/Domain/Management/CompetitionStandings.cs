using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Management
{
    public sealed class CompetitionStandings
    {
        public CompetitionStandings(string competitionId, IEnumerable<StandingEntry> entries)
        {
            CompetitionId = competitionId;
            Entries = entries?.ToList() ?? throw new ArgumentNullException(nameof(entries));
        }

        public string CompetitionId { get; }
        public IReadOnlyList<StandingEntry> Entries { get; }
    }
}


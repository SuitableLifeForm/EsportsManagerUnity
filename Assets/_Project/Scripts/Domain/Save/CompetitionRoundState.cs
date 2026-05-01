using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Save
{
    public sealed class CompetitionRoundState
    {
        public CompetitionRoundState(int roundNumber, IEnumerable<CompetitionSeriesState> series)
        {
            RoundNumber = roundNumber;
            Series = series?.ToList() ?? throw new ArgumentNullException(nameof(series));
        }

        public int RoundNumber { get; }
        public IReadOnlyList<CompetitionSeriesState> Series { get; }
    }
}


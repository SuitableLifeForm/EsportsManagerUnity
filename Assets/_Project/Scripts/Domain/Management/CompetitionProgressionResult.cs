using System;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Management
{
    public sealed class CompetitionProgressionResult
    {
        public CompetitionProgressionResult(
            CompetitionState updatedCompetition,
            CompetitionStandings standings,
            int? resolvedRoundNumber,
            bool isCompetitionFinished)
        {
            UpdatedCompetition = updatedCompetition ?? throw new ArgumentNullException(nameof(updatedCompetition));
            Standings = standings ?? throw new ArgumentNullException(nameof(standings));
            ResolvedRoundNumber = resolvedRoundNumber;
            IsCompetitionFinished = isCompetitionFinished;
        }

        public CompetitionState UpdatedCompetition { get; }
        public CompetitionStandings Standings { get; }
        public int? ResolvedRoundNumber { get; }
        public bool IsCompetitionFinished { get; }
    }
}


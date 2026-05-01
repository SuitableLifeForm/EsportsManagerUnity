using System;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;

namespace EsportsManager.Application.Progression
{
    public sealed class WorldProgressionResult
    {
        public WorldProgressionResult(
            SaveWorld updatedWorld,
            CompetitionState updatedCompetition,
            CompetitionStandings standings,
            int? resolvedRoundNumber,
            bool isCompetitionFinished)
        {
            UpdatedWorld = updatedWorld ?? throw new ArgumentNullException(nameof(updatedWorld));
            UpdatedCompetition = updatedCompetition ?? throw new ArgumentNullException(nameof(updatedCompetition));
            Standings = standings ?? throw new ArgumentNullException(nameof(standings));
            ResolvedRoundNumber = resolvedRoundNumber;
            IsCompetitionFinished = isCompetitionFinished;
        }

        public SaveWorld UpdatedWorld { get; }
        public CompetitionState UpdatedCompetition { get; }
        public CompetitionStandings Standings { get; }
        public int? ResolvedRoundNumber { get; }
        public bool IsCompetitionFinished { get; }
    }
}


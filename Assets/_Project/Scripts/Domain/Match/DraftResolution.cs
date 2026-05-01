using System;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Match
{
    public sealed class DraftResolution
    {
        public DraftResolution(DraftResultState draftResult, TeamLineupState teamALineup, TeamLineupState teamBLineup)
        {
            DraftResult = draftResult ?? throw new ArgumentNullException(nameof(draftResult));
            TeamALineup = teamALineup ?? throw new ArgumentNullException(nameof(teamALineup));
            TeamBLineup = teamBLineup ?? throw new ArgumentNullException(nameof(teamBLineup));
        }

        public DraftResultState DraftResult { get; }
        public TeamLineupState TeamALineup { get; }
        public TeamLineupState TeamBLineup { get; }
    }
}


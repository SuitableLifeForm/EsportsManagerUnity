using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Save
{
    public sealed class CompetitionState
    {
        public CompetitionState(
            string id,
            string name,
            string seasonId,
            string competitionType,
            string formatId,
            int bestOf,
            string resolutionType,
            IEnumerable<string> tiebreakOrder,
            IEnumerable<string> participantOrganizationIds,
            int totalRounds,
            IEnumerable<CompetitionRoundState> schedule)
        {
            Id = id;
            Name = name;
            SeasonId = seasonId;
            CompetitionType = competitionType;
            FormatId = formatId;
            BestOf = bestOf;
            ResolutionType = resolutionType;
            TiebreakOrder = tiebreakOrder?.ToList() ?? throw new ArgumentNullException(nameof(tiebreakOrder));
            ParticipantOrganizationIds = participantOrganizationIds?.ToList() ?? throw new ArgumentNullException(nameof(participantOrganizationIds));
            TotalRounds = totalRounds;
            Schedule = schedule?.ToList() ?? throw new ArgumentNullException(nameof(schedule));
        }

        public string Id { get; }
        public string Name { get; }
        public string SeasonId { get; }
        public string CompetitionType { get; }
        public string FormatId { get; }
        public int BestOf { get; }
        public string ResolutionType { get; }
        public IReadOnlyList<string> TiebreakOrder { get; }
        public IReadOnlyList<string> ParticipantOrganizationIds { get; }
        public int TotalRounds { get; }
        public IReadOnlyList<CompetitionRoundState> Schedule { get; }
    }
}


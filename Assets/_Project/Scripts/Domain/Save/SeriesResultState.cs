using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Save
{
    public sealed class SeriesResultState
    {
        public SeriesResultState(
            string organizationAId,
            string organizationBId,
            string winnerOrganizationId,
            string loserOrganizationId,
            int organizationAGameWins,
            int organizationBGameWins,
            int bestOf,
            IEnumerable<GameResultState> gameResults)
        {
            OrganizationAId = organizationAId;
            OrganizationBId = organizationBId;
            WinnerOrganizationId = winnerOrganizationId;
            LoserOrganizationId = loserOrganizationId;
            OrganizationAGameWins = organizationAGameWins;
            OrganizationBGameWins = organizationBGameWins;
            BestOf = bestOf;
            GameResults = gameResults?.ToList() ?? throw new ArgumentNullException(nameof(gameResults));
        }

        public string OrganizationAId { get; }
        public string OrganizationBId { get; }
        public string WinnerOrganizationId { get; }
        public string LoserOrganizationId { get; }
        public int OrganizationAGameWins { get; }
        public int OrganizationBGameWins { get; }
        public int BestOf { get; }
        public IReadOnlyList<GameResultState> GameResults { get; }
    }
}


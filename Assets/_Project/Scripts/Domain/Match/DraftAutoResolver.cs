using System;
using System.Collections.Generic;

namespace EsportsManager.Domain.Match
{
    public sealed class DraftAutoResolver
    {
        private readonly AiDraftPickService ai;

        public DraftAutoResolver(AiDraftPickService ai)
        {
            this.ai = ai ?? throw new ArgumentNullException(nameof(ai));
        }

        public DraftResolution ResolveToCompletion(DraftSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            while (!session.IsComplete)
            {
                string heroId = ai.ChooseHeroId(session);
                session.SubmitPick(heroId);
            }

            var draftResult = session.BuildDraftResult();
            var (teamALineup, teamBLineup) = session.BuildTeamLineups();
            return new DraftResolution(draftResult, teamALineup, teamBLineup);
        }

        public void ProcessAiPicksUntilControlledTurn(DraftSession session, IReadOnlyCollection<string> controlledOrganizationIds)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (controlledOrganizationIds == null) throw new ArgumentNullException(nameof(controlledOrganizationIds));

            while (!session.IsComplete)
            {
                string currentOrg = session.CurrentPickerOrganizationId;
                if (!string.IsNullOrWhiteSpace(currentOrg) && ContainsOrganizationId(controlledOrganizationIds, currentOrg))
                {
                    return;
                }

                string heroId = ai.ChooseHeroId(session);
                session.SubmitPick(heroId);
            }
        }

        private static bool ContainsOrganizationId(IReadOnlyCollection<string> ids, string organizationId)
        {
            foreach (string id in ids)
            {
                if (string.Equals(id, organizationId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}


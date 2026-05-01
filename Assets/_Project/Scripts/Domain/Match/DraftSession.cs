using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Match
{
    public sealed class DraftSession
    {
        private static readonly int[] PickTeamOrder = { 0, 1, 1, 0, 0, 1 }; // A,B,B,A,A,B
        private const int PicksPerTeam = 3;
        private const int TotalPicks = 6;

        private readonly List<HeroDefinition> availableHeroes;
        private readonly HashSet<string> availableHeroIds;
        private readonly List<PlayerHeroAssignmentState> submittedPicks;
        private readonly List<DraftPickEventState> pickEvents;

        public DraftSession(
            string organizationAId,
            string organizationBId,
            IEnumerable<PlayerState> organizationAPlayers,
            IEnumerable<PlayerState> organizationBPlayers,
            IEnumerable<HeroDefinition> availableHeroes,
            int draftSeed)
        {
            OrganizationAId = organizationAId;
            OrganizationBId = organizationBId;
            OrganizationAPlayers = organizationAPlayers?.ToList() ?? throw new ArgumentNullException(nameof(organizationAPlayers));
            OrganizationBPlayers = organizationBPlayers?.ToList() ?? throw new ArgumentNullException(nameof(organizationBPlayers));
            this.availableHeroes = availableHeroes?.ToList() ?? throw new ArgumentNullException(nameof(availableHeroes));
            DraftSeed = draftSeed;

            availableHeroIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (HeroDefinition hero in this.availableHeroes)
            {
                if (hero == null || string.IsNullOrWhiteSpace(hero.Id))
                {
                    throw new ArgumentException("Available heroes must have non-empty IDs.");
                }

                availableHeroIds.Add(hero.Id);
            }

            submittedPicks = new List<PlayerHeroAssignmentState>(TotalPicks);
            pickEvents = new List<DraftPickEventState>(TotalPicks);

            ValidateCreation();
        }

        public string OrganizationAId { get; }
        public string OrganizationBId { get; }
        public IReadOnlyList<PlayerState> OrganizationAPlayers { get; }
        public IReadOnlyList<PlayerState> OrganizationBPlayers { get; }
        public int DraftSeed { get; }

        public int CurrentPickIndex { get; private set; }
        public bool IsComplete => CurrentPickIndex >= TotalPicks;

        public IReadOnlyList<HeroDefinition> AvailableHeroes => availableHeroes;
        public IReadOnlyList<PlayerHeroAssignmentState> SubmittedPicks => submittedPicks;
        public IReadOnlyList<DraftPickEventState> PickEvents => pickEvents;

        public string CurrentPickerOrganizationId
        {
            get
            {
                if (IsComplete) return "";
                return PickTeamOrder[CurrentPickIndex] == 0 ? OrganizationAId : OrganizationBId;
            }
        }

        public PlayerState CurrentPickPlayer
        {
            get
            {
                if (IsComplete) return null;

                bool isTeamA = PickTeamOrder[CurrentPickIndex] == 0;
                string orgId = isTeamA ? OrganizationAId : OrganizationBId;
                IReadOnlyList<PlayerState> players = isTeamA ? OrganizationAPlayers : OrganizationBPlayers;

                var pickedPlayers = new HashSet<string>(
                    submittedPicks
                        .Where(p => p != null && string.Equals(p.OrganizationId, orgId, StringComparison.Ordinal))
                        .Select(p => p.PlayerId),
                    StringComparer.Ordinal);

                foreach (PlayerState player in players)
                {
                    if (player != null
                        && !string.IsNullOrWhiteSpace(player.Id)
                        && !pickedPlayers.Contains(player.Id))
                    {
                        return player;
                    }
                }

                return null;
            }
        }

        public void SubmitPick(string heroId)
        {
            if (IsComplete)
            {
                throw new ArgumentException("Draft is already complete.");
            }

            if (string.IsNullOrWhiteSpace(heroId))
            {
                throw new ArgumentException("Hero ID is required.");
            }

            if (!availableHeroIds.Contains(heroId))
            {
                throw new ArgumentException($"Hero '{heroId}' is not available for picking.");
            }

            PlayerState player = CurrentPickPlayer;
            if (player == null || string.IsNullOrWhiteSpace(player.Id))
            {
                throw new ArgumentException("Current pick player is invalid.");
            }

            string organizationId = CurrentPickerOrganizationId;

            // Remove hero from pool (only mutation point)
            int idx = availableHeroes.FindIndex(h => h != null && string.Equals(h.Id, heroId, StringComparison.Ordinal));
            if (idx < 0)
            {
                // Shouldn't happen if availableHeroIds is correct, but keep error message consistent.
                throw new ArgumentException($"Hero '{heroId}' is not available for picking.");
            }

            availableHeroes.RemoveAt(idx);
            availableHeroIds.Remove(heroId);

            submittedPicks.Add(new PlayerHeroAssignmentState(organizationId, player.Id, heroId));
            pickEvents.Add(new DraftPickEventState(organizationId, player.Id, heroId));

            CurrentPickIndex++;
        }

        public DraftResultState BuildDraftResult()
        {
            if (!IsComplete)
            {
                throw new ArgumentException("Draft is not complete.");
            }

            return new DraftResultState(OrganizationAId, OrganizationBId, submittedPicks, pickEvents, DraftSeed);
        }

        public (TeamLineupState TeamALineup, TeamLineupState TeamBLineup) BuildTeamLineups()
        {
            if (!IsComplete)
            {
                throw new ArgumentException("Draft is not complete.");
            }

            var teamALineup = new TeamLineupState(
                OrganizationAId,
                submittedPicks
                    .Where(p => p != null && string.Equals(p.OrganizationId, OrganizationAId, StringComparison.Ordinal))
                    .Select(p => new PlayerHeroAssignmentState(OrganizationAId, p.PlayerId, p.HeroId))
                    .ToList());

            var teamBLineup = new TeamLineupState(
                OrganizationBId,
                submittedPicks
                    .Where(p => p != null && string.Equals(p.OrganizationId, OrganizationBId, StringComparison.Ordinal))
                    .Select(p => new PlayerHeroAssignmentState(OrganizationBId, p.PlayerId, p.HeroId))
                    .ToList());

            return (teamALineup, teamBLineup);
        }

        private void ValidateCreation()
        {
            if (string.IsNullOrWhiteSpace(OrganizationAId) || string.IsNullOrWhiteSpace(OrganizationBId))
            {
                throw new ArgumentException("Organization IDs are required.");
            }

            if (string.Equals(OrganizationAId, OrganizationBId, StringComparison.Ordinal))
            {
                throw new ArgumentException("Draft session cannot have the same organization for both sides.");
            }

            if (OrganizationAPlayers.Count < PicksPerTeam || OrganizationBPlayers.Count < PicksPerTeam)
            {
                throw new ArgumentException($"Each organization must have at least {PicksPerTeam} players for the fixed pick order.");
            }

            if (availableHeroes.Count < TotalPicks)
            {
                throw new ArgumentException($"Available heroes must contain at least {TotalPicks} heroes.");
            }
        }
    }
}


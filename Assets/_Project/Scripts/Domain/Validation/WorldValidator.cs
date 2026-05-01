using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Validation
{
    public sealed class WorldValidator
    {
        public WorldValidationResult Validate(SaveWorld world)
        {
            var errors = new List<string>();

            if (world == null)
            {
                errors.Add("World is required.");
                return new WorldValidationResult(errors);
            }

            ValidateHeroes(errors, world.HeroCatalog.Heroes);
            ValidatePlayers(errors, world.Players);
            ValidateOrganizations(errors, world.Organizations);
            ValidateRoster(errors, world);
            ValidatePlayerHeroComfort(errors, world);
            ValidateCompetitions(errors, world);

            return new WorldValidationResult(errors);
        }

        private static void ValidateHeroes(List<string> errors, IReadOnlyList<HeroDefinition> heroes)
        {
            ValidateIds(errors, "Hero", heroes.Select(hero => hero.Id));

            foreach (HeroDefinition hero in heroes)
            {
                if (string.IsNullOrWhiteSpace(hero.DisplayName))
                {
                    errors.Add($"Hero '{hero.Id}' display name is required.");
                }

                if (hero.Health <= 0)
                {
                    errors.Add($"Hero '{hero.Id}' health must be > 0.");
                }

                if (hero.Attack <= 0)
                {
                    errors.Add($"Hero '{hero.Id}' attack must be > 0.");
                }

                if (hero.AttackSpeed <= 0)
                {
                    errors.Add($"Hero '{hero.Id}' attack speed must be > 0.");
                }
            }
        }

        private static void ValidatePlayers(List<string> errors, IReadOnlyList<PlayerState> players)
        {
            ValidateIds(errors, "Player", players.Select(player => player.Id));

            foreach (PlayerState player in players)
            {
                if (string.IsNullOrWhiteSpace(player.FirstName))
                {
                    errors.Add($"Player '{player.Id}' first name is required.");
                }

                if (string.IsNullOrWhiteSpace(player.LastName))
                {
                    errors.Add($"Player '{player.Id}' last name is required.");
                }

                if (string.IsNullOrWhiteSpace(player.Handle))
                {
                    errors.Add($"Player '{player.Id}' handle is required.");
                }

                if (string.IsNullOrWhiteSpace(player.PrimaryRole))
                {
                    errors.Add($"Player '{player.Id}' primary role is required.");
                }

                if (player.SkillRating < 0 || player.SkillRating > 100)
                {
                    errors.Add($"Player '{player.Id}' skill rating must be between 0 and 100.");
                }

                if (player.Adaptability < 0 || player.Adaptability > 100)
                {
                    errors.Add($"Player '{player.Id}' adaptability must be between 0 and 100.");
                }

                if (player.HeroComfort == null)
                {
                    errors.Add($"Player '{player.Id}' hero comfort profile is required.");
                }
            }
        }

        private static void ValidateOrganizations(List<string> errors, IReadOnlyList<OrganizationState> organizations)
        {
            ValidateIds(errors, "Organization", organizations.Select(organization => organization.Id));

            foreach (OrganizationState organization in organizations)
            {
                if (string.IsNullOrWhiteSpace(organization.DisplayName))
                {
                    errors.Add($"Organization '{organization.Id}' display name is required.");
                }

                if (string.IsNullOrWhiteSpace(organization.ShortName))
                {
                    errors.Add($"Organization '{organization.Id}' short name is required.");
                }
            }
        }

        private static void ValidateIds(List<string> errors, string label, IEnumerable<string> ids)
        {
            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    errors.Add($"{label} ID is required.");
                }
            }

            foreach (string duplicateId in ids
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .GroupBy(id => id, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key))
            {
                errors.Add($"{label} ID '{duplicateId}' is duplicated.");
            }
        }

        private static void ValidateRoster(List<string> errors, SaveWorld world)
        {
            var assignedOrganizationByPlayerId = new Dictionary<string, string>(StringComparer.Ordinal);
            var rosteredPlayerIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, IReadOnlyList<KeyValuePair<string, RosterSlotState>>> organizationSlots in
                     world.Roster.SlotEntriesByOrganizationId)
            {
                string organizationId = organizationSlots.Key;

                if (string.IsNullOrWhiteSpace(organizationId))
                {
                    errors.Add("Roster organization ID is required.");
                }
                else if (!world.OrganizationsById.ContainsKey(organizationId))
                {
                    errors.Add($"Roster organization '{organizationId}' does not exist.");
                }

                foreach (string duplicatePlayerId in organizationSlots.Value
                    .Select(slot => slot.Key)
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .GroupBy(id => id, StringComparer.Ordinal)
                    .Where(group => group.Count() > 1)
                    .Select(group => group.Key))
                {
                    errors.Add($"Roster organization '{organizationId}' contains duplicate player '{duplicatePlayerId}'.");
                }

                foreach (KeyValuePair<string, RosterSlotState> slot in organizationSlots.Value)
                {
                    string playerId = slot.Key;

                    if (string.IsNullOrWhiteSpace(playerId))
                    {
                        errors.Add("Roster player ID is required.");
                    }
                    else if (!world.PlayersById.ContainsKey(playerId))
                    {
                        errors.Add($"Roster player '{playerId}' does not exist.");
                    }
                    else
                    {
                        rosteredPlayerIds.Add(playerId);

                        if (assignedOrganizationByPlayerId.TryGetValue(playerId, out string assignedOrganizationId))
                        {
                            errors.Add($"Player '{playerId}' is assigned to both '{assignedOrganizationId}' and '{organizationId}'.");
                        }
                        else
                        {
                            assignedOrganizationByPlayerId.Add(playerId, organizationId);
                        }
                    }

                    if (slot.Value == null)
                    {
                        errors.Add($"Roster slot for player '{playerId}' is required.");
                    }
                }
            }

            foreach (string duplicateFreeAgentId in world.Roster.FreeAgentPlayerIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .GroupBy(id => id, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key))
            {
                errors.Add($"Free agent player '{duplicateFreeAgentId}' is duplicated.");
            }

            foreach (string playerId in world.Roster.FreeAgentPlayerIds)
            {
                if (string.IsNullOrWhiteSpace(playerId))
                {
                    errors.Add("Free agent player ID is required.");
                }
                else if (!world.PlayersById.ContainsKey(playerId))
                {
                    errors.Add($"Free agent player '{playerId}' does not exist.");
                }

                if (!string.IsNullOrWhiteSpace(playerId) && rosteredPlayerIds.Contains(playerId))
                {
                    errors.Add($"Player '{playerId}' cannot be both rostered and free agent.");
                }
            }
        }

        private static void ValidatePlayerHeroComfort(List<string> errors, SaveWorld world)
        {
            foreach (PlayerState player in world.Players)
            {
                if (player.HeroComfort == null)
                {
                    continue;
                }

                if (player.HeroComfort.DefaultComfort < 0 || player.HeroComfort.DefaultComfort > 100)
                {
                    errors.Add($"Player '{player.Id}' default comfort must be between 0 and 100.");
                }

                foreach (KeyValuePair<string, int> heroComfort in player.HeroComfort.SpecificHeroComfortByHeroId)
                {
                    string heroId = heroComfort.Key;
                    int value = heroComfort.Value;

                    if (string.IsNullOrWhiteSpace(heroId))
                    {
                        errors.Add($"Player '{player.Id}' hero ID is required.");
                    }
                    else if (!world.HeroCatalog.HeroesById.ContainsKey(heroId))
                    {
                        errors.Add($"Player '{player.Id}' hero '{heroId}' does not exist.");
                    }

                    if (value < 0 || value > 100)
                    {
                        errors.Add($"Player '{player.Id}' hero '{heroId}' comfort must be between 0 and 100.");
                    }
                }
            }
        }

        private static void ValidateCompetitions(List<string> errors, SaveWorld world)
        {
            if (world.Competitions == null)
            {
                errors.Add("Competitions are required.");
                return;
            }

            ValidateIds(errors, "Competition", world.Competitions.Select(competition => competition.Id));

            foreach (CompetitionState competition in world.Competitions)
            {
                if (competition.BestOf < 1 || competition.BestOf % 2 == 0)
                {
                    errors.Add($"Competition '{competition.Id}' best-of must be an odd number >= 1.");
                }

                foreach (string participantId in competition.ParticipantOrganizationIds)
                {
                    if (string.IsNullOrWhiteSpace(participantId))
                    {
                        errors.Add($"Competition '{competition.Id}' participant organization ID is required.");
                    }
                    else if (!world.OrganizationsById.ContainsKey(participantId))
                    {
                        errors.Add($"Competition '{competition.Id}' participant organization '{participantId}' does not exist.");
                    }
                }

                foreach (string duplicateParticipantId in competition.ParticipantOrganizationIds
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .GroupBy(id => id, StringComparer.Ordinal)
                    .Where(group => group.Count() > 1)
                    .Select(group => group.Key))
                {
                    errors.Add($"Competition '{competition.Id}' participant organization '{duplicateParticipantId}' is duplicated.");
                }

                int participantCount = competition.ParticipantOrganizationIds.Count;
                if (participantCount % 2 != 0)
                {
                    errors.Add($"Competition '{competition.Id}' requires an even number of participants.");
                }

                if (competition.TotalRounds != participantCount - 1)
                {
                    errors.Add($"Competition '{competition.Id}' total rounds must equal participant count - 1.");
                }

                if (competition.Schedule.Count != competition.TotalRounds)
                {
                    errors.Add($"Competition '{competition.Id}' schedule round count must equal total rounds.");
                }

                foreach (CompetitionRoundState round in competition.Schedule)
                {
                    if (round.RoundNumber < 1)
                    {
                        errors.Add($"Competition '{competition.Id}' round number must be >= 1.");
                    }

                    foreach (CompetitionSeriesState series in round.Series)
                    {
                        if (series.ScheduledDay < 1)
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series scheduled day must be >= 1.");
                        }

                        if (string.IsNullOrWhiteSpace(series.OrganizationAId))
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series organization A ID is required.");
                        }
                        else if (!world.OrganizationsById.ContainsKey(series.OrganizationAId))
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series organization '{series.OrganizationAId}' does not exist.");
                        }

                        if (string.IsNullOrWhiteSpace(series.OrganizationBId))
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series organization B ID is required.");
                        }
                        else if (!world.OrganizationsById.ContainsKey(series.OrganizationBId))
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series organization '{series.OrganizationBId}' does not exist.");
                        }

                        if (!string.IsNullOrWhiteSpace(series.OrganizationAId)
                            && !string.IsNullOrWhiteSpace(series.OrganizationBId)
                            && string.Equals(series.OrganizationAId, series.OrganizationBId, StringComparison.Ordinal))
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series cannot contain the same organization twice.");
                        }

                        if (series.Resolved && series.Result == null)
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} resolved series requires a result.");
                        }

                        if (!series.Resolved && series.Result != null)
                        {
                            errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} unresolved series must not have a result.");
                        }

                        if (series.Result != null)
                        {
                            ValidateSeriesResultStructural(errors, world, competition, round, series);
                        }
                    }
                }
            }
        }

        private static void ValidateSeriesResultStructural(
            List<string> errors,
            SaveWorld world,
            CompetitionState competition,
            CompetitionRoundState round,
            CompetitionSeriesState series)
        {
            SeriesResultState result = series.Result;

            if (!string.Equals(result.OrganizationAId, series.OrganizationAId, StringComparison.Ordinal)
                || !string.Equals(result.OrganizationBId, series.OrganizationBId, StringComparison.Ordinal))
            {
                errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series result organizations must match schedule.");
            }

            ValidateSeriesResultOrg(errors, world, competition, round, series, "winner", result.WinnerOrganizationId);
            ValidateSeriesResultOrg(errors, world, competition, round, series, "loser", result.LoserOrganizationId);
        }

        private static void ValidateSeriesResultOrg(
            List<string> errors,
            SaveWorld world,
            CompetitionState competition,
            CompetitionRoundState round,
            CompetitionSeriesState series,
            string label,
            string organizationId)
        {
            if (string.IsNullOrWhiteSpace(organizationId))
            {
                errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series {label} organization ID is required.");
                return;
            }

            if (!world.OrganizationsById.ContainsKey(organizationId))
            {
                errors.Add($"Competition '{competition.Id}' round {round.RoundNumber} series {label} organization '{organizationId}' does not exist.");
                return;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Results
{
    public static class SeriesResultValidator
    {
        public static IReadOnlyList<string> Validate(
            SeriesResultState result,
            string scheduledOrganizationAId,
            string scheduledOrganizationBId,
            int competitionBestOf,
            ISet<string> existingOrganizationIds,
            ISet<string> existingPlayerIds,
            ISet<string> existingHeroIds)
        {
            var errors = new List<string>();

            if (result == null)
            {
                errors.Add("Series result is required.");
                return errors;
            }

            if (existingOrganizationIds == null)
            {
                errors.Add("Existing organization IDs set is required.");
                return errors;
            }

            if (existingPlayerIds == null)
            {
                errors.Add("Existing player IDs set is required.");
                return errors;
            }

            if (existingHeroIds == null)
            {
                errors.Add("Existing hero IDs set is required.");
                return errors;
            }

            if (string.IsNullOrWhiteSpace(scheduledOrganizationAId) || string.IsNullOrWhiteSpace(scheduledOrganizationBId))
            {
                errors.Add("Scheduled organization IDs are required.");
                return errors;
            }

            if (!string.Equals(result.OrganizationAId, scheduledOrganizationAId, StringComparison.Ordinal)
                || !string.Equals(result.OrganizationBId, scheduledOrganizationBId, StringComparison.Ordinal))
            {
                errors.Add("Series result organizations must match schedule.");
            }

            ValidateOrgId(errors, existingOrganizationIds, "winner", result.WinnerOrganizationId);
            ValidateOrgId(errors, existingOrganizationIds, "loser", result.LoserOrganizationId);

            if (!string.IsNullOrWhiteSpace(result.WinnerOrganizationId)
                && !string.Equals(result.WinnerOrganizationId, scheduledOrganizationAId, StringComparison.Ordinal)
                && !string.Equals(result.WinnerOrganizationId, scheduledOrganizationBId, StringComparison.Ordinal))
            {
                errors.Add("Series winner must be one of the scheduled organizations.");
            }

            if (!string.IsNullOrWhiteSpace(result.LoserOrganizationId)
                && !string.Equals(result.LoserOrganizationId, scheduledOrganizationAId, StringComparison.Ordinal)
                && !string.Equals(result.LoserOrganizationId, scheduledOrganizationBId, StringComparison.Ordinal))
            {
                errors.Add("Series loser must be one of the scheduled organizations.");
            }

            if (!string.IsNullOrWhiteSpace(result.WinnerOrganizationId)
                && !string.IsNullOrWhiteSpace(result.LoserOrganizationId)
                && string.Equals(result.WinnerOrganizationId, result.LoserOrganizationId, StringComparison.Ordinal))
            {
                errors.Add("Series winner and loser must be different.");
            }

            if (result.OrganizationAGameWins < 0 || result.OrganizationBGameWins < 0)
            {
                errors.Add("Series game wins must be >= 0.");
            }

            if (competitionBestOf < 1 || competitionBestOf % 2 == 0)
            {
                errors.Add("Competition best-of must be an odd number >= 1.");
            }

            if (result.BestOf != competitionBestOf)
            {
                errors.Add("Series best-of must match competition best-of.");
            }

            int winsNeeded = (result.BestOf / 2) + 1;
            bool aWins = result.OrganizationAGameWins >= winsNeeded;
            bool bWins = result.OrganizationBGameWins >= winsNeeded;

            if (aWins && bWins)
            {
                errors.Add("Series cannot have both teams reach the wins-needed threshold.");
            }

            if (!aWins && !bWins)
            {
                errors.Add("Series winner must have enough game wins to win the best-of.");
            }
            else
            {
                if (aWins && !string.Equals(result.WinnerOrganizationId, scheduledOrganizationAId, StringComparison.Ordinal))
                {
                    errors.Add("Series winner must match game wins.");
                }

                if (bWins && !string.Equals(result.WinnerOrganizationId, scheduledOrganizationBId, StringComparison.Ordinal))
                {
                    errors.Add("Series winner must match game wins.");
                }

                if (aWins && !string.Equals(result.LoserOrganizationId, scheduledOrganizationBId, StringComparison.Ordinal))
                {
                    errors.Add("Series loser must match game wins.");
                }

                if (bWins && !string.Equals(result.LoserOrganizationId, scheduledOrganizationAId, StringComparison.Ordinal))
                {
                    errors.Add("Series loser must match game wins.");
                }
            }

            if (result.GameResults == null)
            {
                errors.Add("Series game results are required.");
                return errors;
            }

            if (result.GameResults.Count != result.OrganizationAGameWins + result.OrganizationBGameWins)
            {
                errors.Add("Series game result count must equal total game wins.");
            }

            var seenGameIndexes = new HashSet<int>();
            foreach (GameResultState game in result.GameResults)
            {
                if (game == null)
                {
                    errors.Add("Series game result entry is required.");
                    continue;
                }

                if (game.GameIndex < 1)
                {
                    errors.Add("Series game index must be >= 1.");
                }
                else if (!seenGameIndexes.Add(game.GameIndex))
                {
                    errors.Add($"Series game index {game.GameIndex} is duplicated.");
                }

                ValidateOrgId(errors, existingOrganizationIds, "game winner", game.WinnerOrganizationId);
                if (!string.IsNullOrWhiteSpace(game.WinnerOrganizationId)
                    && !string.Equals(game.WinnerOrganizationId, scheduledOrganizationAId, StringComparison.Ordinal)
                    && !string.Equals(game.WinnerOrganizationId, scheduledOrganizationBId, StringComparison.Ordinal))
                {
                    errors.Add("Series game winner must be one of the scheduled organizations.");
                }

                ValidateLineup(errors, "team A lineup", game.TeamALineup, scheduledOrganizationAId, existingPlayerIds, existingHeroIds);
                ValidateLineup(errors, "team B lineup", game.TeamBLineup, scheduledOrganizationBId, existingPlayerIds, existingHeroIds);

                ValidateDraftResult(
                    errors,
                    game.DraftResult,
                    scheduledOrganizationAId,
                    scheduledOrganizationBId,
                    existingPlayerIds,
                    existingHeroIds);
            }

            return errors;
        }

        private static void ValidateLineup(
            List<string> errors,
            string label,
            TeamLineupState lineup,
            string expectedOrganizationId,
            ISet<string> existingPlayerIds,
            ISet<string> existingHeroIds)
        {
            if (lineup == null)
            {
                errors.Add($"Series game {label} is required.");
                return;
            }

            if (!string.Equals(lineup.OrganizationId, expectedOrganizationId, StringComparison.Ordinal))
            {
                errors.Add($"Series game {label} organization ID must match scheduled organization.");
            }

            if (lineup.Assignments == null)
            {
                errors.Add($"Series game {label} assignments are required.");
                return;
            }

            foreach (PlayerHeroAssignmentState assignment in lineup.Assignments)
            {
                if (assignment == null)
                {
                    errors.Add($"Series game {label} assignment entry is required.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(assignment.PlayerId))
                {
                    errors.Add($"Series game {label} player ID is required.");
                }
                else if (!existingPlayerIds.Contains(assignment.PlayerId))
                {
                    errors.Add($"Series game {label} player '{assignment.PlayerId}' does not exist.");
                }

                if (string.IsNullOrWhiteSpace(assignment.HeroId))
                {
                    errors.Add($"Series game {label} hero ID is required.");
                }
                else if (!existingHeroIds.Contains(assignment.HeroId))
                {
                    errors.Add($"Series game {label} hero '{assignment.HeroId}' does not exist.");
                }
            }
        }

        private static void ValidateDraftResult(
            List<string> errors,
            DraftResultState draftResult,
            string scheduledOrganizationAId,
            string scheduledOrganizationBId,
            ISet<string> existingPlayerIds,
            ISet<string> existingHeroIds)
        {
            if (draftResult == null)
            {
                errors.Add("Series game draft result is required.");
                return;
            }

            if (!string.Equals(draftResult.OrganizationAId, scheduledOrganizationAId, StringComparison.Ordinal)
                || !string.Equals(draftResult.OrganizationBId, scheduledOrganizationBId, StringComparison.Ordinal))
            {
                errors.Add("Series game draft result organizations must match schedule.");
            }

            if (draftResult.TeamPicks == null)
            {
                errors.Add("Series game draft team picks are required.");
            }
            else
            {
                foreach (PlayerHeroAssignmentState pick in draftResult.TeamPicks)
                {
                    if (pick == null)
                    {
                        errors.Add("Series game draft team pick entry is required.");
                        continue;
                    }

                    if (!string.Equals(pick.OrganizationId, scheduledOrganizationAId, StringComparison.Ordinal)
                        && !string.Equals(pick.OrganizationId, scheduledOrganizationBId, StringComparison.Ordinal))
                    {
                        errors.Add("Series game draft pick organization must be one of the scheduled organizations.");
                    }

                    if (string.IsNullOrWhiteSpace(pick.PlayerId))
                    {
                        errors.Add("Series game draft pick player ID is required.");
                    }
                    else if (!existingPlayerIds.Contains(pick.PlayerId))
                    {
                        errors.Add($"Series game draft pick player '{pick.PlayerId}' does not exist.");
                    }

                    if (string.IsNullOrWhiteSpace(pick.HeroId))
                    {
                        errors.Add("Series game draft pick hero ID is required.");
                    }
                    else if (!existingHeroIds.Contains(pick.HeroId))
                    {
                        errors.Add($"Series game draft pick hero '{pick.HeroId}' does not exist.");
                    }
                }
            }

            if (draftResult.PickEvents == null)
            {
                errors.Add("Series game draft pick events are required.");
            }
            else
            {
                foreach (DraftPickEventState ev in draftResult.PickEvents)
                {
                    if (ev == null)
                    {
                        errors.Add("Series game draft pick event entry is required.");
                        continue;
                    }

                    if (!string.Equals(ev.OrganizationId, scheduledOrganizationAId, StringComparison.Ordinal)
                        && !string.Equals(ev.OrganizationId, scheduledOrganizationBId, StringComparison.Ordinal))
                    {
                        errors.Add("Series game draft pick event organization must be one of the scheduled organizations.");
                    }

                    if (string.IsNullOrWhiteSpace(ev.PlayerId))
                    {
                        errors.Add("Series game draft pick event player ID is required.");
                    }
                    else if (!existingPlayerIds.Contains(ev.PlayerId))
                    {
                        errors.Add($"Series game draft pick event player '{ev.PlayerId}' does not exist.");
                    }

                    if (string.IsNullOrWhiteSpace(ev.HeroId))
                    {
                        errors.Add("Series game draft pick event hero ID is required.");
                    }
                    else if (!existingHeroIds.Contains(ev.HeroId))
                    {
                        errors.Add($"Series game draft pick event hero '{ev.HeroId}' does not exist.");
                    }
                }
            }
        }

        private static void ValidateOrgId(
            List<string> errors,
            ISet<string> existingOrganizationIds,
            string label,
            string organizationId)
        {
            if (string.IsNullOrWhiteSpace(organizationId))
            {
                errors.Add($"Series {label} organization ID is required.");
                return;
            }

            if (!existingOrganizationIds.Contains(organizationId))
            {
                errors.Add($"Series {label} organization '{organizationId}' does not exist.");
            }
        }
    }
}


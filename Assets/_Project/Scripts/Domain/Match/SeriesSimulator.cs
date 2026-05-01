using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Common;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Results;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Match
{
    public sealed class SeriesSimulator
    {
        private readonly DraftAutoResolver draftAutoResolver;
        private readonly GameSimulationInputBuilder simulationInputBuilder;
        private readonly MatchSimulator matchSimulator;

        public SeriesSimulator(
            DraftAutoResolver draftAutoResolver,
            GameSimulationInputBuilder simulationInputBuilder,
            MatchSimulator matchSimulator)
        {
            this.draftAutoResolver = draftAutoResolver ?? throw new ArgumentNullException(nameof(draftAutoResolver));
            this.simulationInputBuilder = simulationInputBuilder ?? throw new ArgumentNullException(nameof(simulationInputBuilder));
            this.matchSimulator = matchSimulator ?? throw new ArgumentNullException(nameof(matchSimulator));
        }

        public SeriesResultState SimulateAiOnlySeries(SeriesSimulationRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            ValidateRequest(request);

            int winsNeeded = (request.BestOf / 2) + 1;
            int aWins = 0;
            int bWins = 0;
            var games = new List<GameResultState>();

            while (aWins < winsNeeded && bWins < winsNeeded)
            {
                int gameIndex = games.Count + 1; // 1-based

                int draftSeed = BuildDraftSeed(request, gameIndex);
                int simulationSeed = BuildSimulationSeed(request, gameIndex);

                // Shallow copies only (lists), no deep-copy of PlayerState/HeroDefinition.
                var session = new DraftSession(
                    organizationAId: request.OrganizationAId,
                    organizationBId: request.OrganizationBId,
                    organizationAPlayers: request.OrganizationAPlayers.ToList(),
                    organizationBPlayers: request.OrganizationBPlayers.ToList(),
                    availableHeroes: request.AvailableHeroes.ToList(),
                    draftSeed: draftSeed);

                DraftResolution draftResolution = draftAutoResolver.ResolveToCompletion(session);

                GameSimulationInput simulationInput = simulationInputBuilder.BuildFromDraftResolution(
                    draftResolution,
                    request.PlayersById,
                    request.HeroesById,
                    simulationSeed);

                GameSimulationResult simResult = matchSimulator.SimulateGame(simulationInput);

                var gameResult = new GameResultState(
                    gameIndex: gameIndex,
                    winnerOrganizationId: simResult.WinnerOrganizationId,
                    simulationSeed: simulationSeed,
                    teamALineup: draftResolution.TeamALineup,
                    teamBLineup: draftResolution.TeamBLineup,
                    draftResult: draftResolution.DraftResult);

                games.Add(gameResult);

                if (string.Equals(simResult.WinnerOrganizationId, request.OrganizationAId, StringComparison.Ordinal))
                {
                    aWins++;
                }
                else if (string.Equals(simResult.WinnerOrganizationId, request.OrganizationBId, StringComparison.Ordinal))
                {
                    bWins++;
                }
                else
                {
                    throw new InvalidOperationException("Simulation returned an unexpected winner organization ID.");
                }
            }

            string winnerOrgId = aWins > bWins ? request.OrganizationAId : request.OrganizationBId;
            string loserOrgId = string.Equals(winnerOrgId, request.OrganizationAId, StringComparison.Ordinal)
                ? request.OrganizationBId
                : request.OrganizationAId;

            return SeriesResultFactory.CreateValidated(
                scheduledOrganizationAId: request.OrganizationAId,
                scheduledOrganizationBId: request.OrganizationBId,
                competitionBestOf: request.BestOf,
                existingOrganizationIds: new HashSet<string>(request.ExistingOrganizationIds),
                existingPlayerIds: new HashSet<string>(request.ExistingPlayerIds),
                existingHeroIds: new HashSet<string>(request.ExistingHeroIds),
                winnerOrganizationId: winnerOrgId,
                loserOrganizationId: loserOrgId,
                organizationAGameWins: aWins,
                organizationBGameWins: bWins,
                gameResults: games);
        }

        private static void ValidateRequest(SeriesSimulationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.OrganizationAId) || string.IsNullOrWhiteSpace(request.OrganizationBId))
            {
                throw new ArgumentException("Series organization IDs are required.");
            }

            if (string.Equals(request.OrganizationAId, request.OrganizationBId, StringComparison.Ordinal))
            {
                throw new ArgumentException("Series cannot have the same organization for both sides.");
            }

            if (request.BestOf < 1 || request.BestOf % 2 == 0)
            {
                throw new ArgumentException("Best-of must be an odd number >= 1.");
            }

            if (request.OrganizationAPlayers.Count < 3 || request.OrganizationBPlayers.Count < 3)
            {
                throw new ArgumentException("Each organization must have at least 3 players for draft/lineup.");
            }

            if (request.AvailableHeroes.Count < 6)
            {
                throw new ArgumentException("Available heroes must contain at least 6 heroes for draft.");
            }
        }

        private static int BuildDraftSeed(SeriesSimulationRequest request, int gameIndex)
        {
            string seedText = $"{request.BaseSeed}|draft|comp:{request.CompetitionId}|round:{request.RoundNumber}|{request.OrganizationAId}_vs_{request.OrganizationBId}|game:{gameIndex}";
            return DeterministicRandom.GenerateSeedFromText(seedText);
        }

        private static int BuildSimulationSeed(SeriesSimulationRequest request, int gameIndex)
        {
            string seedText = $"{request.BaseSeed}|simulation|comp:{request.CompetitionId}|round:{request.RoundNumber}|{request.OrganizationAId}_vs_{request.OrganizationBId}|game:{gameIndex}";
            return DeterministicRandom.GenerateSeedFromText(seedText);
        }
    }
}


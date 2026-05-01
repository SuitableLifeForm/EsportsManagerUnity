using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Application.Progression;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class WorldProgressionServiceTests
    {
        [Test]
        public void ResolveNextCompetitionRoundAiOnly_ResolvesNextRoundAndReplacesOnlyThatCompetition()
        {
            SaveWorld world = CreateWorldWithTwoCompetitions();
            CompetitionState originalTarget = world.CompetitionsById["comp_target"];
            CompetitionState originalOther = world.CompetitionsById["comp_other"];

            WorldProgressionResult result = CreateService().ResolveNextCompetitionRoundAiOnly(
                world,
                competitionId: "comp_target",
                currentDay: 1,
                baseSeed: 123);

            Assert.That(result.UpdatedWorld, Is.Not.Null);
            Assert.That(result.UpdatedWorld, Is.Not.SameAs(world));

            Assert.That(result.UpdatedCompetition, Is.Not.Null);
            Assert.That(result.UpdatedCompetition, Is.Not.SameAs(originalTarget));
            Assert.That(result.UpdatedCompetition.Id, Is.EqualTo("comp_target"));

            Assert.That(result.UpdatedWorld.CompetitionsById["comp_target"], Is.SameAs(result.UpdatedCompetition));
            Assert.That(result.UpdatedWorld.CompetitionsById["comp_other"], Is.SameAs(originalOther));

            // Original world unchanged.
            Assert.That(world.CompetitionsById["comp_target"], Is.SameAs(originalTarget));
            Assert.That(originalTarget.Schedule[0].Series[0].Resolved, Is.False);
            Assert.That(originalTarget.Schedule[0].Series[0].Result, Is.Null);

            // Updated competition round resolved.
            Assert.That(result.ResolvedRoundNumber, Is.EqualTo(1));
            Assert.That(result.UpdatedCompetition.Schedule[0].Series[0].Resolved, Is.True);
            Assert.That(result.UpdatedCompetition.Schedule[0].Series[0].Result, Is.Not.Null);

            // Standings are derived (not stored in world).
            Assert.That(result.Standings.CompetitionId, Is.EqualTo("comp_target"));
            Assert.That(result.Standings.Entries.Count, Is.EqualTo(result.UpdatedCompetition.ParticipantOrganizationIds.Count));
        }

        [Test]
        public void ResolveNextCompetitionRoundAiOnly_RejectsMissingCompetitionId()
        {
            SaveWorld world = CreateWorldWithTwoCompetitions();

            Assert.That(
                () => CreateService().ResolveNextCompetitionRoundAiOnly(
                    world,
                    competitionId: "missing",
                    currentDay: 1,
                    baseSeed: 1),
                Throws.ArgumentException);
        }

        [Test]
        public void ResolveNextCompetitionRoundAiOnly_RejectsMissingRosterPlayersForParticipant()
        {
            SaveWorld world = CreateWorldWithTwoCompetitions();

            // Replace target competition with one that includes org_c, but roster doesn't include org_c.
            CompetitionState broken = new CompetitionState(
                id: "comp_target",
                name: "Broken",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c" },
                totalRounds: 1,
                schedule: new[]
                {
                    new CompetitionRoundState(1, new[]
                    {
                        new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: false, result: null),
                    })
                });

            world = new SaveWorld(
                career: world.Career,
                heroCatalog: world.HeroCatalog,
                players: world.Players,
                organizations: world.Organizations.Concat(new[] { new OrganizationState("org_c","C","C") }).ToList(),
                roster: world.Roster,
                competitions: new[] { broken, world.CompetitionsById["comp_other"] });

            Assert.That(
                () => CreateService().ResolveNextCompetitionRoundAiOnly(world, "comp_target", currentDay: 1, baseSeed: 1),
                Throws.ArgumentException);
        }

        [Test]
        public void ResolveNextCompetitionRoundAiOnly_IsDeterministicWithSameWorldBaseSeedCurrentDay()
        {
            SaveWorld world = CreateWorldWithTwoCompetitions();
            var service = CreateService();

            WorldProgressionResult a = service.ResolveNextCompetitionRoundAiOnly(world, "comp_target", currentDay: 1, baseSeed: 777);
            WorldProgressionResult b = service.ResolveNextCompetitionRoundAiOnly(world, "comp_target", currentDay: 1, baseSeed: 777);

            Assert.That(b.ResolvedRoundNumber, Is.EqualTo(a.ResolvedRoundNumber));

            SeriesResultState rA = a.UpdatedCompetition.Schedule[0].Series[0].Result;
            SeriesResultState rB = b.UpdatedCompetition.Schedule[0].Series[0].Result;

            Assert.That(rB.WinnerOrganizationId, Is.EqualTo(rA.WinnerOrganizationId));
            Assert.That(rB.OrganizationAGameWins, Is.EqualTo(rA.OrganizationAGameWins));
            Assert.That(rB.OrganizationBGameWins, Is.EqualTo(rA.OrganizationBGameWins));
            Assert.That(rB.GameResults.Count, Is.EqualTo(rA.GameResults.Count));
        }

        private static WorldProgressionService CreateService()
        {
            var seriesSimulator = new SeriesSimulator(
                draftAutoResolver: new DraftAutoResolver(new AiDraftPickService()),
                simulationInputBuilder: new GameSimulationInputBuilder(),
                matchSimulator: new MatchSimulator());

            var roundResolver = new CompetitionRoundResolver(seriesSimulator, new CompetitionResultApplier());
            var competitionProgression = new CompetitionProgressionService(
                queryService: new CompetitionQueryService(),
                roundResolver: roundResolver,
                standingsCalculator: new StandingsCalculator());

            return new WorldProgressionService(competitionProgression);
        }

        private static SaveWorld CreateWorldWithTwoCompetitions()
        {
            var heroes = Enumerable.Range(1, 6)
                .Select(i => new HeroDefinition($"hero_{i}", $"Hero {i}", 100, 10, 2f))
                .ToList();

            var comfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());

            var players = new List<PlayerState>
            {
                new PlayerState("a1","A","1","a1","carry",50,50,comfort),
                new PlayerState("a2","A","2","a2","carry",50,50,comfort),
                new PlayerState("a3","A","3","a3","carry",50,50,comfort),
                new PlayerState("b1","B","1","b1","carry",50,50,comfort),
                new PlayerState("b2","B","2","b2","carry",50,50,comfort),
                new PlayerState("b3","B","3","b3","carry",50,50,comfort),
            };

            var organizations = new List<OrganizationState>
            {
                new OrganizationState("org_a", "A", "A"),
                new OrganizationState("org_b", "B", "B"),
            };

            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("org_a", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("a1", new RosterSlotState("")),
                        new KeyValuePair<string, RosterSlotState>("a2", new RosterSlotState("")),
                        new KeyValuePair<string, RosterSlotState>("a3", new RosterSlotState("")),
                    }),
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("org_b", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("b1", new RosterSlotState("")),
                        new KeyValuePair<string, RosterSlotState>("b2", new RosterSlotState("")),
                        new KeyValuePair<string, RosterSlotState>("b3", new RosterSlotState("")),
                    }),
                },
                Array.Empty<string>());

            CompetitionState target = new CompetitionState(
                id: "comp_target",
                name: "Target",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b" },
                totalRounds: 1,
                schedule: new[]
                {
                    new CompetitionRoundState(1, new[]
                    {
                        new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: false, result: null),
                    })
                });

            CompetitionState other = new CompetitionState(
                id: "comp_other",
                name: "Other",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b" },
                totalRounds: 1,
                schedule: new[]
                {
                    new CompetitionRoundState(1, new[]
                    {
                        new CompetitionSeriesState(scheduledDay: 5, "org_a", "org_b", resolved: false, result: null),
                    })
                });

            return new SaveWorld(
                career: new CareerState("Test Career", 2026, 12345),
                heroCatalog: new HeroCatalog(heroes),
                players: players,
                organizations: organizations,
                roster: roster,
                competitions: new[] { target, other });
        }
    }
}


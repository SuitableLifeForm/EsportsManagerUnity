using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using EsportsManager.Domain.Validation;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class WorldValidatorTests
    {
        [Test]
        public void ValidateRejectsInvalidHeroStatsAndMissingDisplayName()
        {
            var world = TestWorldFactory.CreateValidWorld(
                heroes: new[] { new HeroDefinition("hero_001", "", 0, -1, 0f) });

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Hero 'hero_001' display name is required."));
            Assert.That(result.Errors, Does.Contain("Hero 'hero_001' health must be > 0."));
            Assert.That(result.Errors, Does.Contain("Hero 'hero_001' attack must be > 0."));
            Assert.That(result.Errors, Does.Contain("Hero 'hero_001' attack speed must be > 0."));
        }

        [Test]
        public void ValidateRejectsInvalidPlayerFieldsAndRanges()
        {
            var world = TestWorldFactory.CreateValidWorld(
                players: new[]
                {
                    new PlayerState("player_001", "", "", "", "", 101, -1, null)
                });

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Player 'player_001' first name is required."));
            Assert.That(result.Errors, Does.Contain("Player 'player_001' last name is required."));
            Assert.That(result.Errors, Does.Contain("Player 'player_001' handle is required."));
            Assert.That(result.Errors, Does.Contain("Player 'player_001' primary role is required."));
            Assert.That(result.Errors, Does.Contain("Player 'player_001' skill rating must be between 0 and 100."));
            Assert.That(result.Errors, Does.Contain("Player 'player_001' adaptability must be between 0 and 100."));
            Assert.That(result.Errors, Does.Contain("Player 'player_001' hero comfort profile is required."));
        }

        [Test]
        public void ValidateRejectsMissingOrganizationNames()
        {
            var world = TestWorldFactory.CreateValidWorld(
                organizations: new[]
                {
                    new OrganizationState("org_001", "", ""),
                    new OrganizationState("org_002", "Valid Org", "VO"),
                });

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Organization 'org_001' display name is required."));
            Assert.That(result.Errors, Does.Contain("Organization 'org_001' short name is required."));
        }

        [Test]
        public void ValidateRejectsNullRosterSlot()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", null),
                    })
                },
                Array.Empty<string>());

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Roster slot for player 'player_001' is required."));
        }

        [Test]
        public void ValidateRejectsMissingRosterOrganizationIdAndPlayerId()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("", new RosterSlotState("Balanced")),
                    })
                },
                Array.Empty<string>());

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Roster organization ID is required."));
            Assert.That(result.Errors, Does.Contain("Roster player ID is required."));
        }

        [Test]
        public void ValidateRejectsDuplicatePlayersInSameRoster()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced")),
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced")),
                    })
                },
                Array.Empty<string>());

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Roster organization 'red_wolves' contains duplicate player 'player_001'."));
        }

        [Test]
        public void ValidateRejectsPlayerAssignedToMultipleOrganizations()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced")),
                    }),
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("north_star", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced")),
                    })
                },
                Array.Empty<string>());

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Player 'player_001' is assigned to both 'red_wolves' and 'north_star'."));
        }

        [Test]
        public void ValidateAcceptsOptionalEmptyTrainingRegimen()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("")),
                    })
                },
                Array.Empty<string>());

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.True, string.Join("\n", result.Errors));
        }

        [Test]
        public void ValidateRejectsInvalidFreeAgentPlayer()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced")),
                    })
                },
                new[] { "player_missing" });

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Free agent player 'player_missing' does not exist."));
        }

        [Test]
        public void ValidateRejectsDuplicateFreeAgentPlayer()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced")),
                    })
                },
                new[] { "player_002", "player_002" });

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Free agent player 'player_002' is duplicated."));
        }

        [Test]
        public void ValidateRejectsRosteredPlayerAlsoListedAsFreeAgent()
        {
            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced")),
                    })
                },
                new[] { "player_001" });

            var world = TestWorldFactory.CreateValidWorld(roster: roster);

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Player 'player_001' cannot be both rostered and free agent."));
        }

        [Test]
        public void ValidateRejectsNonPositiveCompetitionBestOf()
        {
            var world = TestWorldFactory.CreateValidWorld(
                competitions: new[] { TestWorldFactory.CreateCompetition(bestOf: 0) });

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Competition 'prototype_league_01' best-of must be an odd number >= 1."));
        }

        [Test]
        public void ValidateRejectsEvenCompetitionBestOf()
        {
            var world = TestWorldFactory.CreateValidWorld(
                competitions: new[] { TestWorldFactory.CreateCompetition(bestOf: 2) });

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Does.Contain("Competition 'prototype_league_01' best-of must be an odd number >= 1."));
        }

        [Test]
        public void ValidateAcceptsValidOddCompetitionBestOf()
        {
            var world = TestWorldFactory.CreateValidWorld(
                competitions: new[] { TestWorldFactory.CreateCompetition(bestOf: 5) });

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.True, string.Join("\n", result.Errors));
        }

        private static class TestWorldFactory
        {
            public static SaveWorld CreateValidWorld(
                IReadOnlyList<HeroDefinition> heroes = null,
                IReadOnlyList<PlayerState> players = null,
                IReadOnlyList<OrganizationState> organizations = null,
                RosterState roster = null,
                IReadOnlyList<CompetitionState> competitions = null)
            {
                var validHeroes = heroes ?? new[] { new HeroDefinition("hero_001", "Blazewing", 92, 19, 1.1f) };
                var comfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());
                var validPlayers = players ?? new[]
                {
                    new PlayerState("player_001", "Lucas", "Rocha", "Volt", "carry", 67, 62, comfort),
                    new PlayerState("player_002", "Mika", "Sato", "Aegis", "frontline", 71, 70, comfort),
                };
                var validOrganizations = organizations ?? new[]
                {
                    new OrganizationState("red_wolves", "Red Wolves", "RW"),
                    new OrganizationState("north_star", "North Star", "NS"),
                };
                var validRoster = roster ?? new RosterState(
                    new[]
                    {
                        new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                        {
                            new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced"))
                        })
                    },
                    Array.Empty<string>());

                return new SaveWorld(
                    career: new CareerState("Test Career", 2026, 12345),
                    heroCatalog: new HeroCatalog(validHeroes),
                    players: validPlayers,
                    organizations: validOrganizations,
                    roster: validRoster,
                    competitions: competitions ?? new[] { new LeagueGenerator().GeneratePrototypeLeague(validOrganizations) });
            }

            public static CompetitionState CreateCompetition(int bestOf)
            {
                CompetitionState competition = new LeagueGenerator().GeneratePrototypeLeague(new[]
                {
                    new OrganizationState("red_wolves", "Red Wolves", "RW"),
                    new OrganizationState("north_star", "North Star", "NS"),
                });

                return new CompetitionState(
                    id: competition.Id,
                    name: competition.Name,
                    seasonId: competition.SeasonId,
                    competitionType: competition.CompetitionType,
                    formatId: competition.FormatId,
                    bestOf: bestOf,
                    resolutionType: competition.ResolutionType,
                    tiebreakOrder: competition.TiebreakOrder,
                    participantOrganizationIds: competition.ParticipantOrganizationIds,
                    totalRounds: competition.TotalRounds,
                    schedule: competition.Schedule);
            }
        }
    }
}

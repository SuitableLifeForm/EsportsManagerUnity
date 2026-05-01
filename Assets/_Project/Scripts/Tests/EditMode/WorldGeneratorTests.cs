using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Generation;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using EsportsManager.Domain.Validation;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class WorldGeneratorTests
    {
        [Test]
        public void GenerateCreatesValidSaveWorldFromSampleInputs()
        {
            var organizations = new[]
            {
                new OrganizationState("red_wolves", "Red Wolves", "RW"),
                new OrganizationState("north_star", "North Star", "NS"),
            };

            SaveWorld world = new WorldGenerator().Generate(
                new NewCareerConfig("Test Career", 2026, 12345),
                new[] { new HeroDefinition("hero_001", "Blazewing", 92, 19, 1.1f) },
                new[]
                {
                    new PlayerState(
                        "player_001",
                        "Lucas",
                        "Rocha",
                        "Volt",
                        "carry",
                        67,
                        62,
                        new PlayerHeroComfortProfile(50, new Dictionary<string, int>()))
                },
                organizations,
                new RosterState(
                    new[]
                    {
                        new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("red_wolves", new[]
                        {
                            new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced"))
                        })
                    },
                    Array.Empty<string>()),
                new[] { new LeagueGenerator().GeneratePrototypeLeague(organizations) });

            WorldValidationResult result = new WorldValidator().Validate(world);

            Assert.That(result.IsValid, Is.True, string.Join("\n", result.Errors));
            Assert.That(world.HeroCatalog.Heroes[0].DisplayName, Is.EqualTo("Blazewing"));
            Assert.That(world.HeroCatalog.Heroes[0].Health, Is.EqualTo(92));
            Assert.That(world.HeroCatalog.Heroes[0].Attack, Is.EqualTo(19));
            Assert.That(world.HeroCatalog.Heroes[0].AttackSpeed, Is.EqualTo(1.1f));
            Assert.That(world.Players[0].FirstName, Is.EqualTo("Lucas"));
            Assert.That(world.Players[0].LastName, Is.EqualTo("Rocha"));
            Assert.That(world.Players[0].Handle, Is.EqualTo("Volt"));
            Assert.That(world.Players[0].PrimaryRole, Is.EqualTo("carry"));
            Assert.That(world.Players[0].SkillRating, Is.EqualTo(67));
            Assert.That(world.Players[0].Adaptability, Is.EqualTo(62));
            Assert.That(world.Organizations[0].ShortName, Is.EqualTo("RW"));
            Assert.That(world.Roster.SlotsByOrganizationId["red_wolves"]["player_001"].TrainingRegimen, Is.EqualTo("Balanced"));
        }
    }
}

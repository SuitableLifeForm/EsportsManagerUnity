using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EsportsManager.Domain.Generation;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using EsportsManager.Domain.Validation;
using EsportsManager.Infrastructure.ContentLoading;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class PrototypeContentLoaderTests
    {
        private static string ReadSeedFile(string relativePathFromProjectRoot)
        {
            string projectRoot = FindProjectRoot(Directory.GetCurrentDirectory());
            string fullPath = Path.Combine(projectRoot, relativePathFromProjectRoot);
            return File.ReadAllText(fullPath);
        }

        private static string FindProjectRoot(string startDirectory)
        {
            var current = new DirectoryInfo(startDirectory);

            while (current != null)
            {
                bool hasAssets = Directory.Exists(Path.Combine(current.FullName, "Assets"));
                bool hasProjectSettings = Directory.Exists(Path.Combine(current.FullName, "ProjectSettings"));

                if (hasAssets && hasProjectSettings)
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new DirectoryNotFoundException("Could not locate Unity project root (missing Assets/ProjectSettings).");
        }

        [Test]
        public void HeroesJsonMapsToHeroDefinition()
        {
            string heroesJson = ReadSeedFile("Assets/_Project/Data/Authored/PrototypeSeedData/heroes.json");
            var heroes = new PrototypeContentLoader().LoadHeroes(heroesJson);

            var hero = heroes.First(h => h.Id == "hero_001");
            Assert.That(hero.DisplayName, Is.EqualTo("Blazewing"));
            Assert.That(hero.Health, Is.EqualTo(92));
            Assert.That(hero.Attack, Is.EqualTo(19));
            Assert.That(hero.AttackSpeed, Is.EqualTo(1.1f));
        }

        [Test]
        public void PlayersJsonMapsToPlayerState()
        {
            string playersJson = ReadSeedFile("Assets/_Project/Data/Authored/PrototypeSeedData/players.json");
            var players = new PrototypeContentLoader().LoadPlayers(playersJson);

            var player = players.First(p => p.Id == "player_001");
            Assert.That(player.FirstName, Is.EqualTo("Lucas"));
            Assert.That(player.LastName, Is.EqualTo("Rocha"));
            Assert.That(player.Handle, Is.EqualTo("Volt"));
            Assert.That(player.PrimaryRole, Is.EqualTo("carry"));
            Assert.That(player.SkillRating, Is.EqualTo(67));
            Assert.That(player.Adaptability, Is.EqualTo(62));
        }

        [Test]
        public void OrganizationsJsonMapsToOrganizationState()
        {
            string organizationsJson = ReadSeedFile("Assets/_Project/Data/Authored/PrototypeSeedData/organizations.json");
            var organizations = new PrototypeContentLoader().LoadOrganizations(organizationsJson);

            var organization = organizations.First(o => o.Id == "red_wolves");
            Assert.That(organization.DisplayName, Is.EqualTo("Red Wolves"));
            Assert.That(organization.ShortName, Is.EqualTo("RW"));
        }

        [Test]
        public void LoadedSeedDataBuildsValidWorldWithMinimalRoster()
        {
            var loader = new PrototypeContentLoader();

            PrototypeContentSet content = loader.LoadAll(
                ReadSeedFile("Assets/_Project/Data/Authored/PrototypeSeedData/heroes.json"),
                ReadSeedFile("Assets/_Project/Data/Authored/PrototypeSeedData/players.json"),
                ReadSeedFile("Assets/_Project/Data/Authored/PrototypeSeedData/organizations.json"));

            IReadOnlyList<PlayerState> comfortPlayers =
                new PlayerHeroComfortGenerator().Apply(new NewCareerConfig("Comfort", 2026, 12345), content.Players, content.Heroes);

            PlayerState player = comfortPlayers.First(p => p.Id == "player_001");
            OrganizationState organization = content.Organizations.First(o => o.Id == "red_wolves");

            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>(organization.Id, new[]
                    {
                        new KeyValuePair<string, RosterSlotState>(player.Id, new RosterSlotState("Balanced"))
                    })
                },
                Array.Empty<string>());

            SaveWorld world = new WorldGenerator().Generate(
                new NewCareerConfig("Prototype Seed Data", 2026, 12345),
                content.Heroes,
                comfortPlayers,
                content.Organizations,
                roster,
                new[] { new LeagueGenerator().GeneratePrototypeLeague(content.Organizations) });

            WorldValidationResult result = new WorldValidator().Validate(world);
            Assert.That(result.IsValid, Is.True, string.Join("\n", result.Errors));
            Assert.That(world.Roster.SlotsByOrganizationId[organization.Id][player.Id].TrainingRegimen, Is.EqualTo("Balanced"));
        }
    }
}


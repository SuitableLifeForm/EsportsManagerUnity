using System.Collections.Generic;
using System.IO;
using System.Linq;
using EsportsManager.Application.Bootstrap;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Generation;
using EsportsManager.Domain.Save;
using EsportsManager.Infrastructure.ContentLoading;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class NewCareerBootstrapperTests
    {
        [Test]
        public void BootstrapCreatesValidWorldAndDistributesRostersAndFreeAgents()
        {
            PrototypeContentSet content = LoadPrototypeSeedContent();

            NewCareerBootstrapResult result = new NewCareerBootstrapper().Bootstrap(
                new NewCareerConfig("Bootstrap Test", 2026, 12345),
                content);

            Assert.That(result.ValidationResult.IsValid, Is.True, string.Join("\n", result.ValidationResult.Errors));

            SaveWorld world = result.World;
            Assert.That(world, Is.Not.Null);
            Assert.That(world.Players.All(p => p.HeroComfort != null), Is.True);

            var rosteredPlayerIds = new HashSet<string>();
            foreach (KeyValuePair<string, IReadOnlyDictionary<string, RosterSlotState>> orgSlots in world.Roster.SlotsByOrganizationId)
            {
                Assert.That(orgSlots.Value.Count, Is.LessThanOrEqualTo(3));
                foreach (string playerId in orgSlots.Value.Keys)
                {
                    rosteredPlayerIds.Add(playerId);
                }
            }

            var freeAgentIds = new HashSet<string>(world.Roster.FreeAgentPlayerIds);

            Assert.That(freeAgentIds.Overlaps(rosteredPlayerIds), Is.False);
            Assert.That(freeAgentIds.Count + rosteredPlayerIds.Count, Is.EqualTo(world.Players.Count));
        }

        [Test]
        public void SameSeedProducesSameAssignment()
        {
            PrototypeContentSet content = CreateLargeTestContentSet(players: 60, organizations: 10);

            string a = BootstrapSignature(seed: 123, content);
            string b = BootstrapSignature(seed: 123, content);

            Assert.That(a, Is.EqualTo(b));
        }

        [Test]
        public void DifferentSeedsUsuallyProduceDifferentAssignment()
        {
            PrototypeContentSet content = CreateLargeTestContentSet(players: 90, organizations: 10);

            string a = BootstrapSignature(seed: 111, content);
            string b = BootstrapSignature(seed: 222, content);

            Assert.That(a, Is.Not.EqualTo(b));
        }

        private static string BootstrapSignature(int seed, PrototypeContentSet content)
        {
            NewCareerBootstrapResult result = new NewCareerBootstrapper().Bootstrap(
                new NewCareerConfig("Bootstrap Signature", 2026, seed),
                content);

            Assert.That(result.ValidationResult.IsValid, Is.True, string.Join("\n", result.ValidationResult.Errors));

            var parts = new List<string>();

            foreach (var orgId in result.World.Roster.SlotsByOrganizationId.Keys.OrderBy(id => id, System.StringComparer.Ordinal))
            {
                var playerIds = result.World.Roster.SlotsByOrganizationId[orgId].Keys.OrderBy(id => id, System.StringComparer.Ordinal);
                parts.Add($"{orgId}:[{string.Join(",", playerIds)}]");
            }

            var freeAgents = result.World.Roster.FreeAgentPlayerIds.OrderBy(id => id, System.StringComparer.Ordinal);
            parts.Add($"FA:[{string.Join(",", freeAgents)}]");

            var rostered = new HashSet<string>(
                result.World.Roster.SlotsByOrganizationId.Values.SelectMany(v => v.Keys),
                System.StringComparer.Ordinal);
            var fa = new HashSet<string>(result.World.Roster.FreeAgentPlayerIds, System.StringComparer.Ordinal);

            Assert.That(rostered.Overlaps(fa), Is.False);
            Assert.That(rostered.Count + fa.Count, Is.EqualTo(result.World.Players.Count));

            return string.Join("|", parts);
        }

        private static PrototypeContentSet CreateLargeTestContentSet(int players, int organizations)
        {
            var heroes = new[]
                {
                    new HeroDefinition("hero_001", "Blazewing", 92, 19, 1.1f),
                    new HeroDefinition("hero_002", "Stonejaw", 126, 15, 0.82f),
                    new HeroDefinition("hero_003", "Mistfang", 84, 21, 1.25f),
                    new HeroDefinition("hero_004", "Ironveil", 110, 17, 0.95f),
                };

            var playerList = new List<PlayerState>(players);
            var comfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());
            for (int i = 1; i <= players; i++)
            {
                playerList.Add(new PlayerState(
                    $"player_{i:000}",
                    "First",
                    $"Last{i:000}",
                    $"Handle{i:000}",
                    "carry",
                    50,
                    50,
                    comfort));
            }

            var orgList = new List<OrganizationState>(organizations);
            for (int i = 1; i <= organizations; i++)
            {
                orgList.Add(new OrganizationState($"org_{i:000}", $"Org {i:000}", $"O{i:000}"));
            }

            return new PrototypeContentSet(heroes, playerList, orgList);
        }

        private static PrototypeContentSet LoadPrototypeSeedContent()
        {
            string projectRoot = FindProjectRoot(Directory.GetCurrentDirectory());
            string heroesJson = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Project/Data/Authored/PrototypeSeedData/heroes.json"));
            string playersJson = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Project/Data/Authored/PrototypeSeedData/players.json"));
            string organizationsJson = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Project/Data/Authored/PrototypeSeedData/organizations.json"));

            return new PrototypeContentLoader().LoadAll(heroesJson, playersJson, organizationsJson);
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
    }
}


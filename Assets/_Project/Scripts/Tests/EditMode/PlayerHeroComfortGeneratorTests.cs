using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Generation;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class PlayerHeroComfortGeneratorTests
    {
        [Test]
        public void SameSeedProducesSameComfortState()
        {
            var heroes = CreateHeroes(count: 8);
            var players = CreatePlayers(count: 25);

            var a = new PlayerHeroComfortGenerator().Apply(new NewCareerConfig("A", 2026, 12345), players, heroes);
            var b = new PlayerHeroComfortGenerator().Apply(new NewCareerConfig("A", 2026, 12345), players, heroes);

            Assert.That(Signature(a), Is.EqualTo(Signature(b)));
        }

        [Test]
        public void DifferentSeedsCanProduceDifferentComfortState()
        {
            var heroes = CreateHeroes(count: 12);
            var players = CreatePlayers(count: 60);

            var a = new PlayerHeroComfortGenerator().Apply(new NewCareerConfig("A", 2026, 111), players, heroes);
            var b = new PlayerHeroComfortGenerator().Apply(new NewCareerConfig("A", 2026, 222), players, heroes);

            Assert.That(Signature(a), Is.Not.EqualTo(Signature(b)));
        }

        [Test]
        public void GeneratedComfortRangesAndLimitsHold()
        {
            var heroes = CreateHeroes(count: 10);
            var players = CreatePlayers(count: 40);

            var outputPlayers = new PlayerHeroComfortGenerator().Apply(new NewCareerConfig("A", 2026, 98765), players, heroes);

            foreach (PlayerState player in outputPlayers)
            {
                Assert.That(player.HeroComfort, Is.Not.Null);
                Assert.That(player.HeroComfort.DefaultComfort, Is.InRange(35, 55));
                Assert.That(player.HeroComfort.SpecificHeroComfortByHeroId.Count, Is.LessThanOrEqualTo(4));

                foreach (int value in player.HeroComfort.SpecificHeroComfortByHeroId.Values)
                {
                    Assert.That(value, Is.InRange(65, 95));
                }
            }
        }

        private static string Signature(IReadOnlyList<PlayerState> players)
        {
            var parts = new List<string>();

            foreach (PlayerState player in players.OrderBy(p => p.Id, System.StringComparer.Ordinal))
            {
                var heroParts = player.HeroComfort.SpecificHeroComfortByHeroId
                    .OrderBy(pair => pair.Key, System.StringComparer.Ordinal)
                    .Select(pair => $"{pair.Key}:{pair.Value}");
                parts.Add($"{player.Id}|D:{player.HeroComfort.DefaultComfort}|H:[{string.Join(",", heroParts)}]");
            }

            return string.Join("\n", parts);
        }

        private static IReadOnlyList<PlayerState> CreatePlayers(int count)
        {
            var players = new List<PlayerState>(count);
            var placeholderComfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());
            for (int i = 1; i <= count; i++)
            {
                players.Add(new PlayerState(
                    $"player_{i:000}",
                    "First",
                    $"Last{i:000}",
                    $"Handle{i:000}",
                    "carry",
                    50,
                    50,
                    placeholderComfort));
            }

            return players;
        }

        private static IReadOnlyList<HeroDefinition> CreateHeroes(int count)
        {
            var heroes = new List<HeroDefinition>(count);
            for (int i = 1; i <= count; i++)
            {
                heroes.Add(new HeroDefinition($"hero_{i:000}", $"Hero {i:000}", 100, 10, 1.0f));
            }

            return heroes;
        }
    }
}


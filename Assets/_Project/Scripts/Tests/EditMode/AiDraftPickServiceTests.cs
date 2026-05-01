using System.Collections.Generic;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class AiDraftPickServiceTests
    {
        [Test]
        public void ChooseHeroId_PicksHighestComfortHero()
        {
            var heroes = new[]
            {
                new HeroDefinition("hero_low", "Low", 10, 1, 1f),
                new HeroDefinition("hero_high", "High", 10, 1, 1f),
                new HeroDefinition("h3", "H3", 10, 1, 1f),
                new HeroDefinition("h4", "H4", 10, 1, 1f),
                new HeroDefinition("h5", "H5", 10, 1, 1f),
                new HeroDefinition("h6", "H6", 10, 1, 1f),
            };

            var comfort = new PlayerHeroComfortProfile(
                defaultComfort: 50,
                specificHeroComfortByHeroId: new Dictionary<string, int>
                {
                    ["hero_low"] = 60,
                    ["hero_high"] = 95,
                });

            var session = new DraftSession(
                "org_a",
                "org_b",
                new[] { Player("a1", comfort), Player("a2"), Player("a3") },
                new[] { Player("b1"), Player("b2"), Player("b3") },
                heroes,
                draftSeed: 1);

            string choice = new AiDraftPickService().ChooseHeroId(session);
            Assert.That(choice, Is.EqualTo("hero_high"));
        }

        [Test]
        public void ChooseHeroId_TieBreaksEqualComfortByHeroRating()
        {
            var heroes = new[]
            {
                new HeroDefinition("hero_low_rating", "Low", 10, 1, 1f),   // 12
                new HeroDefinition("hero_high_rating", "High", 20, 5, 1f), // 26
                new HeroDefinition("h3", "H3", 10, 1, 1f),
                new HeroDefinition("h4", "H4", 10, 1, 1f),
                new HeroDefinition("h5", "H5", 10, 1, 1f),
                new HeroDefinition("h6", "H6", 10, 1, 1f),
            };

            var comfort = new PlayerHeroComfortProfile(
                defaultComfort: 50,
                specificHeroComfortByHeroId: new Dictionary<string, int>
                {
                    ["hero_low_rating"] = 80,
                    ["hero_high_rating"] = 80,
                });

            var session = new DraftSession(
                "org_a",
                "org_b",
                new[] { Player("a1", comfort), Player("a2"), Player("a3") },
                new[] { Player("b1"), Player("b2"), Player("b3") },
                heroes,
                draftSeed: 1);

            string choice = new AiDraftPickService().ChooseHeroId(session);
            Assert.That(choice, Is.EqualTo("hero_high_rating"));
        }

        private static PlayerState Player(string id, PlayerHeroComfortProfile comfort = null)
        {
            return new PlayerState(
                id,
                "First",
                "Last",
                id,
                "carry",
                50,
                50,
                comfort ?? new PlayerHeroComfortProfile(50, new Dictionary<string, int>()));
        }
    }
}


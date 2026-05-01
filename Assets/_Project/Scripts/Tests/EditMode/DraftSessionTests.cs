using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class DraftSessionTests
    {
        [Test]
        public void SessionStartsAtFirstPickForOrganizationA()
        {
            DraftSession session = CreateSession();
            Assert.That(session.IsComplete, Is.False);
            Assert.That(session.CurrentPickIndex, Is.EqualTo(0));
            Assert.That(session.CurrentPickerOrganizationId, Is.EqualTo("org_a"));
            Assert.That(session.CurrentPickPlayer.Id, Is.EqualTo("a1"));
        }

        [Test]
        public void FixedPickOrderIsRespected()
        {
            DraftSession session = CreateSession();

            var expectedOrgs = new[] { "org_a", "org_b", "org_b", "org_a", "org_a", "org_b" };
            var seen = new List<string>();

            foreach (string heroId in session.AvailableHeroes.Select(h => h.Id).Take(6).ToList())
            {
                seen.Add(session.CurrentPickerOrganizationId);
                session.SubmitPick(heroId);
            }

            Assert.That(seen, Is.EqualTo(expectedOrgs));
            Assert.That(session.IsComplete, Is.True);
        }

        [Test]
        public void CurrentPickPlayerUsesNextUnpickedPlayerPerTeam()
        {
            DraftSession session = CreateSession();

            // A picks for a1
            session.SubmitPick("hero_1");
            Assert.That(session.CurrentPickerOrganizationId, Is.EqualTo("org_b"));
            Assert.That(session.CurrentPickPlayer.Id, Is.EqualTo("b1"));

            // B picks for b1
            session.SubmitPick("hero_2");
            Assert.That(session.CurrentPickerOrganizationId, Is.EqualTo("org_b"));
            Assert.That(session.CurrentPickPlayer.Id, Is.EqualTo("b2"));

            // B picks for b2
            session.SubmitPick("hero_3");
            Assert.That(session.CurrentPickerOrganizationId, Is.EqualTo("org_a"));
            Assert.That(session.CurrentPickPlayer.Id, Is.EqualTo("a2"));
        }

        [Test]
        public void SubmitPickRecordsPickRemovesHeroAddsEventAndAdvances()
        {
            DraftSession session = CreateSession();
            int initialHeroCount = session.AvailableHeroes.Count;

            session.SubmitPick("hero_1");

            Assert.That(session.AvailableHeroes.Count, Is.EqualTo(initialHeroCount - 1));
            Assert.That(session.AvailableHeroes.Any(h => h.Id == "hero_1"), Is.False);
            Assert.That(session.SubmittedPicks.Count, Is.EqualTo(1));
            Assert.That(session.PickEvents.Count, Is.EqualTo(1));
            Assert.That(session.SubmittedPicks[0].OrganizationId, Is.EqualTo("org_a"));
            Assert.That(session.SubmittedPicks[0].PlayerId, Is.EqualTo("a1"));
            Assert.That(session.SubmittedPicks[0].HeroId, Is.EqualTo("hero_1"));
            Assert.That(session.CurrentPickIndex, Is.EqualTo(1));
        }

        [Test]
        public void SubmitPickRejectsUnavailableHero()
        {
            DraftSession session = CreateSession();
            Assert.That(() => session.SubmitPick("hero_missing"), Throws.ArgumentException);
        }

        [Test]
        public void SubmitPickRejectsDuplicateHero()
        {
            DraftSession session = CreateSession();
            session.SubmitPick("hero_1");

            // hero_1 removed from pool, so this is unavailable.
            Assert.That(() => session.SubmitPick("hero_1"), Throws.ArgumentException);
        }

        [Test]
        public void CompletedSessionBuildsDraftResultAndLineups()
        {
            DraftSession session = CreateSession();
            session.SubmitPick("hero_1");
            session.SubmitPick("hero_2");
            session.SubmitPick("hero_3");
            session.SubmitPick("hero_4");
            session.SubmitPick("hero_5");
            session.SubmitPick("hero_6");

            DraftResultState result = session.BuildDraftResult();
            (TeamLineupState aLineup, TeamLineupState bLineup) = session.BuildTeamLineups();

            Assert.That(result.OrganizationAId, Is.EqualTo("org_a"));
            Assert.That(result.OrganizationBId, Is.EqualTo("org_b"));
            Assert.That(result.DraftSeed, Is.EqualTo(999));
            Assert.That(result.TeamPicks.Count, Is.EqualTo(6));
            Assert.That(result.PickEvents.Count, Is.EqualTo(6));

            Assert.That(aLineup.OrganizationId, Is.EqualTo("org_a"));
            Assert.That(bLineup.OrganizationId, Is.EqualTo("org_b"));
            Assert.That(aLineup.Assignments.Count, Is.EqualTo(3));
            Assert.That(bLineup.Assignments.Count, Is.EqualTo(3));
        }

        private static DraftSession CreateSession()
        {
            var heroes = Enumerable.Range(1, 6)
                .Select(i => new HeroDefinition($"hero_{i}", $"Hero {i}", 10, 1, 1f))
                .ToList();

            var comfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());
            var teamA = new[]
            {
                new PlayerState("a1", "A", "1", "a1", "carry", 50, 50, comfort),
                new PlayerState("a2", "A", "2", "a2", "carry", 50, 50, comfort),
                new PlayerState("a3", "A", "3", "a3", "carry", 50, 50, comfort),
            };

            var teamB = new[]
            {
                new PlayerState("b1", "B", "1", "b1", "carry", 50, 50, comfort),
                new PlayerState("b2", "B", "2", "b2", "carry", 50, 50, comfort),
                new PlayerState("b3", "B", "3", "b3", "carry", 50, 50, comfort),
            };

            return new DraftSession("org_a", "org_b", teamA, teamB, heroes, draftSeed: 999);
        }
    }
}


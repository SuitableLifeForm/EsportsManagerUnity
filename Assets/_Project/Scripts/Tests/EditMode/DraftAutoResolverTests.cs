using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class DraftAutoResolverTests
    {
        [Test]
        public void ResolveToCompletion_CompletesAiOnlyDraft()
        {
            DraftSession session = CreateSession();
            DraftResolution resolution = new DraftAutoResolver(new AiDraftPickService()).ResolveToCompletion(session);

            Assert.That(session.IsComplete, Is.True);
            Assert.That(resolution.DraftResult.TeamPicks.Count, Is.EqualTo(6));
            Assert.That(resolution.DraftResult.PickEvents.Count, Is.EqualTo(6));
            Assert.That(resolution.TeamALineup.Assignments.Count, Is.EqualTo(3));
            Assert.That(resolution.TeamBLineup.Assignments.Count, Is.EqualTo(3));
        }

        [Test]
        public void ProcessAiPicksUntilControlledTurn_StopsOnControlledOrganization()
        {
            DraftSession session = CreateSession();
            var resolver = new DraftAutoResolver(new AiDraftPickService());

            // Stop when it's org_a's turn. At start it's org_a's turn, so no picks should occur.
            resolver.ProcessAiPicksUntilControlledTurn(session, new HashSet<string> { "org_a" });
            Assert.That(session.CurrentPickIndex, Is.EqualTo(0));

            // Let AI pick one (org_a), then stop when org_b is controlled (now org_b turn).
            session.SubmitPick("hero_1");
            resolver.ProcessAiPicksUntilControlledTurn(session, new HashSet<string> { "org_b" });
            Assert.That(session.CurrentPickerOrganizationId, Is.EqualTo("org_b"));
            Assert.That(session.CurrentPickIndex, Is.EqualTo(1));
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


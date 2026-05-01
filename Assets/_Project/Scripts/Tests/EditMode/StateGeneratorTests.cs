using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Generation;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class StateGeneratorTests
    {
        [Test]
        public void PlayerStateGenerator_isPassThroughCopy()
        {
            var config = new NewCareerConfig("Test", 2026, 123);
            var comfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());
            var prototype = new[]
            {
                new PlayerState("player_001", "A", "B", "C", "carry", 50, 50, comfort),
                new PlayerState("player_002", "D", "E", "F", "support", 60, 40, comfort),
            };

            IReadOnlyList<PlayerState> generated = new PlayerStateGenerator().Generate(config, prototype);

            Assert.That(generated.Select(p => p.Id), Is.EqualTo(prototype.Select(p => p.Id)));
            Assert.That(generated.Select(p => p.Handle), Is.EqualTo(prototype.Select(p => p.Handle)));
            Assert.That(ReferenceEquals(generated[0], prototype[0]), Is.False);
        }

        [Test]
        public void OrganizationStateGenerator_isPassThroughCopy()
        {
            var config = new NewCareerConfig("Test", 2026, 123);
            var prototype = new[]
            {
                new OrganizationState("org_001", "Org 1", "O1"),
                new OrganizationState("org_002", "Org 2", "O2"),
            };

            IReadOnlyList<OrganizationState> generated = new OrganizationStateGenerator().Generate(config, prototype);

            Assert.That(generated.Select(o => o.Id), Is.EqualTo(prototype.Select(o => o.Id)));
            Assert.That(generated.Select(o => o.ShortName), Is.EqualTo(prototype.Select(o => o.ShortName)));
            Assert.That(ReferenceEquals(generated[0], prototype[0]), Is.False);
        }
    }
}


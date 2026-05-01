using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Common;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class DeterministicRandomTests
    {
        [TestCase("abc", 440920331)]
        [TestCase("new_career_roster_assignment", 501753638)]
        [TestCase("RosterAssignment", 1614414287)]
        [TestCase("carry", 1880348208)]
        public void GenerateSeedFromText_matchesGodot(string text, int expected)
        {
            Assert.That(DeterministicRandom.GenerateSeedFromText(text), Is.EqualTo(expected));
        }

        [Test]
        public void DeriveSeed_matchesGodot()
        {
            Assert.That(
                DeterministicRandom.DeriveSeed(12345, "new_career_roster_assignment"),
                Is.EqualTo(501765983));
            Assert.That(
                DeterministicRandom.DeriveSeed(12345, "RosterAssignment"),
                Is.EqualTo(1614426632));
        }

        [Test]
        public void ShuffleInPlace_isDeterministicForSameSeed()
        {
            var a = Enumerable.Range(0, 20).ToList();
            var b = Enumerable.Range(0, 20).ToList();

            var rng1 = new DeterministicRandom.Rng(123);
            var rng2 = new DeterministicRandom.Rng(123);

            DeterministicRandom.ShuffleInPlace(a, rng1);
            DeterministicRandom.ShuffleInPlace(b, rng2);

            Assert.That(a, Is.EqualTo(b));
        }

        [Test]
        public void ShuffleInPlace_usuallyDiffersForDifferentSeeds()
        {
            var a = Enumerable.Range(0, 30).ToList();
            var b = Enumerable.Range(0, 30).ToList();

            DeterministicRandom.ShuffleInPlace(a, new DeterministicRandom.Rng(1));
            DeterministicRandom.ShuffleInPlace(b, new DeterministicRandom.Rng(2));

            Assert.That(a, Is.Not.EqualTo(b));
        }
    }
}


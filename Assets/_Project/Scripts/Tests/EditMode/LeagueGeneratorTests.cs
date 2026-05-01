using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class LeagueGeneratorTests
    {
        [Test]
        public void GeneratePrototypeLeagueCreatesValidScheduleForEightOrganizations()
        {
            IReadOnlyList<OrganizationState> orgs = Enumerable.Range(1, 8)
                .Select(i => new OrganizationState($"org_{i:000}", $"Org {i:000}", $"O{i:000}"))
                .ToList();

            CompetitionState league = new LeagueGenerator().GeneratePrototypeLeague(orgs);

            Assert.That(league.Id, Is.EqualTo("prototype_league_01"));
            Assert.That(league.ParticipantOrganizationIds.Count, Is.EqualTo(8));
            Assert.That(league.TotalRounds, Is.EqualTo(7));
            Assert.That(league.Schedule.Count, Is.EqualTo(7));

            foreach (CompetitionRoundState round in league.Schedule)
            {
                Assert.That(round.RoundNumber, Is.GreaterThanOrEqualTo(1));
                Assert.That(round.Series.Count, Is.EqualTo(4));

                foreach (CompetitionSeriesState series in round.Series)
                {
                    Assert.That(series.ScheduledDay, Is.EqualTo(round.RoundNumber * 2));
                    Assert.That(series.Resolved, Is.False);
                    Assert.That(series.OrganizationAId, Is.Not.EqualTo(series.OrganizationBId));
                    Assert.That(league.ParticipantOrganizationIds, Does.Contain(series.OrganizationAId));
                    Assert.That(league.ParticipantOrganizationIds, Does.Contain(series.OrganizationBId));
                }
            }
        }
    }
}


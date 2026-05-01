using System;
using System.Collections.Generic;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Generation
{
    public sealed class WorldGenerator
    {
        public SaveWorld Generate(
            NewCareerConfig config,
            IEnumerable<HeroDefinition> heroes,
            IEnumerable<PlayerState> players,
            IEnumerable<OrganizationState> organizations,
            RosterState roster,
            IEnumerable<CompetitionState> competitions)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            return new SaveWorld(
                new CareerState(config.CareerName, config.StartingSeason, config.Seed),
                new HeroCatalog(heroes),
                players,
                organizations,
                roster,
                competitions);
        }
    }
}

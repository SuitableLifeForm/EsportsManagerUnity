using System;
using System.Collections.Generic;

namespace EsportsManager.Domain.Save
{
    public sealed class PlayerHeroComfortProfile
    {
        public PlayerHeroComfortProfile(int defaultComfort, IReadOnlyDictionary<string, int> specificHeroComfortByHeroId)
        {
            DefaultComfort = defaultComfort;
            SpecificHeroComfortByHeroId = specificHeroComfortByHeroId ?? throw new ArgumentNullException(nameof(specificHeroComfortByHeroId));
        }

        public int DefaultComfort { get; }
        public IReadOnlyDictionary<string, int> SpecificHeroComfortByHeroId { get; }
    }
}


using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Generation
{
    public sealed class PlayerStateGenerator
    {
        public IReadOnlyList<PlayerState> Generate(NewCareerConfig config, IEnumerable<PlayerState> prototypePlayers)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (prototypePlayers == null)
            {
                throw new ArgumentNullException(nameof(prototypePlayers));
            }

            // Pass-through generator for now (explicit generation pass, matching Godot intent).
            return prototypePlayers
                .Select(p => new PlayerState(
                    p.Id,
                    p.FirstName,
                    p.LastName,
                    p.Handle,
                    p.PrimaryRole,
                    p.SkillRating,
                    p.Adaptability,
                    p.HeroComfort))
                .ToList();
        }
    }
}


using System;
using System.Collections.Generic;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Match
{
    public sealed class AiDraftPickService
    {
        public string ChooseHeroId(DraftSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            PlayerState player = session.CurrentPickPlayer;
            if (player == null)
            {
                return "";
            }

            IReadOnlyList<HeroDefinition> availableHeroes = session.AvailableHeroes;
            if (availableHeroes == null || availableHeroes.Count == 0)
            {
                return "";
            }

            int bestComfort = int.MinValue;
            float bestRating = float.MinValue;
            string bestHeroId = "";

            foreach (HeroDefinition hero in availableHeroes)
            {
                if (hero == null || string.IsNullOrWhiteSpace(hero.Id))
                {
                    continue;
                }

                int comfort = GetComfort(player, hero.Id);
                float rating = hero.Health + hero.Attack + hero.AttackSpeed;

                if (comfort > bestComfort)
                {
                    bestComfort = comfort;
                    bestRating = rating;
                    bestHeroId = hero.Id;
                }
                else if (comfort == bestComfort && rating > bestRating)
                {
                    bestRating = rating;
                    bestHeroId = hero.Id;
                }
            }

            return bestHeroId;
        }

        private static int GetComfort(PlayerState player, string heroId)
        {
            if (player?.HeroComfort == null)
            {
                return 0;
            }

            if (player.HeroComfort.SpecificHeroComfortByHeroId != null
                && !string.IsNullOrWhiteSpace(heroId)
                && player.HeroComfort.SpecificHeroComfortByHeroId.TryGetValue(heroId, out int specific))
            {
                return specific;
            }

            return player.HeroComfort.DefaultComfort;
        }
    }
}


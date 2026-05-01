using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;
using Newtonsoft.Json;

namespace EsportsManager.Infrastructure.ContentLoading
{
    public sealed class PrototypeContentLoader
    {
        public PrototypeContentSet LoadAll(string heroesJson, string playersJson, string organizationsJson)
        {
            return new PrototypeContentSet(
                LoadHeroes(heroesJson),
                LoadPlayers(playersJson),
                LoadOrganizations(organizationsJson));
        }

        public IReadOnlyList<HeroDefinition> LoadHeroes(string rawJson)
        {
            List<HeroSeedDto> dtos = DeserializeArray<HeroSeedDto>(rawJson);
            return dtos
                .Select(dto => new HeroDefinition(dto.Id, dto.Name, dto.Health, dto.Attack, dto.AttackSpeed))
                .ToList();
        }

        public IReadOnlyList<PlayerState> LoadPlayers(string rawJson)
        {
            List<PlayerSeedDto> dtos = DeserializeArray<PlayerSeedDto>(rawJson);
            return dtos
                .Select(dto => new PlayerState(
                    dto.Id,
                    dto.FirstName,
                    dto.LastName,
                    dto.Handle,
                    dto.PrimaryRole,
                    dto.SkillRating,
                    dto.Adaptability,
                    null))
                .ToList();
        }

        public IReadOnlyList<OrganizationState> LoadOrganizations(string rawJson)
        {
            List<OrganizationSeedDto> dtos = DeserializeArray<OrganizationSeedDto>(rawJson);
            return dtos
                .Select(dto => new OrganizationState(dto.Id, dto.Name, dto.ShortName))
                .ToList();
        }

        private static List<TDto> DeserializeArray<TDto>(string rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                throw new ArgumentException("JSON is required.", nameof(rawJson));
            }

            try
            {
                var result = JsonConvert.DeserializeObject<List<TDto>>(rawJson);
                if (result == null)
                {
                    throw new InvalidOperationException("JSON did not deserialize to an array.");
                }

                return result;
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("Invalid JSON.", ex);
            }
        }

        private sealed class HeroSeedDto
        {
            [JsonProperty("id")]
            public string Id { get; set; }

            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("health")]
            public int Health { get; set; }

            [JsonProperty("attack")]
            public int Attack { get; set; }

            [JsonProperty("attack_speed")]
            public float AttackSpeed { get; set; }
        }

        private sealed class PlayerSeedDto
        {
            [JsonProperty("id")]
            public string Id { get; set; }

            [JsonProperty("first_name")]
            public string FirstName { get; set; }

            [JsonProperty("last_name")]
            public string LastName { get; set; }

            [JsonProperty("handle")]
            public string Handle { get; set; }

            [JsonProperty("primary_role")]
            public string PrimaryRole { get; set; }

            [JsonProperty("skill_rating")]
            public int SkillRating { get; set; }

            [JsonProperty("adaptability")]
            public int Adaptability { get; set; }
        }

        private sealed class OrganizationSeedDto
        {
            [JsonProperty("id")]
            public string Id { get; set; }

            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("short_name")]
            public string ShortName { get; set; }
        }
    }
}

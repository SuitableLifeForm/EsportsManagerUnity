using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Generation
{
    public sealed class OrganizationStateGenerator
    {
        public IReadOnlyList<OrganizationState> Generate(NewCareerConfig config, IEnumerable<OrganizationState> prototypeOrganizations)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (prototypeOrganizations == null)
            {
                throw new ArgumentNullException(nameof(prototypeOrganizations));
            }

            // Pass-through generator for now (explicit generation pass, matching Godot intent).
            return prototypeOrganizations
                .Select(o => new OrganizationState(o.Id, o.DisplayName, o.ShortName))
                .ToList();
        }
    }
}


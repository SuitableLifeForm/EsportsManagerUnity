using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Validation
{
    public sealed class WorldValidationResult
    {
        public WorldValidationResult(IEnumerable<string> errors)
        {
            Errors = errors?.ToList() ?? throw new ArgumentNullException(nameof(errors));
        }

        public IReadOnlyList<string> Errors { get; }
        public bool IsValid => Errors.Count == 0;
    }
}

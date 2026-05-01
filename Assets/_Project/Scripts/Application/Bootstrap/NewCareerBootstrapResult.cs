using EsportsManager.Domain.Save;
using EsportsManager.Domain.Validation;

namespace EsportsManager.Application.Bootstrap
{
    public sealed class NewCareerBootstrapResult
    {
        public NewCareerBootstrapResult(SaveWorld world, WorldValidationResult validationResult)
        {
            World = world;
            ValidationResult = validationResult;
        }

        public SaveWorld World { get; }
        public WorldValidationResult ValidationResult { get; }
    }
}


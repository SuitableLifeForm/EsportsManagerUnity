namespace EsportsManager.Domain.Save
{
    public sealed class RosterSlotState
    {
        public RosterSlotState(string trainingRegimen)
        {
            TrainingRegimen = trainingRegimen;
        }

        public string TrainingRegimen { get; }
    }
}

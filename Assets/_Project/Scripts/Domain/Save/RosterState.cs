using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Save
{
    public sealed class RosterState
    {
        private readonly Dictionary<string, Dictionary<string, RosterSlotState>> slotsByOrganizationId;
        private readonly Dictionary<string, List<KeyValuePair<string, RosterSlotState>>> slotEntriesByOrganizationId;
        private readonly Dictionary<string, IReadOnlyDictionary<string, RosterSlotState>> slotsByOrganizationIdView;
        private readonly Dictionary<string, IReadOnlyList<KeyValuePair<string, RosterSlotState>>> slotEntriesByOrganizationIdView;

        public RosterState(
            IEnumerable<KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>> slotEntriesByOrganizationId,
            IEnumerable<string> freeAgentPlayerIds)
        {
            slotsByOrganizationId = new Dictionary<string, Dictionary<string, RosterSlotState>>(StringComparer.Ordinal);
            this.slotEntriesByOrganizationId =
                new Dictionary<string, List<KeyValuePair<string, RosterSlotState>>>(StringComparer.Ordinal);
            slotsByOrganizationIdView = new Dictionary<string, IReadOnlyDictionary<string, RosterSlotState>>(StringComparer.Ordinal);
            slotEntriesByOrganizationIdView =
                new Dictionary<string, IReadOnlyList<KeyValuePair<string, RosterSlotState>>>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>> organizationSlots in
                     slotEntriesByOrganizationId ?? throw new ArgumentNullException(nameof(slotEntriesByOrganizationId)))
            {
                string organizationId = organizationSlots.Key;
                var entries = (organizationSlots.Value ?? throw new ArgumentNullException(nameof(slotEntriesByOrganizationId)))
                    .ToList();

                this.slotEntriesByOrganizationId[organizationId] = entries;
                slotEntriesByOrganizationIdView[organizationId] = entries;

                var slotsByPlayerId = new Dictionary<string, RosterSlotState>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, RosterSlotState> entry in entries)
                {
                    slotsByPlayerId[entry.Key] = entry.Value;
                }

                slotsByOrganizationId[organizationId] = slotsByPlayerId;
                slotsByOrganizationIdView[organizationId] = slotsByPlayerId;
            }

            FreeAgentPlayerIds = (freeAgentPlayerIds ?? throw new ArgumentNullException(nameof(freeAgentPlayerIds))).ToList();
        }

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, RosterSlotState>> SlotsByOrganizationId =>
            slotsByOrganizationIdView;

        public IReadOnlyDictionary<string, IReadOnlyList<KeyValuePair<string, RosterSlotState>>> SlotEntriesByOrganizationId =>
            slotEntriesByOrganizationIdView;

        public IReadOnlyList<string> FreeAgentPlayerIds { get; }
    }
}

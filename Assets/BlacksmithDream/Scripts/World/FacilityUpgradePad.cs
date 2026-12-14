using System;
using BlacksmithDream.Player;
using UnityEngine;

namespace BlacksmithDream.World
{
    /// <summary>
    /// Shared reusable Upgrade Pad controller used across all facilities (Mine, Forge, Shop, Mercenary Office).
    /// Binds a facilityId to the common green up-arrow UpgradePad prefab and emits an entry-only event
    /// so standing on the pad never repeatedly reopens the upgrade menu.
    /// </summary>
    public class FacilityUpgradePad : MonoBehaviour
    {
        [Header("Facility Binding")]
        [SerializeField] private string facilityId = "Mine";
        [SerializeField] private WorkPad workPad;

        public string FacilityId => facilityId;
        public WorkPad Pad => workPad;
        public bool IsOccupied => workPad != null && workPad.IsOccupied;

        public event Action<string> OnUpgradeRequested;

        public static event Action<string, FacilityUpgradePad> OnAnyFacilityUpgradeRequested;

        private void OnEnable()
        {
            if (workPad == null)
                workPad = GetComponent<WorkPad>();
            if (workPad != null)
                workPad.OnEntered += HandlePadEntered;
        }

        private void OnDisable()
        {
            if (workPad != null)
                workPad.OnEntered -= HandlePadEntered;
        }

        private void HandlePadEntered(BlacksmithController player)
        {
            OnUpgradeRequested?.Invoke(facilityId);
            OnAnyFacilityUpgradeRequested?.Invoke(facilityId, this);
        }
    }
}

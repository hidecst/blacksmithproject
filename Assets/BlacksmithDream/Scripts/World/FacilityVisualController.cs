using UnityEngine;

namespace BlacksmithDream.World
{
    /// <summary>
    /// Upgrade-ready visual container for facility stations (Mine, Forge, Shop, Mercenary Office).
    /// Keeps the building 3D mesh strictly isolated under a dedicated 'Visual' child transform
    /// so future facility upgrades can swap level visuals without touching the WorkPad, colliders,
    /// camera anchors, or station gameplay logic.
    /// </summary>
    public class FacilityVisualController : MonoBehaviour
    {
        [Header("Upgradeable Visual Mount")]
        [SerializeField] private string facilityId = "Facility";
        [SerializeField] private Transform visualMount;
        [SerializeField] private GameObject[] levelVisualPrefabs;
        [SerializeField] private int currentVisualLevel = 1;

        public string FacilityId => facilityId;
        public Transform VisualMount => visualMount;
        public int CurrentVisualLevel => currentVisualLevel;
        public GameObject[] LevelVisualPrefabs => levelVisualPrefabs;

        /// <summary>
        /// Swaps the active building model under VisualMount to the requested 1-based upgrade level.
        /// </summary>
        public bool SetVisualLevel(int level)
        {
            if (visualMount == null || levelVisualPrefabs == null || levelVisualPrefabs.Length == 0)
                return false;

            int clampedLevel = Mathf.Clamp(level, 1, levelVisualPrefabs.Length);
            var prefab = levelVisualPrefabs[clampedLevel - 1];
            if (prefab == null)
                return false;

            for (int i = visualMount.childCount - 1; i >= 0; i--)
            {
                var child = visualMount.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            var instance = Instantiate(prefab, visualMount);
            instance.name = $"{facilityId}_Lv{clampedLevel:00}_Visual";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            currentVisualLevel = clampedLevel;
            return true;
        }
    }
}

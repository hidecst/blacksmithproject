using UnityEngine;

namespace BlacksmithDream.World
{
    /// <summary>
    /// Upgrade-ready visual container for facility stations (Mine, Forge, Shop, Mercenary Office).
    /// Supports 1~10 level visual slots under a dedicated 'Visual' child transform so facility upgrades
    /// swap only the building model without touching pads, colliders, or gameplay logic.
    /// If a higher level's model prefab is not yet assigned, gracefully keeps/uses the highest available lower-level model.
    /// </summary>
    public class FacilityVisualController : MonoBehaviour
    {
        [Header("Upgradeable Visual Mount (Lv.1 ~ Lv.10)")]
        [SerializeField] private string facilityId = "Facility";
        [SerializeField] private Transform visualMount;
        [SerializeField] private GameObject[] levelVisualPrefabs = new GameObject[10];
        [SerializeField] private int currentVisualLevel = 1;

        public string FacilityId => facilityId;
        public Transform VisualMount => visualMount;
        public int CurrentVisualLevel => currentVisualLevel;
        public GameObject[] LevelVisualPrefabs => levelVisualPrefabs;

        private GameObject _activePrefabSource;

        /// <summary>
        /// Swaps the active building model under VisualMount for the requested 1-based facility level (1~10).
        /// Falls back to the highest assigned lower-level prefab when higher-level art is not yet authored.
        /// </summary>
        public bool SetVisualLevel(int level)
        {
            if (visualMount == null || levelVisualPrefabs == null || levelVisualPrefabs.Length == 0)
                return false;

            int clampedLevel = Mathf.Clamp(level, 1, levelVisualPrefabs.Length);
            GameObject resolvedPrefab = ResolvePrefabForLevel(clampedLevel);
            if (resolvedPrefab == null)
                return false;

            currentVisualLevel = clampedLevel;

            // Avoid unnecessary destroy/re-instantiate when falling back to the exact same already-mounted prefab
            if (_activePrefabSource == resolvedPrefab && visualMount.childCount == 1)
                return true;

            for (int i = visualMount.childCount - 1; i >= 0; i--)
            {
                var child = visualMount.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            var instance = Instantiate(resolvedPrefab, visualMount);
            instance.name = $"{facilityId}_Lv{clampedLevel:00}_Visual";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            _activePrefabSource = resolvedPrefab;
            return true;
        }

        public GameObject ResolvePrefabForLevel(int level)
        {
            if (levelVisualPrefabs == null || levelVisualPrefabs.Length == 0)
                return null;

            int idx = Mathf.Clamp(level - 1, 0, levelVisualPrefabs.Length - 1);
            for (int i = idx; i >= 0; i--)
            {
                if (levelVisualPrefabs[i] != null)
                    return levelVisualPrefabs[i];
            }
            return null;
        }
    }
}

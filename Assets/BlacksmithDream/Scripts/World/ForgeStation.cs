using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Player;
using UnityEngine;

namespace BlacksmithDream.World
{
    public class ForgeStation : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorkPad workPad;
        [SerializeField] private Transform furnaceMouthPoint;
        [SerializeField] private Transform crateSpawnOrigin;
        [SerializeField] private Transform crateOutputStackRoot;
        [SerializeField] private Transform progressBarAnchor;
        [SerializeField] private GameObject ironOrePrefab;
        [SerializeField] private GameObject ironCratePrefab;
        [SerializeField] private Material oreChunkMaterial;
        [SerializeField] private Material crateWoodMaterial;
        [SerializeField] private Material crateIronMaterial;

        public WorkPad Pad => workPad;
        public GameObject IronOrePrefab => ironOrePrefab;
        public GameObject IronCratePrefab => ironCratePrefab;

        [Header("Visual Stack Limit")]
        [SerializeField] private int maxVisibleStackedCrates = 12;

        public bool IsCrafting { get; private set; }
        public float TickProgress01 { get; private set; }
        public Transform ProgressBarAnchor => progressBarAnchor != null ? progressBarAnchor : transform;

        private BlacksmithController _occupant;
        private CraftRow _activeRecipe;
        private float _tickTimer;
        private GameObject _activeInFlightOre;
        private readonly List<GameObject> _visualCrates = new List<GameObject>();
        private int _craftedCountThisVisit;

        private void OnEnable()
        {
            if (workPad != null)
            {
                workPad.OnEntered += HandlePadEntered;
                workPad.OnExited += HandlePadExited;
            }
        }

        private void OnDisable()
        {
            if (workPad != null)
            {
                workPad.OnEntered -= HandlePadEntered;
                workPad.OnExited -= HandlePadExited;
            }
        }

        private void HandlePadEntered(BlacksmithController player)
        {
            _occupant = player;
            _craftedCountThisVisit = 0;
            if (GameManager.Instance != null && GameManager.Instance.Config.resetTickOnPadExit)
                CancelInProgressTick();
        }

        private void HandlePadExited(BlacksmithController player)
        {
            if (_occupant != null)
                _occupant.SetWorkState(WorkAnimState.Idle);

            _occupant = null;
            _craftedCountThisVisit = 0;
            CancelInProgressTick();
        }

        private void CancelInProgressTick()
        {
            IsCrafting = false;
            TickProgress01 = 0f;
            _tickTimer = 0f;
            _activeRecipe = null;

            if (_activeInFlightOre != null)
            {
                Destroy(_activeInFlightOre);
                _activeInFlightOre = null;
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Inventory != null)
                SyncVisualStackWithInventory(gm.Inventory.GetTotalCrateCount());

            if (_occupant == null && workPad != null && workPad.IsOccupied && workPad.CurrentOccupant != null)
                HandlePadEntered(workPad.CurrentOccupant);

            if (gm == null || _occupant == null || workPad == null || !workPad.IsOccupied)
            {
                if (IsCrafting)
                    CancelInProgressTick();
                return;
            }

            // Pick a recipe if idle
            if (_activeRecipe == null)
            {
                _activeRecipe = gm.Inventory.FindNextCraftableRecipe(gm.DataRepo.GetAllCraftRows());
                if (_activeRecipe == null)
                {
                    IsCrafting = false;
                    TickProgress01 = 0f;
                    _tickTimer = 0f;
                    _occupant.SetWorkState(WorkAnimState.Idle);
                    return;
                }

                // Launch visual parabolic ore matching the active recipe's ore ItemIdx
                StartCraftTickVisual(gm, _activeRecipe.needItemIdx);
            }

            // Verify ore is still available before advancing
            if (gm.Inventory.GetCount(_activeRecipe.needItemIdx) < _activeRecipe.needItemCnt ||
                !gm.Inventory.CanAddCrate(_activeRecipe.resultItemCnt))
            {
                CancelInProgressTick();
                _occupant.SetWorkState(WorkAnimState.Idle);
                return;
            }

            IsCrafting = true;
            _occupant.SetWorkState(WorkAnimState.Crafting);

            float craftTick = Mathf.Max(0.05f, gm.GetEffectiveCraftTickSeconds());
            _tickTimer += Time.deltaTime;
            TickProgress01 = Mathf.Clamp01(_tickTimer / craftTick);

            if (_tickTimer >= craftTick)
            {
                float remainder = _tickTimer - craftTick;

                // Atomic commit: deduct ore + add crate together
                if (gm.Inventory.TryConsumeAndCraft(_activeRecipe))
                {
                    _craftedCountThisVisit++;
                    SpawnCraftedCrateBubble(gm, _activeRecipe.resultItemIdx);
                }

                _activeRecipe = null;
                _activeInFlightOre = null;

                // Immediately chain next ore if still available on pad
                var nextRecipe = gm.Inventory.FindNextCraftableRecipe(gm.DataRepo.GetAllCraftRows());
                if (nextRecipe != null)
                {
                    _activeRecipe = nextRecipe;
                    _tickTimer = Mathf.Min(remainder, craftTick * 0.5f);
                    TickProgress01 = Mathf.Clamp01(_tickTimer / craftTick);
                    StartCraftTickVisual(gm, _activeRecipe.needItemIdx);
                }
                else
                {
                    if (_craftedCountThisVisit > 0)
                    {
                        _occupant.ReserveDepartureBoost(workPad);
                        _craftedCountThisVisit = 0;
                    }
                    _tickTimer = 0f;
                    TickProgress01 = 0f;
                    IsCrafting = false;
                    _occupant.SetWorkState(WorkAnimState.Idle);
                }
            }
        }

        private void StartCraftTickVisual(GameManager gm, int oreItemIdx)
        {
            if (_occupant == null) return;

            float craftTick = Mathf.Max(0.05f, gm.GetEffectiveCraftTickSeconds());
            float flightDuration = Mathf.Clamp(craftTick * 0.55f, 0.08f, 0.22f);
            float arcHeight = gm.Config != null ? gm.Config.oreArcHeight : 2.0f;

            Vector3 startPos = _occupant.OreSpawnPoint.position;
            Vector3 endPos = furnaceMouthPoint != null
                ? furnaceMouthPoint.position
                : transform.position + Vector3.up * 1.1f;

            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(oreItemIdx) : null;
            if (prefab == null)
                prefab = ironOrePrefab;

            GameObject oreGo;
            if (prefab != null)
            {
                oreGo = Instantiate(prefab, startPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                oreGo.name = $"Ore_{oreItemIdx}_ToForgeArc";
            }
            else
            {
                oreGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                oreGo.name = "OreToForgeArc_Fallback";
                var col = oreGo.GetComponent<Collider>();
                if (col != null) Destroy(col);
                oreGo.transform.localScale = Vector3.one * 0.35f;
                var renderer = oreGo.GetComponent<MeshRenderer>();
                if (renderer != null && oreChunkMaterial != null)
                    renderer.sharedMaterial = oreChunkMaterial;
            }

            var proj = oreGo.AddComponent<ParabolicProjectile>();
            proj.Launch(startPos, endPos, arcHeight, flightDuration, dynamicEndTarget: null, endScaleFactor: 0.58f);
            _activeInFlightOre = oreGo;
        }

        private void SpawnCraftedCrateBubble(GameManager gm, int crateItemIdx)
        {
            Vector3 startPos = crateSpawnOrigin != null
                ? crateSpawnOrigin.position
                : transform.position + new Vector3(0.4f, 1.3f, 0f);

            // Fly crafted crate from forge directly onto the top of the cart (or legacy carried stack)
            Transform targetParent = null;
            if (_occupant != null)
            {
                if (_occupant.IsHandCartModeActive && _occupant.ActiveCart != null && _occupant.ActiveCart.CrateZoneTransform != null)
                    targetParent = _occupant.ActiveCart.CrateZoneTransform;
                else if (_occupant.CarryCrateSocket != null)
                    targetParent = _occupant.CarryCrateSocket;
                else
                    targetParent = _occupant.transform;
            }

            Vector3 targetPos = _occupant != null
                ? _occupant.GetTopCarriedCrateWorldPos()
                : startPos + Vector3.up;

            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(crateItemIdx) : null;
            if (prefab == null)
                prefab = ironCratePrefab;

            GameObject crate = prefab != null
                ? Instantiate(prefab, startPos, Quaternion.identity)
                : CreatePlaceholderCrate();
            crate.name = $"CraftedCrate_{crateItemIdx}_ToStack";

            float crateScale = gm.Config != null ? Mathf.Max(0.1f, gm.Config.carriedCrateScale) : 0.68f;
            crate.transform.localScale = Vector3.one * crateScale;

            float popDuration = gm.Config != null ? Mathf.Clamp(gm.Config.cratePopDuration, 0.12f, 0.28f) : 0.22f;
            var proj = crate.AddComponent<ParabolicProjectile>();
            proj.Launch(startPos, targetPos, 1.15f, popDuration, dynamicEndTarget: targetParent, endScaleFactor: 0.9f);
        }

        private GameObject CreatePlaceholderCrate()
        {
            var root = new GameObject("CraftedIronCrate");

            // Wooden crate base
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "WoodBody";
            box.transform.SetParent(root.transform, false);
            box.transform.localScale = new Vector3(0.62f, 0.46f, 0.62f);
            Destroy(box.GetComponent<Collider>());
            if (crateWoodMaterial != null)
                box.GetComponent<MeshRenderer>().sharedMaterial = crateWoodMaterial;

            // Iron helmet/armor silhouette peeking out of the crate
            var helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            helmet.name = "IronHelmet";
            helmet.transform.SetParent(root.transform, false);
            helmet.transform.localPosition = new Vector3(-0.11f, 0.25f, 0.04f);
            helmet.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
            Destroy(helmet.GetComponent<Collider>());
            if (crateIronMaterial != null)
                helmet.GetComponent<MeshRenderer>().sharedMaterial = crateIronMaterial;

            var breastplate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            breastplate.name = "IronArmor";
            breastplate.transform.SetParent(root.transform, false);
            breastplate.transform.localPosition = new Vector3(0.13f, 0.24f, -0.04f);
            breastplate.transform.localRotation = Quaternion.Euler(0f, 18f, -10f);
            breastplate.transform.localScale = new Vector3(0.26f, 0.26f, 0.18f);
            Destroy(breastplate.GetComponent<Collider>());
            if (crateIronMaterial != null)
                breastplate.GetComponent<MeshRenderer>().sharedMaterial = crateIronMaterial;

            return root;
        }

        private void SyncVisualStackWithInventory(int ownedCrates)
        {
            int targetVisualCount = Mathf.Min(ownedCrates, maxVisibleStackedCrates);
            while (_visualCrates.Count > targetVisualCount)
            {
                int last = _visualCrates.Count - 1;
                if (_visualCrates[last] != null)
                    Destroy(_visualCrates[last]);
                _visualCrates.RemoveAt(last);
            }
        }

        public void ClearVisualCrates()
        {
            for (int i = 0; i < _visualCrates.Count; i++)
            {
                if (_visualCrates[i] != null)
                    Destroy(_visualCrates[i]);
            }
            _visualCrates.Clear();
        }
    }
}

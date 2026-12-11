using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Player;
using UnityEngine;

namespace BlacksmithDream.World
{
    public class MineStation : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorkPad workPad;
        [SerializeField] private Transform oreOriginPoint;
        [SerializeField] private Material oreChunkMaterial;

        public bool IsMining { get; private set; }
        public float TickProgress01 { get; private set; }
        public bool IsBagFullBlocked { get; private set; }

        private float _tickTimer;
        private BlacksmithController _occupant;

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
            if (GameManager.Instance != null && GameManager.Instance.Config.resetTickOnPadExit)
                _tickTimer = 0f;
        }

        private void HandlePadExited(BlacksmithController player)
        {
            if (_occupant != null)
                _occupant.SetWorkState(WorkAnimState.Idle);

            _occupant = null;
            IsMining = false;
            IsBagFullBlocked = false;
            TickProgress01 = 0f;

            if (GameManager.Instance != null && GameManager.Instance.Config.resetTickOnPadExit)
                _tickTimer = 0f;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || _occupant == null || workPad == null || !workPad.IsOccupied)
            {
                IsMining = false;
                IsBagFullBlocked = false;
                TickProgress01 = 0f;
                return;
            }

            if (gm.Inventory.IsOreBagFull)
            {
                IsMining = false;
                IsBagFullBlocked = true;
                TickProgress01 = 0f;
                _tickTimer = 0f;
                _occupant.SetWorkState(WorkAnimState.Idle);
                return;
            }

            IsBagFullBlocked = false;
            IsMining = true;
            _occupant.SetWorkState(WorkAnimState.Mining);

            float tickDuration = Mathf.Max(0.05f, gm.GetEffectiveMiningTickSeconds());
            _tickTimer += Time.deltaTime;
            TickProgress01 = Mathf.Clamp01(_tickTimer / tickDuration);

            // Process completed ticks cleanly (carry small frame remainder only while still having bag room)
            while (_tickTimer >= tickDuration)
            {
                if (gm.Inventory.IsOreBagFull)
                {
                    _tickTimer = 0f;
                    TickProgress01 = 0f;
                    IsMining = false;
                    IsBagFullBlocked = true;
                    _occupant.SetWorkState(WorkAnimState.Idle);
                    break;
                }

                _tickTimer -= tickDuration;

                MiningRow drop = gm.DataRepo.RollMiningDrop(gm.MineLevel);
                if (drop != null && gm.Inventory.TryAddOre(drop.itemIdx, drop.cnt))
                {
                    gm.Progression.AddActionExp("Mining");
                    SpawnMinedOreVisual(_occupant.OreSpawnPoint.position);
                }

                if (gm.Inventory.IsOreBagFull)
                {
                    _tickTimer = 0f;
                    TickProgress01 = 0f;
                    IsMining = false;
                    IsBagFullBlocked = true;
                    _occupant.SetWorkState(WorkAnimState.Idle);
                    break;
                }
            }
        }

        private void SpawnMinedOreVisual(Vector3 targetPos)
        {
            Vector3 startPos = oreOriginPoint != null ? oreOriginPoint.position : transform.position + Vector3.up * 0.8f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "MinedOreFly";
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            go.transform.localScale = Vector3.one * 0.24f;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && oreChunkMaterial != null)
                renderer.sharedMaterial = oreChunkMaterial;

            var proj = go.AddComponent<ParabolicProjectile>();
            proj.Launch(startPos, targetPos, 1.1f, 0.2f);
        }
    }
}

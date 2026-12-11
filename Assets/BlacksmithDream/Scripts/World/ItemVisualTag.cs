using UnityEngine;

namespace BlacksmithDream.World
{
    /// <summary>
    /// Identifies which ItemTable ItemIdx a 3D item visual prefab represents.
    /// </summary>
    public class ItemVisualTag : MonoBehaviour
    {
        [SerializeField] private int itemIdx;

        public int ItemIdx => itemIdx;

        public void SetItemIdx(int id)
        {
            itemIdx = id;
        }
    }
}

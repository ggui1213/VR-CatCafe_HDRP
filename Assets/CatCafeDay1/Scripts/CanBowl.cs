using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>Put a can in the bowl to feed the cat. Uses one can from stock.</summary>
    public class CanBowl : MonoBehaviour
    {
        public DayManager day;
        public Transform catSpot;
        public GameObject food;
        public float radius = 0.17f;

        static readonly Collider[] hits = new Collider[24];

        public void Empty() => food.SetActive(false);

        void Update()
        {
            if (day.Phase != DayPhase.Shift) return;
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, hits);
            for (int i = 0; i < count; i++)
            {
                var item = hits[i].GetComponentInParent<CafeItem>();
                if (item == null || item.type != ItemType.Can || !day.UseStock(ItemType.Can)) continue;
                food.SetActive(true);
                day.cat.FeedCan();
                item.enabled = false; // leaves CafeItem.All now, so the dispenser count is right this frame
                Destroy(item.gameObject);
                return;
            }
        }
    }
}

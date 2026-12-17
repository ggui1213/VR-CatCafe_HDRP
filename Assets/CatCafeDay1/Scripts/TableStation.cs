using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>A table: let go of a plate on top of it to serve the waiting guest.</summary>
    public class TableStation : MonoBehaviour
    {
        public DayManager day;
        [Tooltip("客人坐的位置 / 进来绕过椅子的点 / 离开绕过椅子的点 / 猫陪客人的点 / 猫躲起来的点 / 盘子的点")] public Transform seat, wayIn, wayOut, catSpot, underSpot, plateSpot;
        public Vector3 serveZone = new Vector3(0.9f, 0.4f, 0.9f);

        static readonly Collider[] hits = new Collider[32];
        CafeItem servedPlate;

        void Update()
        {
            var guest = day.Guest;
            if (guest == null || guest.Table != this || guest.State != GuestState.WaitingForFood) return;

            int count = Physics.OverlapBoxNonAlloc(plateSpot.position + Vector3.up * (serveZone.y * 0.5f - 0.05f), serveZone * 0.5f, hits, transform.rotation);
            for (int i = 0; i < count; i++)
            {
                var item = hits[i].GetComponentInParent<CafeItem>();
                if (item == null || item.type != ItemType.Plate || item.IsHeld) continue;
                if (!guest.Serve()) return;
                servedPlate = item;
                item.LockAt(plateSpot);
                return;
            }
        }

        public void ClearPlate()
        {
            if (servedPlate != null) Destroy(servedPlate.gameObject);
            servedPlate = null;
        }
    }
}

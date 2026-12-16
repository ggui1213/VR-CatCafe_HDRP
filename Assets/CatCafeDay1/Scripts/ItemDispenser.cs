using TMPro;
using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>Keeps one item ready to grab. Cans and treats are limited by stock; stock is only used up when the cat eats.</summary>
    public class ItemDispenser : MonoBehaviour
    {
        public DayManager day;
        public CafeItem prefab;
        public Transform slot;
        public TMP_Text label;
        public string labelName;

        public CafeItem Current { get; private set; }
        float refill;

        void Update()
        {
            if (Current != null && (Current.IsHeld || Vector3.Distance(Current.transform.position, slot.position) > 0.2f))
            {
                Current.InSlot = false;
                Current = null;
                refill = 0.6f;
            }

            refill -= Time.deltaTime;
            if (Current == null && refill <= 0f && day.Stock(prefab.type) > Outstanding())
            {
                Current = Instantiate(prefab, slot.position, slot.rotation);
                Current.Init(day.config);
                Current.InSlot = true;
            }

            if (label != null)
                label.text = prefab.type == ItemType.Plate ? labelName : $"{labelName} ×{day.Stock(prefab.type)}";
        }

        int Outstanding()
        {
            int n = 0;
            foreach (var item in CafeItem.All) if (item.type == prefab.type) n++;
            return n;
        }
    }
}

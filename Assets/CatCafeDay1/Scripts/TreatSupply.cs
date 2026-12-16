using TMPro;
using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>Offers the existing squeeze treat on the counter while there is stock. One treat is used once the cat is satisfied.</summary>
    public class TreatSupply : MonoBehaviour
    {
        public DayManager day;
        public CatTreatTube tube;
        public CatTreatFeeding cat;
        public TMP_Text label;
        bool wasContent;

        void Update()
        {
            int stock = day.Stock(ItemType.Treat);
            label.text = $"零食 ×{stock}";
            bool usable = day.Phase == DayPhase.Shift && stock > 0;
            if (usable && !tube.IsOffered && !tube.IsHeld) tube.Offer();
            else if (!usable && tube.IsOffered && !tube.IsHeld) tube.PutAway();

            bool content = cat.IsContent;
            if (content && !wasContent && day.UseStock(ItemType.Treat)) day.cat.AddCare(day.config.treatMood, day.config.treatFullness);
            else if (!content && wasContent) tube.remaining = 0f; // this tube is finished; letting go brings the next one
            wasContent = content;
        }
    }
}

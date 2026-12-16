using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>Shows the shelf on the counter once it has been bought.</summary>
    public class ShowWhenCakeShelf : MonoBehaviour
    {
        public DayManager day;
        public GameObject shelf;

        void Update()
        {
            if (shelf.activeSelf != day.HasCakeShelf) shelf.SetActive(day.HasCakeShelf);
        }
    }
}

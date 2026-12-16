using TMPro;
using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>Small "+40" that pops, rises and fades.</summary>
    public class FloatingText : MonoBehaviour
    {
        public TMP_Text text;
        public float life = 1.6f;

        Transform head;
        float age;

        public void Show(string value, Transform viewer)
        {
            text.text = value;
            head = viewer;
            transform.localScale = Vector3.zero;
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            transform.position += Vector3.up * (0.25f * Time.deltaTime);
            float pop = Mathf.Min(1f, t * 6f);
            transform.localScale = Vector3.one * (pop + Mathf.Sin(pop * Mathf.PI) * 0.35f);
            text.alpha = 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
            if (head != null) transform.rotation = Quaternion.LookRotation(transform.position - head.position);
        }
    }
}

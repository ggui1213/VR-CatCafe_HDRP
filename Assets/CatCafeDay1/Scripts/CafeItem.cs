using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace CatCafe.Day1
{
    /// <summary>A plate, can or treat the player can carry. Items left lying around return to stock.</summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class CafeItem : MonoBehaviour
    {
        public static readonly List<CafeItem> All = new List<CafeItem>();

        public ItemType type;
        public bool IsHeld => grab != null && grab.isSelected;
        /// <summary>Set by the dispenser while the item waits in its slot.</summary>
        public bool InSlot { get; set; }

        XRGrabInteractable grab;
        EconomyConfig config;
        bool locked;
        float looseTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void Awake() => grab = GetComponent<XRGrabInteractable>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(EconomyConfig economy) => config = economy;

        public void LockAt(Transform spot)
        {
            locked = true;
            grab.enabled = false;
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            transform.SetPositionAndRotation(spot.position, spot.rotation);
        }

        void Update()
        {
            if (locked) return;
            looseTime = IsHeld || InSlot ? 0f : looseTime + Time.deltaTime;
            if (transform.position.y < -1f || (config != null && looseTime > config.looseItemSeconds)) Destroy(gameObject);
        }
    }
}

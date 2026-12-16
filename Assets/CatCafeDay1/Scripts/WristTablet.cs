using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace CatCafe.Day1
{
    /// <summary>Visible while the left palm is raised and turned towards the face, the same gesture as WristTreatMenu.</summary>
    public class WristTablet : MonoBehaviour
    {
        public DayManager day;
        public Transform head, wrist;
        public HapticImpulsePlayer haptics;
        public GameObject panel;

        [Header("翻腕显示 Wrist check")]
        [Range(0f, 1f)] public float showDot = 0.45f;
        [Tooltip("放下手后再显示多久（秒）")] public float linger = 0.7f;
        [Tooltip("平板离手柄多高（米）")] public float lift = 0.22f;

        [Header("营业中 Shift")]
        public GameObject shiftPage;
        public TMP_Text dayText, timeText, coinsText, catNameText, guestText, reviewText;
        public Image fullnessFill;

        [Header("打烊后 Shop")]
        public GameObject shopPage;
        public TMP_Text shopCoinsText, shopSummaryText, cansText, treatsText, cakeText, nextDayText;
        public Button buyCans, buyTreats, buyCake, nextDay;

        public bool Visible => panel.activeSelf;
        bool pinned;
        float visibleUntil;

        void Awake()
        {
            buyCans.onClick.AddListener(day.BuyCans);
            buyTreats.onClick.AddListener(day.BuyTreats);
            buyCake.onClick.AddListener(day.BuyCakeShelf);
            nextDay.onClick.AddListener(day.StartNextDay);
            panel.SetActive(false);
        }

        void OnEnable() => day.PhaseChanged += OnPhaseChanged;
        void OnDisable() => day.PhaseChanged -= OnPhaseChanged;

        void OnPhaseChanged()
        {
            if (haptics != null) haptics.SendHapticImpulse(0.7f, 0.3f); // "look at your wrist"
        }

        void LateUpdate()
        {
#if UNITY_EDITOR
            // Editor only: F1 pins the tablet in front of the camera, because turning the wrist with a mouse is fiddly.
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                pinned = !pinned;
                if (pinned)
                {
                    Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                    panel.transform.position = head.position + flat * 0.6f + Vector3.up * 0.12f;
                    panel.transform.rotation = Quaternion.LookRotation(flat);
                    pinnedPose = new Pose(panel.transform.position, panel.transform.rotation);
                }
            }
#endif
            bool show = pinned || WristFacesHead();
            if (panel.activeSelf != show) panel.SetActive(show);
            if (!show) return;

            if (pinned) panel.transform.SetPositionAndRotation(pinnedPose.position, pinnedPose.rotation);
            else
            {
                Vector3 p = wrist.position + Vector3.up * lift;
                panel.transform.SetPositionAndRotation(p, Quaternion.LookRotation(p - head.position, Vector3.up));
            }
            Refresh();
        }

        Pose pinnedPose;

        bool WristFacesHead()
        {
            Vector3 toHead = head.position - wrist.position;
            bool raised = toHead.magnitude > 0.18f && toHead.magnitude < 0.85f && wrist.position.y > head.position.y - 0.55f;
            if (raised && Vector3.Dot(-wrist.up, toHead.normalized) > showDot) visibleUntil = Time.time + linger;
            return Time.time < visibleUntil;
        }

        void Refresh()
        {
            bool shop = day.Phase == DayPhase.Shop;
            shiftPage.SetActive(!shop);
            shopPage.SetActive(shop);
            var c = day.config;

            if (!shop)
            {
                int t = Mathf.CeilToInt(day.TimeLeft);
                dayText.text = $"第 {day.Day} 天";
                timeText.text = day.Phase == DayPhase.Ready ? "未开店" : t > 0 ? $"{t / 60}:{t % 60:00}" : "打烊中";
                coinsText.text = $"金币 {day.Coins}";
                catNameText.text = day.cat.displayName;
                fullnessFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(day.cat.Fullness / 100f), 1f);
                guestText.text = day.Guest != null ? $"客人 {day.Guest.Number} · {day.Guest.Status}" : "暂时没有客人";
                reviewText.text = day.Reviews.Count == 0 ? "还没有评价" : string.Join("\n", day.Reviews.GetRange(0, Mathf.Min(2, day.Reviews.Count)));
                return;
            }

            shopCoinsText.text = $"金币 {day.Coins}";
            shopSummaryText.text = $"第 {day.Day} 天打烊 · {day.GuestsServed} 位客人 · 赚了 {day.CoinsEarnedToday}";
            cansText.text = $"罐头 ×{c.canPackCount}　{c.canPackPrice} 金币（现有 {day.Cans}）";
            treatsText.text = $"零食 ×{c.treatPackCount}　{c.treatPackPrice} 金币（现有 {day.Treats}）";
            cakeText.text = day.HasCakeShelf ? "蛋糕架　已购买" : $"蛋糕架　{c.cakeShelfPrice} 金币（解锁蛋糕）";
            nextDayText.text = $"开始第 {day.Day + 1} 天";
            buyCans.interactable = day.Coins >= c.canPackPrice;
            buyTreats.interactable = day.Coins >= c.treatPackPrice;
            buyCake.interactable = !day.HasCakeShelf && day.Coins >= c.cakeShelfPrice;
        }
    }
}

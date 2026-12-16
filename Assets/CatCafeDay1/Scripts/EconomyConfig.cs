using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>Every tunable number of the game lives here. Edit Assets/CatCafeDay1/EconomyConfig.asset in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Cat Cafe/Economy Config", fileName = "EconomyConfig")]
    public class EconomyConfig : ScriptableObject
    {
        [Header("一天 Day")]
        [Tooltip("营业时长（秒）")] public float daySeconds = 180f;
        [Tooltip("上一位客人离开后，隔多久来下一位（秒）")] public float nextGuestDelay = 6f;
        [Tooltip("开门后第一位客人多久到（秒）")] public float firstGuestDelay = 2f;

        [Header("初始库存 Start")]
        public int startCoins = 0;
        public int startCans = 5;
        public int startTreats = 0;

        [Header("客人 Guest")]
        [Tooltip("陪猫时长（秒）")] public float visitSeconds = 12f;
        [Tooltip("面包价格：猫状态好时付全款")] public int breadPrice = 40;
        [Tooltip("猫状态差时付的比例")] [Range(0f, 1f)] public float badPayRatio = 0.5f;
        [Tooltip("走路速度（米/秒）")] public float guestWalkSpeed = 1.4f;
        [Tooltip("付钱后停留多久再走（秒）")] public float payPauseSeconds = 1.5f;

        [Header("猫 Cat")]
        [Range(0, 100)] public float startMood = 100f;
        [Range(0, 100)] public float startFullness = 100f;
        [Tooltip("陪一位客人（整段）掉多少心情")] public float moodLossPerVisit = 65f;
        [Tooltip("心情为 0 时，陪一位客人（整段）掉多少饱腹")] public float fullnessLossPerVisit = 65f;
        [Tooltip("高于这个值 = 开心")] public float happyAbove = 60f;
        [Tooltip("低于这个值 = 烦躁；结账时心情或饱腹低于它，只付一半")] public float annoyedBelow = 20f;
        [Tooltip("去找客人、躲桌底、去吃饭时，走得比平时快几倍")] [Range(1f, 3f)] public float catHurry = 2f;
        [Tooltip("疲惫时动作放慢到几倍")] [Range(0.3f, 1f)] public float tiredSlowdown = 0.65f;
        [Tooltip("吃罐头的时间（秒）")] public float eatSeconds = 4f;
        [Tooltip("每天开始时把猫恢复到初始状态")] public bool resetCatEachDay = true;

        [Header("照顾 Care")]
        [Tooltip("抚摸：每秒加多少心情（5 = 每 2 秒 +10）")] public float petMoodPerSecond = 5f;
        [Tooltip("逗猫棒：每秒加多少心情")] public float wandMoodPerSecond = 5f;
        [Tooltip("逗猫棒头离猫多近算在玩（米）")] public float wandDistance = 0.9f;
        public float canMood = 60f;
        public float canFullness = 40f;
        public float treatMood = 90f;
        public float treatFullness = 20f;

        [Header("商店 Shop")]
        public int canPackCount = 3;
        public int canPackPrice = 30;
        public int treatPackCount = 3;
        public int treatPackPrice = 60;
        [Tooltip("蛋糕架：一次性购买")] public int cakeShelfPrice = 10;
        [Tooltip("蛋糕售价（以后的关卡用，第 1 天不卖）")] public int cakePrice = 80;

        [Header("道具 Items")]
        [Tooltip("掉在外面的道具多久后自动收回（秒）")] public float looseItemSeconds = 8f;

        public int BadPay(int price) => Mathf.RoundToInt(price * badPayRatio);
    }
}

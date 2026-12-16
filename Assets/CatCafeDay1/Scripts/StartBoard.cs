using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.Day1
{
    public class StartBoard : MonoBehaviour
    {
        public DayManager day;
        public Button startButton;
        public TMP_Text title, hint;

        void Awake() => startButton.onClick.AddListener(day.StartShift);

        void Update()
        {
            startButton.gameObject.SetActive(day.Phase == DayPhase.Ready);
            title.text = day.Phase == DayPhase.Shop ? "已打烊" : $"第 {day.Day} 天";
            hint.text = day.Phase == DayPhase.Ready ? "准备好就开门"
                : day.Phase == DayPhase.Shift ? "把面包放到客人桌上\n猫累了就摸摸它、喂罐头"
                : "抬起左手，手心朝自己\n看今天的收入和商店";
        }
    }
}

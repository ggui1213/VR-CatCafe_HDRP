using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCafe.Day1
{
    public enum DayPhase { Ready, Shift, Shop }
    public enum ItemType { Plate, Can, Treat }

    /// <summary>Owns the day clock, coins, stock, reviews and guest spawning.</summary>
    public class DayManager : MonoBehaviour
    {
        public EconomyConfig config;
        public CatShift cat;
        public GuestController guestPrefab;
        public FloatingText floatingTextPrefab;
        public TableStation[] tables;
        public Transform door;
        public Transform head;

        public DayPhase Phase { get; private set; } = DayPhase.Ready;
        public int Day { get; private set; } = 1;
        public float TimeLeft { get; private set; }
        public int Coins { get; private set; }
        public int Cans { get; private set; }
        public int Treats { get; private set; }
        public bool HasCakeShelf { get; private set; }
        public int CoinsEarnedToday { get; private set; }
        public int GuestsServed { get; private set; }
        public GuestController Guest { get; private set; }
        /// <summary>Newest first.</summary>
        public readonly List<string> Reviews = new List<string>();

        public event Action PhaseChanged;

        float nextGuestIn;
        int guestNumber;
        int lastTable = -1;

        void Awake()
        {
            Coins = config.startCoins;
            Cans = config.startCans;
            Treats = config.startTreats;
            TimeLeft = config.daySeconds;
        }

        public void StartShift()
        {
            if (Phase != DayPhase.Ready) return;
            TimeLeft = config.daySeconds;
            CoinsEarnedToday = 0;
            GuestsServed = 0;
            guestNumber = 0;
            nextGuestIn = config.firstGuestDelay;
            SetPhase(DayPhase.Shift);
        }

        /// <summary>The shop's "start day" button: carries coins and stock over and opens at once.</summary>
        public void StartNextDay()
        {
            if (Phase != DayPhase.Shop) return;
            Day++;
            Reviews.Clear();
            if (config.resetCatEachDay) cat.ResetStats();
            Phase = DayPhase.Ready;
            StartShift();
        }

        void SetPhase(DayPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke();
        }

        void Update()
        {
            if (Phase != DayPhase.Shift) return;

            TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);

            if (TimeLeft <= 0f)
            {
                // Closing: a guest who is already with the cat finishes and pays, anyone else goes home.
                if (Guest != null) Guest.CloseUp();
                else SetPhase(DayPhase.Shop);
                return;
            }

            if (Guest == null)
            {
                nextGuestIn -= Time.deltaTime;
                if (nextGuestIn <= 0f) SpawnGuest();
            }
        }

        void SpawnGuest()
        {
            guestNumber++;
            lastTable = (lastTable + 1) % tables.Length;
            Guest = Instantiate(guestPrefab, door.position, door.rotation);
            Guest.Begin(this, tables[lastTable], guestNumber);
        }

        public void GuestLeft(GuestController guest)
        {
            if (Guest != guest) return;
            Guest = null;
            nextGuestIn = config.nextGuestDelay;
        }

        /// <summary>Guest pays for its order. Returns the amount paid.</summary>
        public int Pay(int price, Vector3 at)
        {
            bool unhappy = cat.Mood < config.annoyedBelow || cat.Fullness < config.annoyedBelow;
            int paid = unhappy ? config.BadPay(price) : price;
            Coins += paid;
            CoinsEarnedToday += paid;
            GuestsServed++;
            Reviews.Insert(0, unhappy ? $"★★ 猫一直躲着我 · 只付 {paid}" : $"★★★★★ 猫好黏人 · 付 {paid}");
            Popup($"+{paid}", at);
            return paid;
        }

        public void Popup(string text, Vector3 at)
        {
            if (floatingTextPrefab != null) Instantiate(floatingTextPrefab, at, Quaternion.identity).Show(text, head);
        }

        public int Stock(ItemType type) => type == ItemType.Can ? Cans : type == ItemType.Treat ? Treats : int.MaxValue;

        public bool UseStock(ItemType type)
        {
            if (Stock(type) <= 0) return false;
            if (type == ItemType.Can) Cans--;
            else if (type == ItemType.Treat) Treats--;
            return true;
        }

        bool Spend(int price)
        {
            if (Phase != DayPhase.Shop || Coins < price) return false;
            Coins -= price;
            return true;
        }

        public void BuyCans() { if (Spend(config.canPackPrice)) Cans += config.canPackCount; }
        public void BuyTreats() { if (Spend(config.treatPackPrice)) Treats += config.treatPackCount; }
        public void BuyCakeShelf() { if (!HasCakeShelf && Spend(config.cakeShelfPrice)) HasCakeShelf = true; }
    }
}

using TMPro;
using UnityEngine;

namespace CatCafe.Day1
{
    public enum GuestState { Entering, WaitingForFood, WithCat, Paying, Leaving }

    public class GuestController : MonoBehaviour
    {
        public Transform model;
        public GameObject sign;
        public TMP_Text signText;
        public Transform popupPoint;
        public float seatDrop = 0.3f;
        public Renderer body;
        public Color[] outfits;

        public GuestState State { get; private set; }
        public TableStation Table { get; private set; }
        public int Number { get; private set; }

        DayManager day;
        float timer;
        Vector3 doorPosition;
        bool passedAisle;

        public bool IsSeated => State == GuestState.WaitingForFood || State == GuestState.WithCat || State == GuestState.Paying;

        public void Begin(DayManager owner, TableStation table, int number)
        {
            day = owner;
            Table = table;
            Number = number;
            doorPosition = transform.position;
            sign.SetActive(false);
            State = GuestState.Entering;
            if (outfits.Length > 0)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", outfits[(number - 1) % outfits.Length]);
                body.SetPropertyBlock(block);
            }
        }

        public string Status => State switch
        {
            GuestState.Entering => "进店中",
            GuestState.WaitingForFood => "等面包",
            GuestState.WithCat => $"陪猫中 {Mathf.CeilToInt(timer)} 秒",
            GuestState.Paying => "结账",
            _ => "离开"
        };

        public bool Serve()
        {
            if (State != GuestState.WaitingForFood) return false;
            State = GuestState.WithCat;
            timer = day.config.visitSeconds;
            sign.SetActive(false);
            day.cat.BeginVisit();
            return true;
        }

        /// <summary>The cafe closed. Guests who have not been served go home without paying.</summary>
        public void CloseUp()
        {
            if (State == GuestState.Entering || State == GuestState.WaitingForFood) Leave();
        }

        void Leave()
        {
            sign.SetActive(false);
            Table.ClearPlate();
            State = GuestState.Leaving;
        }

        void Update()
        {
            float sit = 0f;
            switch (State)
            {
                case GuestState.Entering:
                    if (!passedAisle) passedAisle = Walk(Table.aisle.position);
                    else if (Walk(Table.seat.position))
                    {
                        State = GuestState.WaitingForFood;
                        signText.text = "面包";
                        sign.SetActive(true);
                    }
                    break;
                case GuestState.WaitingForFood:
                    sit = seatDrop;
                    break;
                case GuestState.WithCat:
                    sit = seatDrop;
                    timer -= Time.deltaTime;
                    if (timer <= 0f)
                    {
                        // Judge the cat before the visit ends, at the moment the guest pays.
                        day.Pay(day.config.breadPrice, popupPoint.position);
                        day.cat.EndVisit();
                        State = GuestState.Paying;
                        timer = day.config.payPauseSeconds;
                    }
                    break;
                case GuestState.Paying:
                    sit = seatDrop;
                    timer -= Time.deltaTime;
                    if (timer <= 0f) Leave();
                    break;
                case GuestState.Leaving:
                    if (passedAisle) passedAisle = !Walk(Table.aisle.position);
                    else if (Walk(doorPosition))
                    {
                        day.GuestLeft(this);
                        Destroy(gameObject);
                    }
                    break;
            }

            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            bool walking = State == GuestState.Entering || State == GuestState.Leaving;
            float y = walking ? Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.04f : -sit;
            model.localPosition = Vector3.Lerp(model.localPosition, new Vector3(0f, y, 0f), k);
            if (!walking)
                transform.rotation = Quaternion.Slerp(transform.rotation, Table.seat.rotation, k);
        }

        bool Walk(Vector3 target)
        {
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.02f) return true;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta), 1f - Mathf.Exp(-8f * Time.deltaTime));
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(target.x, transform.position.y, target.z), day.config.guestWalkSpeed * Time.deltaTime);
            return false;
        }

        void OnDestroy()
        {
            if (Table != null) Table.ClearPlate();
        }
    }
}

using System.Collections;
using TMPro;
using UnityEngine;

namespace CatCafe.Day1
{
    public enum GuestState { Entering, WaitingForFood, WithCat, Paying, Leaving }

    /// <summary>One guest's visit: walk in, sit down, wait for food, spend time with the cat, pay, stand up and leave.</summary>
    public class GuestController : MonoBehaviour
    {
        public GameObject sign;
        public TMP_Text signText;
        public Transform popupPoint;
        [Tooltip("可能出现的客人，每次随机一位，不会连续两次是同一位")] public GuestBody[] people;

        public GuestState State { get; private set; }
        public TableStation Table { get; private set; }
        public int Number { get; private set; }
        public GuestBody Body { get; private set; }
        public bool IsSeated => State == GuestState.WaitingForFood || State == GuestState.WithCat || State == GuestState.Paying;

        static int lastPerson = -1;

        DayManager day;
        float timer;
        bool closing;

        public void Begin(DayManager owner, TableStation table, int number)
        {
            day = owner;
            Table = table;
            Number = number;
            sign.SetActive(false);

            int person = Random.Range(0, people.Length);
            if (person == lastPerson) person = (person + Random.Range(1, people.Length)) % people.Length;
            lastPerson = person;
            Body = Instantiate(people[person], transform);
            StartCoroutine(Visit());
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
            if (State == GuestState.Entering || State == GuestState.WaitingForFood) closing = true;
        }

        IEnumerator Visit()
        {
            Vector3 door = transform.position;
            Transform seat = Table.seat;
            State = GuestState.Entering;
            Body.SetWalkSpeed(day.config.guestWalkSpeed);
            Body.Play("Walk", 0f);

            yield return WalkTo(Table.wayIn.position, true);
            if (!closing) yield return WalkTo(seat.TransformPoint(Body.sitFrom), true);
            if (closing)
            {
                State = GuestState.Leaving;
                yield return WalkTo(Table.wayIn.position);
                yield return Exit(door);
                yield break;
            }

            // Turn beside the chair. The sitting animation then carries the body onto the seat, so the guest itself moves there.
            Body.Play("Idle");
            yield return TurnTo(seat.rotation * Quaternion.Euler(0f, -90f, 0f));
            transform.SetPositionAndRotation(seat.position, seat.rotation);
            Body.Play("SitDown", 0f);
            yield return null;
            while (Body.Progress("SitDown") < 0.8f) yield return null;

            if (!closing)
            {
                State = GuestState.WaitingForFood;
                signText.text = "面包";
                sign.SetActive(true);
            }
            while (Body.Progress("SitDown") < 0.94f) yield return null;
            Body.Play("SitLook");

            bool relaxed = false;
            while (State == GuestState.WaitingForFood && !closing)
            {
                if (!relaxed && Body.Progress("SitLook") >= 0.95f)
                {
                    relaxed = true;
                    Body.Play("SitWait", 0.5f);
                }
                yield return null;
            }

            if (State == GuestState.WithCat)
            {
                Body.Play("SitIdle", 0.5f);
                Body.LookTarget = day.cat.transform;
                while (timer > 0f)
                {
                    Body.Feeling = day.cat.Tier switch { CatTier.Happy => 1f, CatTier.Tired => 0.2f, _ => -1f };
                    timer -= Time.deltaTime;
                    yield return null;
                }
                // Judge the cat before the visit ends, at the moment the guest pays.
                day.Pay(day.config.breadPrice, popupPoint.position);
                day.cat.EndVisit();
                State = GuestState.Paying;
                Body.LookTarget = day.head;
                yield return new WaitForSeconds(day.config.payPauseSeconds);
            }

            sign.SetActive(false);
            Table.ClearPlate();
            State = GuestState.Leaving;
            Body.LookTarget = null;
            Body.Play("StandUp");
            yield return new WaitForSeconds(0.3f);
            while (Body.Progress("StandUp") < 0.97f) yield return null;
            transform.SetPositionAndRotation(seat.TransformPoint(Body.standTo), seat.rotation * Quaternion.Euler(0f, -90f, 0f));
            Body.Play("Idle", 0f);
            yield return null;
            Body.Play("Walk");
            yield return WalkTo(Table.wayOut.position);
            yield return Exit(door);
        }

        IEnumerator Exit(Vector3 door)
        {
            yield return WalkTo(door);
            day.GuestLeft(this);
            Destroy(gameObject);
        }

        IEnumerator WalkTo(Vector3 target, bool stopWhenClosing = false)
        {
            target.y = transform.position.y;
            while (!(stopWhenClosing && closing))
            {
                Vector3 delta = target - transform.position;
                if (delta.magnitude < 0.01f) yield break;
                var facing = Quaternion.LookRotation(delta);
                // Slow down while turning a corner, so the guest turns on the spot instead of sliding sideways.
                float ahead = Mathf.Clamp01(1.1f - Quaternion.Angle(transform.rotation, facing) / 90f);
                if (delta.magnitude > 0.1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 240f * Time.deltaTime);
                else ahead = 1f;
                transform.position = Vector3.MoveTowards(transform.position, target, day.config.guestWalkSpeed * ahead * Time.deltaTime);
                yield return null;
            }
        }

        IEnumerator TurnTo(Quaternion rotation)
        {
            float settle = 0.3f; // at least as long as the fade into Idle
            while (settle > 0f || Quaternion.Angle(transform.rotation, rotation) > 0.5f)
            {
                settle -= Time.deltaTime;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, 240f * Time.deltaTime);
                yield return null;
            }
        }

        void OnDestroy()
        {
            if (Table != null) Table.ClearPlate();
        }
    }
}

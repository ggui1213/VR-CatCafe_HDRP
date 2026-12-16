using UnityEngine;
using UnityEngine.AI;

namespace CatCafe.Day1
{
    public enum CatTier { Happy, Tired, Annoyed }

    /// <summary>
    /// The working cat: hidden mood, fullness, and what it does about them.
    /// Treats and the teaser wand (CatTreatFeeding, CatToyChaser) always win over this script; normal roaming comes last.
    /// </summary>
    [RequireComponent(typeof(CatIndoorRoaming), typeof(PettableCat), typeof(NavMeshAgent))]
    public class CatShift : MonoBehaviour, ICatMotionOverride
    {
        public DayManager day;
        public CatTeaserWand wand;
        public CanBowl bowl;
        public string displayName = "小灰";

        [Header("烦躁时毛色 Annoyed tint")]
        public Renderer[] fur;
        public Color annoyedTint = new Color(1f, 0.42f, 0.36f);

        public float Mood { get; private set; }
        public float Fullness { get; private set; }
        public CatTier Tier { get; private set; }
        public bool IsWithGuest { get; private set; }

        enum Goal { Free, Visit, Rest, Hide, Eat }
        enum Posture { Standing, Sitting, Lying }

        Goal goal;
        Posture posture;
        bool controlling, walking, turned, hasSpot, eating;
        float readyAt, nextGesture, gestureUntil, petHoldUntil, eatDeadline, eatUntil, turnDeadline, tint, purrDelay;
        TableStation hideTable;
        Vector3 spot;
        string playing;

        CatIndoorRoaming roaming;
        PettableCat cat;
        CatTreatFeeding feeding;
        CatToyChaser toy;
        CatPerching perching;
        NavMeshAgent agent;
        Animator animator;
        NavMeshPath path;
        MaterialPropertyBlock block;
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int TintB = Shader.PropertyToID("_Tint_B");

        EconomyConfig Config => day.config;
        public bool IsControlling => controlling;
        public bool IsResting => controlling && !walking && !eating && posture != Posture.Standing && Time.time >= readyAt;
        public string Activity => $"{goal} / {Tier} / {posture}{(walking ? " walking" : "")}";

        void Awake()
        {
            roaming = GetComponent<CatIndoorRoaming>();
            cat = GetComponent<PettableCat>();
            feeding = GetComponent<CatTreatFeeding>();
            toy = GetComponent<CatToyChaser>();
            perching = GetComponent<CatPerching>();
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            path = new NavMeshPath();
            block = new MaterialPropertyBlock();
            purrDelay = cat.pettingTimeBeforePurr;
            ResetStats();
        }

        // ---------- Mood and fullness ----------

        public void ResetStats()
        {
            Mood = Config.startMood;
            Fullness = Config.startFullness;
        }

        public void BeginVisit() => IsWithGuest = true;
        public void EndVisit() => IsWithGuest = false;

        public void AddCare(float mood, float fullness)
        {
            Mood = Mathf.Clamp(Mood + mood, 0f, 100f);
            Fullness = Mathf.Clamp(Fullness + fullness, 0f, 100f);
        }

        /// <summary>A can went into the bowl. The numbers apply at once; the cat then walks over and eats.</summary>
        public void FeedCan()
        {
            AddCare(Config.canMood, Config.canFullness);
            eatDeadline = Time.time + 15f;
            eatUntil = 0f;
            hasSpot = false;
        }

        void UpdateStats()
        {
            float dt = Time.deltaTime;
            if (IsWithGuest)
            {
                // Work wears out mood first. Only once mood is empty does it eat into fullness.
                float part = dt / Config.visitSeconds;
                float loss = Config.moodLossPerVisit * part;
                float fromMood = Mathf.Min(Mood, loss);
                Mood -= fromMood;
                if (loss > 0f) Fullness = Mathf.Max(0f, Fullness - Config.fullnessLossPerVisit * part * (1f - fromMood / loss));
            }

            if (cat.IsBeingPetted) AddCare(Config.petMoodPerSecond * dt, 0f);
            if (toy.IsPlaying && wand && Flat(wand.ToyAimPosition - transform.position).magnitude < Config.wandDistance)
                AddCare(Config.wandMoodPerSecond * dt, 0f);

            // A few points of slack so the cat does not flicker between two moods.
            const float slack = 3f;
            CatTier next = Mood < Config.annoyedBelow ? CatTier.Annoyed : Mood > Config.happyAbove ? CatTier.Happy : CatTier.Tired;
            bool improving = next < Tier;
            float edge = Tier == CatTier.Annoyed ? Config.annoyedBelow : Config.happyAbove;
            if (!improving || Mood > edge + slack || Mood >= 100f)
            {
                if (next != Tier) { hideTable = null; hasSpot = false; nextGesture = Time.time + 1f; }
                Tier = next;
            }
            cat.pettingTimeBeforePurr = Tier == CatTier.Happy ? purrDelay : Tier == CatTier.Tired ? purrDelay * 2f : 999f;
        }

        void UpdateTint()
        {
            float target = Tier == CatTier.Annoyed ? 1f : 0f;
            if (Mathf.Approximately(tint, target)) return;
            tint = Mathf.MoveTowards(tint, target, Time.deltaTime * 1.5f);
            foreach (var r in fur)
            {
                if (!r) continue;
                r.GetPropertyBlock(block);
                foreach (int id in new[] { Tint, TintB })
                    if (r.sharedMaterial.HasProperty(id))
                    {
                        Color original = r.sharedMaterial.GetColor(id);
                        block.SetColor(id, Color.Lerp(original, original * annoyedTint, tint));
                    }
                r.SetPropertyBlock(block);
            }
        }

        // ---------- What to do ----------

        void Update()
        {
            UpdateStats();
            UpdateTint();

            if (feeding.IsBusy || toy.IsPlaying || perching.IsBusy || !agent.enabled || !agent.isOnNavMesh)
            {
                // Someone else is moving the cat. They hand it back to roaming when done, and we can take it again.
                if (controlling) { controlling = false; animator.speed = 1f; StopEating(); }
                walking = false;
                return;
            }

            Goal next = ChooseGoal();
            if (next != goal)
            {
                if (goal == Goal.Eat) StopEating();
                goal = next;
                hasSpot = false;
                turned = false;
            }
            if (goal == Goal.Free) { Release(); return; }
            if (!controlling) TakeOver();
            animator.speed = walking ? Mathf.Lerp(1f, Config.catHurry, 0.85f) : Tier == CatTier.Tired && !eating ? Config.tiredSlowdown : 1f;
            Move();
        }

        Goal ChooseGoal()
        {
            if (Time.time < eatDeadline) return Goal.Eat;
            if (Tier == CatTier.Annoyed) return Goal.Hide;
            if (day.Guest != null && day.Guest.IsSeated) return Goal.Visit;
            return Tier == CatTier.Tired ? Goal.Rest : Goal.Free;
        }

        void TakeOver()
        {
            controlling = true;
            walking = turned = hasSpot = false;
            playing = null;
            perching.CancelPlan();
            agent.ResetPath();
            agent.isStopped = true;
            roaming.ResetTurnAnimation();
            var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            bool lying = state.IsName("Lie") || state.IsName("Sleep") || state.IsName("SitToLie") || state.IsName("MeowLie");
            bool upright = state.IsName("Walk") || state.IsName("Turn") || state.IsName("StandUp") || state.IsName("Yawn") || state.IsName("ToyWatch") || state.IsName("Land");
            posture = lying ? Posture.Lying : upright ? Posture.Standing : Posture.Sitting;
            readyAt = Time.time + (state.IsName("SitDown") || state.IsName("StandUp") || state.IsName("SitToLie") ? 1.1f : 0.1f);
        }

        void Release()
        {
            if (!controlling) return;
            if (Time.time < readyAt) return;
            if (posture == Posture.Lying) { Change("LieToSit", Posture.Sitting, 1.34f); return; }
            controlling = false;
            walking = false;
            animator.speed = 1f;
            roaming.ResetTurnAnimation();
            roaming.ResumeAfterFeeding(posture == Posture.Sitting);
        }

        // ---------- Moving and posing ----------

        void Move()
        {
            if (Time.time < readyAt) return;
            if (!hasSpot) PickSpot();

            bool petted = cat.IsBeingPetted || Time.time < petHoldUntil;
            float distance = Flat(spot - transform.position).magnitude;
            bool away = distance > (walking ? 0.12f : 0.4f);
            if (away && !petted)
            {
                turned = false;
                if (posture == Posture.Lying) { Change("LieToSit", Posture.Sitting, 1.34f); return; }
                if (posture == Posture.Sitting) { Change("StandUp", Posture.Standing, roaming.standUpDuration); return; }
                Walk();
                return;
            }

            if (walking)
            {
                walking = false;
                agent.ResetPath();
                agent.isStopped = true;
                turnDeadline = Time.time + 3f;
            }

            if (posture == Posture.Standing)
            {
                if (!turned && !petted && Time.time < turnDeadline)
                {
                    float error = Heading(FacePoint() - transform.position);
                    if (Mathf.Abs(error) > 10f)
                    {
                        roaming.UpdateTurnAnimation(error, roaming.stationaryTurnLimit);
                        Play("Turn", roaming.locomotionBlendTime);
                        return;
                    }
                }
                turned = true;
                roaming.ResetTurnAnimation();
                if (goal == Goal.Eat && !petted) { Eat(); return; }
                Change("SitDown", Posture.Sitting, roaming.sitDownDuration);
                return;
            }

            if (goal == Goal.Eat && !petted) { Change(posture == Posture.Lying ? "LieToSit" : "StandUp", posture == Posture.Lying ? Posture.Sitting : Posture.Standing, 1.2f); return; }

            bool wantLie = Tier == CatTier.Tired;
            if (wantLie && posture == Posture.Sitting) Change("SitToLie", Posture.Lying, 1.34f);
            else if (!wantLie && posture == Posture.Lying) Change("LieToSit", Posture.Sitting, 1.34f);
            else Gesture(petted);
        }

        /// <summary>Happy cats fuss and meow, tired ones barely move, annoyed ones sit with their back to you.</summary>
        void Gesture(bool petted)
        {
            string rest = posture != Posture.Lying ? "Sit" : petted || Tier != CatTier.Tired ? "Lie" : "Sleep"; // worn out: flat on the floor
            if (Time.time < gestureUntil && !petted) return;
            if (petted || Time.time < nextGesture || Tier != CatTier.Happy) { Play(rest, rest == "Sleep" ? 0.8f : 0.25f); return; }
            string[] options = { "Yes", "MeowSit", "Yes", "LickPaw" };
            string pick = options[Random.Range(0, options.Length)];
            float length = pick == "LickPaw" ? 4f : 1.6f;
            gestureUntil = Time.time + length;
            nextGesture = gestureUntil + Random.Range(1.5f, 4f);
            Play(pick, 0.2f);
            if (pick == "MeowSit" && cat.voiceSource && cat.gentleMeows != null && cat.gentleMeows.Length > 0)
                cat.voiceSource.PlayOneShot(cat.gentleMeows[Random.Range(0, cat.gentleMeows.Length)], 0.6f);
        }

        void Eat()
        {
            if (!eating)
            {
                eating = true;
                eatUntil = Time.time + Config.eatSeconds;
                eatDeadline = eatUntil + 0.5f;
                Play("Eat", 0.25f);
            }
            if (Time.time < eatUntil) return;
            eatDeadline = 0f;
            StopEating();
        }

        void StopEating()
        {
            eating = false;
            if (Time.time >= eatDeadline) bowl.Empty();
        }

        void PickSpot()
        {
            hasSpot = true;
            turnDeadline = Time.time + 12f;
            Vector3 wanted = transform.position;
            switch (goal)
            {
                case Goal.Visit: wanted = day.Guest.Table.catSpot.position; break;
                case Goal.Eat: wanted = bowl.catSpot.position; break;
                case Goal.Hide:
                    if (!hideTable) hideTable = NearestTable();
                    wanted = hideTable.underSpot.position;
                    break;
            }
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            spot = transform.position;
            if (goal == Goal.Rest) return;
            if (NavMesh.SamplePosition(wanted, out var hit, 0.5f, filter) && Mathf.Abs(hit.position.y - transform.position.y) < 0.2f &&
                agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete) spot = hit.position;
            else Debug.LogWarning($"[Day1] {name} cannot reach {goal} at {wanted}", this);
        }

        TableStation NearestTable()
        {
            TableStation best = null;
            foreach (var table in day.tables)
                if (!best || (table.transform.position - transform.position).sqrMagnitude < (best.transform.position - transform.position).sqrMagnitude) best = table;
            return best;
        }

        Vector3 FacePoint()
        {
            if (goal == Goal.Visit && day.Guest != null) return day.Guest.transform.position;
            if (goal == Goal.Eat) return bowl.transform.position;
            if (goal == Goal.Hide && day.head) return transform.position * 2f - day.head.position; // back to the player
            return transform.position + transform.forward;
        }

        void Walk()
        {
            if (!walking || !agent.hasPath)
            {
                if (agent.pathPending) return;
                if (!agent.SetDestination(spot)) { spot = transform.position; return; }
                walking = true;
                return;
            }
            if (agent.pathPending) return;
            float error = Heading(agent.steeringTarget - transform.position);
            bool forward = Mathf.Abs(error) < 70f;
            agent.isStopped = !forward;
            agent.speed = roaming.walkingSpeed * Config.catHurry * Mathf.Clamp(Mathf.Cos(error * Mathf.Deg2Rad), 0.25f, 1f);
            roaming.UpdateTurnAnimation(error, forward ? roaming.walkTurnLimit : roaming.stationaryTurnLimit);
            Play(forward ? "Walk" : "Turn", roaming.locomotionBlendTime);
        }

        public void ApplyRootTurn(Quaternion delta)
        {
            if (Time.time < readyAt || (playing != "Walk" && playing != "Turn")) return;
            Vector3 forward = Flat(transform.rotation * delta * Vector3.forward);
            if (forward.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(forward);
        }

        public void NotifyPettingContact() => petHoldUntil = Time.time + 1.5f;

        void Change(string state, Posture to, float seconds)
        {
            posture = to;
            readyAt = Time.time + seconds / Mathf.Max(0.3f, animator.speed);
            Play(state, 0.2f);
        }

        void Play(string state, float fade)
        {
            if (playing == state) return;
            playing = state;
            animator.CrossFadeInFixedTime(state, fade, 0);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        float Heading(Vector3 direction)
        {
            direction = Flat(direction);
            return direction.sqrMagnitude > 0.001f ? Vector3.SignedAngle(transform.forward, direction, Vector3.up) : 0f;
        }

        void OnDisable() { controlling = false; if (animator) animator.speed = 1f; }
    }
}

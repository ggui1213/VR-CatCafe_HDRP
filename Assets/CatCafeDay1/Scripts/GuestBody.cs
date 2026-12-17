using UnityEngine;

namespace CatCafe.Day1
{
    /// <summary>A guest's body: plays the animations, blinks, smiles and turns the head towards something.</summary>
    public class GuestBody : MonoBehaviour
    {
        public Animator animator;
        public SkinnedMeshRenderer face;
        public Transform neck, head;
        [Tooltip("Which way the head bone looks, in its own space.")] public Vector3 headForward;
        [Tooltip("Where the guest stands before sitting down and after standing up, seen from the seat.")] public Vector3 sitFrom, standTo;
        [Tooltip("Walking speed of the animation, in metres per second.")] public float stride = 1f;
        public float maxHeadTurn = 55f;

        public Transform LookTarget { get; set; }
        /// <summary>-1 unhappy, 0 neutral, 1 smiling.</summary>
        public float Feeling { get; set; }

        int blinkLeft, blinkRight, smileLeft, smileRight, frownLeft, frownRight, browLeft, browRight;
        float nextBlink, feeling, lookWeight;
        Quaternion look = Quaternion.identity;

        void Awake()
        {
            blinkLeft = Shape("EyeBlinkLeft"); blinkRight = Shape("EyeBlinkRight");
            smileLeft = Shape("MouthSmileLeft"); smileRight = Shape("MouthSmileRight");
            frownLeft = Shape("MouthFrownLeft"); frownRight = Shape("MouthFrownRight");
            browLeft = Shape("BrowDownLeft"); browRight = Shape("BrowDownRight");
            nextBlink = Time.time + Random.Range(1f, 4f);
        }

        int Shape(string ending)
        {
            for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
            {
                string shape = face.sharedMesh.GetBlendShapeName(i);
                if (shape.Contains("AK_") && shape.EndsWith(ending)) return i;
            }
            return -1;
        }

        void Set(int shape, float weight)
        {
            if (shape >= 0) face.SetBlendShapeWeight(shape, Mathf.Clamp01(weight) * 100f);
        }

        public void Play(string state, float fade = 0.25f)
        {
            if (fade <= 0f) animator.Play(state, 0, 0f);
            else animator.CrossFadeInFixedTime(state, fade, 0);
        }

        public void SetWalkSpeed(float metresPerSecond) => animator.SetFloat("Walk Speed", metresPerSecond / stride);

        /// <summary>How far the state has played, 0 to 1, or 0 while another state is still playing.</summary>
        public float Progress(string state)
        {
            var info = animator.GetCurrentAnimatorStateInfo(0);
            return info.IsName(state) ? info.normalizedTime : 0f;
        }

        void Update()
        {
            float sinceBlink = Time.time - nextBlink;
            float blink = sinceBlink < 0f ? 0f : 1f - Mathf.Abs(sinceBlink / 0.08f - 1f); // closes and opens in 0.16 s
            if (sinceBlink > 0.16f) nextBlink = Time.time + Random.Range(2f, 5.5f);
            Set(blinkLeft, blink); Set(blinkRight, blink);

            feeling = Mathf.MoveTowards(feeling, Feeling, Time.deltaTime * 1.5f);
            Set(smileLeft, feeling); Set(smileRight, feeling);
            Set(frownLeft, -feeling * 0.9f); Set(frownRight, -feeling * 0.9f);
            Set(browLeft, -feeling * 0.6f); Set(browRight, -feeling * 0.6f);
        }

        void LateUpdate()
        {
            lookWeight = Mathf.MoveTowards(lookWeight, LookTarget ? 1f : 0f, Time.deltaTime * 2f);
            if (lookWeight <= 0f) return;
            if (LookTarget)
            {
                // Kept in the body's space, so the glance follows the cat smoothly while the body moves.
                Vector3 now = transform.InverseTransformDirection(head.TransformDirection(headForward));
                Vector3 wanted = transform.InverseTransformDirection(LookTarget.position - head.position);
                var turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(now, wanted), maxHeadTurn);
                look = Quaternion.Slerp(look, turn, 1f - Mathf.Exp(-5f * Time.deltaTime));
            }
            float weight = Mathf.SmoothStep(0f, 1f, lookWeight);
            Turn(neck, weight * 0.45f);
            Turn(head, weight * 0.55f);
        }

        void Turn(Transform bone, float amount)
        {
            var turn = transform.rotation * Quaternion.Slerp(Quaternion.identity, look, amount) * Quaternion.Inverse(transform.rotation);
            bone.rotation = turn * bone.rotation;
        }
    }
}

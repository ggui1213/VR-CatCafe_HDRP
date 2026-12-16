using UnityEngine;

namespace CatCafe.Day1
{
    public class Billboard : MonoBehaviour
    {
        Transform cam;

        void LateUpdate()
        {
            if (cam == null)
            {
                if (Camera.main == null) return;
                cam = Camera.main.transform;
            }
            Vector3 away = Vector3.ProjectOnPlane(transform.position - cam.position, Vector3.up);
            if (away.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(away);
        }
    }
}

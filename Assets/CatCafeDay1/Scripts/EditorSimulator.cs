using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.XR.Management;
#endif

namespace CatCafe.Day1
{
    /// <summary>Editor only: adds the XR Interaction Simulator when no headset is running. The object is tagged EditorOnly, so builds leave it out.</summary>
    public class EditorSimulator : MonoBehaviour
    {
        public GameObject simulatorPrefab;
#if UNITY_EDITOR
        void Awake()
        {
            var settings = XRGeneralSettings.Instance;
            bool headset = settings && settings.Manager && settings.Manager.activeLoader;
            if (!headset && simulatorPrefab) Instantiate(simulatorPrefab);
        }
#endif
    }
}

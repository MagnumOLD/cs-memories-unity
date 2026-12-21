using UnityEngine;

namespace CounterStrikeMemories.CIProbe
{
    /// <summary>
    /// Minimal runtime type used to prove Unity imports and compiles scripts
    /// during the cloud Personal licensing/build experiment.
    /// </summary>
    public sealed class CSMUnity2022Probe : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("Counter-Strike: Memories Unity 2022.3 Personal CI probe started.");
        }
    }
}

using UnityEngine;

namespace CounterStrikeMemories.Player
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CSMLadderVolume : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnValidate()
        {
            BoxCollider volume = GetComponent<BoxCollider>();
            if (volume != null)
                volume.isTrigger = true;
        }
    }
}

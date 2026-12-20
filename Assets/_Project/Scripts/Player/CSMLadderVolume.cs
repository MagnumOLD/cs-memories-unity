using UnityEngine;

namespace CounterStrikeMemories.Player
{
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class CSMLadderVolume : MonoBehaviour
    {
        private void Reset()
        {
            ConfigureVolume();
        }

        private void Awake()
        {
            ConfigureVolume();
        }

        private void OnValidate()
        {
            ConfigureVolume();
        }

        private void ConfigureVolume()
        {
            BoxCollider volume = GetComponent<BoxCollider>();
            if (volume != null)
                volume.isTrigger = true;

            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
        }
    }
}

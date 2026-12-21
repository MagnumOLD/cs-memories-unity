using System.Collections.Generic;
using UnityEngine;
using CounterStrikeMemories.Combat;
using CounterStrikeMemories.Match;

namespace CounterStrikeMemories.Player
{
    /// <summary>Connects health/death/respawn state to the imported classic player animations.</summary>
    [DisallowMultipleComponent]
    public sealed class CSMPlayerModelLifecycle : MonoBehaviour
    {
        [SerializeField] private CSMHealthArmor healthArmor;
        [SerializeField] private CSMPlayerModelPresenter modelPresenter;

        private static readonly string[] DeathSequences = { "death1", "death2", "death3" };

        private void Awake()
        {
            if (healthArmor == null) healthArmor = GetComponent<CSMHealthArmor>();
            if (modelPresenter == null) modelPresenter = GetComponent<CSMPlayerModelPresenter>();
        }

        private void OnEnable()
        {
            if (healthArmor == null) healthArmor = GetComponent<CSMHealthArmor>();
            if (healthArmor == null) return;
            healthArmor.Died += OnDied;
            healthArmor.Respawned += OnRespawned;
        }

        private void OnDisable()
        {
            if (healthArmor == null) return;
            healthArmor.Died -= OnDied;
            healthArmor.Respawned -= OnRespawned;
        }

        private void OnDied(CSMHealthArmor source, CSMMatchPlayer attacker)
        {
            CSMGoldSrcPlayerAnimationDriver driver = modelPresenter != null ? modelPresenter.AnimationDriver : null;
            if (driver == null) return;
            var available = new List<string>();
            foreach (string sequence in DeathSequences)
                if (driver.HasSequence(sequence)) available.Add(sequence);
            if (available.Count == 0) return;
            driver.SetAutomaticLocomotion(false);
            if (!driver.PlaySequence(available[Random.Range(0, available.Count)]))
                driver.SetAutomaticLocomotion(true);
        }

        private void OnRespawned(CSMHealthArmor source)
        {
            CSMGoldSrcPlayerAnimationDriver driver = modelPresenter != null ? modelPresenter.AnimationDriver : null;
            if (driver == null) return;
            driver.SetAutomaticLocomotion(true);
            driver.ResumeLocomotion();
        }
    }
}
using System;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>3 corazones iniciales. El café recupera 1.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public int maxHearts = 3;
        public float invulnerableTime = 1.2f;

        public int Hearts { get; private set; }
        public bool Invulnerable => Time.time < invulUntil;

        public event Action Changed;
        public event Action Died;

        float invulUntil;

        void Awake() { Hearts = maxHearts; }

        /// <returns>true si el daño se aplicó.</returns>
        public bool Damage(int amount)
        {
            if (Invulnerable || Hearts <= 0) return false;
            Hearts = Mathf.Max(0, Hearts - amount);
            invulUntil = Time.time + invulnerableTime;
            Changed?.Invoke();
            if (Hearts == 0) Died?.Invoke();
            return true;
        }

        public bool Heal(int amount)
        {
            if (Hearts >= maxHearts) return false;
            Hearts = Mathf.Min(maxHearts, Hearts + amount);
            Changed?.Invoke();
            return true;
        }

        public void SetInvulnerable(float seconds) { invulUntil = Mathf.Max(invulUntil, Time.time + seconds); }

        public void Refill()
        {
            Hearts = maxHearts;
            invulUntil = Time.time + 1.5f;
            Changed?.Invoke();
        }
    }
}

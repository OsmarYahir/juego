using System;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Medidor Carmesí: 3 barras. Se llena corriendo sin parar ni recibir daño, o con Plumas Carmesí.
    /// Cada golpe o choque vacía una barra. Con 3 barras se activa el Modo Rush (6 s).
    /// </summary>
    public class CrimsonMeter : MonoBehaviour
    {
        public const int MaxBars = 3;

        [Header("Llenado por carrera")]
        [Tooltip("Segundos corriendo a velocidad alta sin parar para ganar una barra.")]
        public float secondsPerBar = 3f;

        [Header("Modo Rush")]
        public float rushDuration = 6f;

        public int Bars { get; private set; }
        /// <summary>Progreso 0..1 hacia la siguiente barra (sólo por carrera).</summary>
        public float Progress { get; private set; }
        public bool RushActive => rushTimer > 0f;
        public float RushRemaining01 => rushDuration <= 0 ? 0 : Mathf.Clamp01(rushTimer / rushDuration);

        public event Action Changed;
        public event Action RushStarted;
        public event Action RushEnded;

        float rushTimer;

        void Update()
        {
            if (rushTimer > 0f)
            {
                rushTimer -= Time.deltaTime;
                if (rushTimer <= 0f)
                {
                    rushTimer = 0f;
                    Bars = 0;
                    Progress = 0f;
                    RushEnded?.Invoke();
                    Changed?.Invoke();
                }
            }
        }

        /// <summary>Llamar cada frame indicando si el jugador está corriendo continuamente.</summary>
        public void TickRunning(bool runningFast, float dt)
        {
            if (RushActive) return;
            if (!runningFast)
            {
                if (Progress > 0f) { Progress = 0f; Changed?.Invoke(); }
                return;
            }
            if (Bars >= MaxBars) return;
            Progress += dt / Mathf.Max(0.1f, secondsPerBar);
            if (Progress >= 1f)
            {
                Progress = 0f;
                AddBar();
            }
            else Changed?.Invoke();
        }

        public void AddBar()
        {
            if (RushActive) return;
            Bars = Mathf.Min(MaxBars, Bars + 1);
            Changed?.Invoke();
            if (Bars >= MaxBars) StartRush();
        }

        /// <summary>Golpe recibido o choque contra un obstáculo.</summary>
        public void LoseBar()
        {
            Progress = 0f;
            if (RushActive) { Changed?.Invoke(); return; }
            Bars = Mathf.Max(0, Bars - 1);
            Changed?.Invoke();
        }

        /// <summary>Embestida Carmesí: consume 1 barra (gratis en Modo Rush).</summary>
        public bool TrySpend()
        {
            if (RushActive) return true;
            if (Bars <= 0) return false;
            Bars--;
            Progress = 0f;
            Changed?.Invoke();
            return true;
        }

        public void ResetMeter()
        {
            Bars = 0; Progress = 0f;
            if (rushTimer > 0f) { rushTimer = 0f; RushEnded?.Invoke(); }
            Changed?.Invoke();
        }

        void StartRush()
        {
            rushTimer = rushDuration;
            RushStarted?.Invoke();
            Changed?.Invoke();
        }
    }
}

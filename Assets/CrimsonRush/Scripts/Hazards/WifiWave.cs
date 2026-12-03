using System.Collections.Generic;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Onda Wi-Fi dañina: campo de energía intermitente. Daña y frena al cruzarlo mientras está activo.
    /// Un Interruptor de energía con el mismo "zone" lo apaga temporalmente.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class WifiWave : MonoBehaviour
    {
        public static readonly List<WifiWave> All = new List<WifiWave>();

        public int zone;
        public float onTime = 1.4f;
        public float offTime = 1.2f;
        public float warnTime = 0.35f;
        public float timeOffset;
        public SpriteRenderer[] visuals;

        public bool Active { get; private set; }
        float disabledUntil;
        BoxCollider2D box;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { box = GetComponent<BoxCollider2D>(); box.isTrigger = true; }

        public void PowerOff(float seconds) { disabledUntil = Time.time + seconds; }
        public bool PoweredOff => Time.time < disabledUntil;

        void Update()
        {
            float cycle = onTime + offTime;
            float t = Mathf.Repeat(Time.time + timeOffset, cycle);
            bool powered = !PoweredOff;
            Active = powered && t < onTime;
            bool warning = powered && !Active && t > cycle - warnTime;

            float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 20f);
            foreach (var v in visuals)
            {
                if (!v) continue;
                Color c = Color.white;
                if (!powered) c = new Color(.4f, .4f, .5f, .15f);
                else if (Active) c = new Color(1f, 1f, 1f, .95f);
                else if (warning) c = new Color(1f, .6f, .7f, Mathf.Repeat(Time.time * 10f, 1f) > .5f ? .6f : .2f);
                else c = new Color(1f, 1f, 1f, .12f);
                v.color = c;
                v.transform.localScale = Vector3.one * (Active ? pulse : 0.9f) * baseScale(v);
            }
        }

        readonly Dictionary<SpriteRenderer, float> scales = new Dictionary<SpriteRenderer, float>();
        float baseScale(SpriteRenderer v)
        {
            if (!scales.TryGetValue(v, out var s)) { s = v.transform.localScale.x; scales[v] = s; }
            return s;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!Active || !PlayerCheck.Is(other, out var p)) return;
            if (p.Hurt(1, transform.position, true))
            {
                Sfx.Play("wifi", .8f);
                Fx.Burst(p.transform.position + Vector3.up, new Color(1f, .5f, .7f), 10);
            }
            p.ApplySlow(1f);
        }
    }
}

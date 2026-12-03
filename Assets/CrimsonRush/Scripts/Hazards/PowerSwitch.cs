using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Interruptor de energía: al tocarlo (o golpearlo) apaga temporalmente las ondas Wi-Fi de su zona.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class PowerSwitch : MonoBehaviour, IHittable
    {
        public int zone;
        public float duration = 8f;
        public SpriteRenderer sprite;
        float until;

        void Start() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D other) { if (PlayerCheck.Is(other, out _)) Activate(); }

        public bool TakeHit(HitInfo hit) { Activate(); return true; }

        void Activate()
        {
            if (Time.time < until - duration + 0.5f) return;
            until = Time.time + duration;
            foreach (var w in WifiWave.All) if (w.zone == zone) w.PowerOff(duration);
            Sfx.Play("switch", .8f, 0f); Sfx.Play("power_down", .7f, 0f);
            HUD.Instance?.Flash($"Ondas Wi-Fi apagadas ({duration:0} s)");
            Fx.Ring(transform.position, new Color(.4f, 1f, .6f), 2.5f, .4f);
        }

        void Update()
        {
            if (!sprite) return;
            bool on = Time.time < until;
            sprite.color = on ? new Color(.5f, 1f, .6f) : Color.white;
            sprite.flipY = on;
        }
    }
}

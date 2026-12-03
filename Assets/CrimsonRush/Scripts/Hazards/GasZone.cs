using System.Collections.Generic;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Nube de gas tóxico. Morado (Slow): frena mientras estás dentro. Verde (Invert): invierte la gravedad
    /// mientras estás dentro. Una válvula de su zona la disipa (sólo el morado), un interruptor la ventila un rato.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class GasZone : MonoBehaviour
    {
        public enum Kind { Slow, Invert }
        public static readonly List<GasZone> All = new List<GasZone>();

        public Kind kind;
        public int zone;
        public SpriteRenderer[] clouds = new SpriteRenderer[0];
        public SpriteRenderer haze;

        bool off; float offUntil = -1f;
        bool playerInside;
        Vector3[] basePos;
        float particleTimer;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            GetComponent<Collider2D>().isTrigger = true;
            basePos = new Vector3[clouds.Length];
            for (int i = 0; i < clouds.Length; i++) if (clouds[i]) basePos[i] = clouds[i].transform.localPosition;
        }

        public bool Active => !off && Time.time >= offUntil;

        /// <summary>Disipa la nube para siempre (válvula cerrada).</summary>
        public void Dissipate() { off = true; LeavePlayer(); }
        /// <summary>Ventila la nube unos segundos (interruptor).</summary>
        public void Ventilate(float seconds) { offUntil = Time.time + seconds; LeavePlayer(); }

        void LeavePlayer()
        {
            if (playerInside && kind == Kind.Invert) PlayerController.Instance?.ExitInvertGas();
            playerInside = false;
        }

        void Update()
        {
            float target = Active ? 1f : 0f;
            float t = Time.time;
            for (int i = 0; i < clouds.Length; i++)
            {
                var c = clouds[i]; if (!c) continue;
                c.transform.localPosition = basePos[i] + new Vector3(Mathf.Sin(t * .7f + i) * .25f, Mathf.Sin(t * 1.1f + i * 2f) * .15f, 0);
                var col = c.color; col.a = Mathf.MoveTowards(col.a, target * .8f, Time.deltaTime * 1.5f); c.color = col;
            }
            if (haze) { var h = haze.color; h.a = Mathf.MoveTowards(h.a, target * (kind == Kind.Invert ? .22f : .28f), Time.deltaTime); haze.color = h; }

            if (!Active) { if (kind == Kind.Invert) TrackInvert(); return; }
            particleTimer -= Time.deltaTime;
            if (particleTimer <= 0f)
            {
                particleTimer = .25f;
                var b = GetComponent<Collider2D>().bounds;
                var p = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
                Fx.Burst(p, kind == Kind.Invert ? new Color(.6f, 1f, .3f, .6f) : new Color(.75f, .45f, .95f, .6f), 1, 1.2f);
            }
            if (kind == Kind.Invert) TrackInvert();
        }

        /// <summary>Gas verde: comprobación continua de si Crimson está dentro (más robusta que los eventos de trigger).</summary>
        void TrackInvert()
        {
            var pl = PlayerController.Instance;
            bool inside = Active && pl && pl.State != PlayerState.Dead && GetComponent<Collider2D>().bounds.Intersects(pl.Col.bounds);
            if (inside && !playerInside) { playerInside = true; pl.EnterInvertGas(); }
            else if (!inside && playerInside) { playerInside = false; if (pl) pl.ExitInvertGas(); }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!Active || kind != Kind.Slow || !PlayerCheck.Is(other, out var p)) return;
            p.ApplySlow(.25f);
        }
    }
}

using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Válvula de la fuga de gas (objetivo del Nivel 3). Un golpe la cierra y disipa el gas morado de su zona.</summary>
    public class Valve : MonoBehaviour, IHittable
    {
        public int zone;
        public SpriteRenderer sprite;
        public Sprite closedSprite;
        public SpriteRenderer lamp;
        bool closed;

        public bool TakeHit(HitInfo hit)
        {
            if (closed) return false;
            closed = true;
            if (sprite && closedSprite) sprite.sprite = closedSprite;
            if (lamp) lamp.color = new Color(.3f, 1f, .4f);
            foreach (var g in GasZone.All.ToArray())
                if (g.zone == zone && g.kind == GasZone.Kind.Slow) g.Dissipate();
            Sfx.Play("valve", 1f, 0f);
            Sfx.Play("power_down", .5f, 0f);
            Fx.Ring(transform.position + Vector3.up * .8f, new Color(.5f, 1f, .5f, .9f), 4f, .5f);
            Fx.Text(transform.position + Vector3.up * 2.2f, "¡VÁLVULA CERRADA!", new Color(.6f, 1f, .5f));
            CameraFollow.Instance?.Shake(.12f, .15f);
            GameManager.Instance?.DestroyContract();
            return true;
        }

        void Update()
        {
            if (closed || !lamp) return;
            lamp.color = new Color(1f, .3f, .3f, .55f + .45f * Mathf.Sin(Time.time * 6f));
        }
    }
}

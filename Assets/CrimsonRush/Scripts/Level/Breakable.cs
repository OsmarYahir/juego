using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Paredes agrietadas y cajas: sólo la Embestida Carmesí las rompe.</summary>
    public class Breakable : MonoBehaviour, IHittable
    {
        public bool requiresDash = true;
        public Sprite debris;
        public int debrisCount = 7;
        public GameObject revealOnBreak;
        public string message;

        public virtual bool TakeHit(HitInfo hit)
        {
            if (requiresDash && hit.kind != HitKind.Dash)
            {
                Fx.Text(transform.position + Vector3.up * 2f, "¡Usa la Embestida! (Shift)", Color.white);
                Sfx.Play("blocked", .4f);
                return true;
            }
            Break();
            return true;
        }

        protected virtual void Break()
        {
            var b = GetComponentInChildren<SpriteRenderer>() ? GetComponentInChildren<SpriteRenderer>().bounds.center : transform.position;
            Fx.Debris(b, debris, debrisCount);
            Sfx.Play(this is StudentCage ? "cage_break" : "break", .9f);
            Fx.Burst(b, new Color(.5f, .6f, .9f), 10);
            CameraFollow.Instance?.Shake(.15f, .2f);
            if (revealOnBreak) revealOnBreak.SetActive(true);
            if (!string.IsNullOrEmpty(message)) HUD.Instance?.Flash(message);
            Destroy(gameObject);
        }
    }
}

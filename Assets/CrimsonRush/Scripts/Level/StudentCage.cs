using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Jaula de estudiante (3 por nivel). Se rompe con Embestida o con plumas.</summary>
    public class StudentCage : Breakable
    {
        public int hp = 2;
        void Reset() { requiresDash = false; }

        public override bool TakeHit(HitInfo hit)
        {
            hp -= hit.kind == HitKind.Dash ? 99 : hit.damage;
            if (hp > 0) Sfx.Play("hit", .6f);
            Fx.Flash(GetComponentInChildren<SpriteRenderer>(), new Color(1f, .6f, .6f), .08f);
            if (hp <= 0) Break();
            return true;
        }

        protected override void Break()
        {
            GameManager.Instance?.RescueStudent();
            Sfx.Play("rescue", .8f, 0f);
            Fx.Text(transform.position + Vector3.up * 2f, "¡Gracias, Crimson!", new Color(.6f, 1f, 1f));
            base.Break();
        }
    }
}

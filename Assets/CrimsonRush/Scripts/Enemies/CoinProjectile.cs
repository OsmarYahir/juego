using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Moneda de oro: la disparan las torretas (ráfagas de 3), cae en la lluvia de Vipera y sale de los sacos al reventar.
    /// Daña al tocar a Crimson; una patada o una pluma la desvía.
    /// </summary>
    public class CoinProjectile : MonoBehaviour, IHittable
    {
        Vector2 vel;
        float gravity, life = 4f;
        bool spin;

        public static CoinProjectile Spawn(Sprite s, Vector3 pos, Vector2 velocity, float gravity, float size = .45f)
        {
            var go = new GameObject("Moneda");
            int e = LayerMask.NameToLayer("Enemy"); go.layer = e < 0 ? 0 : e;
            go.transform.position = pos;
            var c = go.AddComponent<CoinProjectile>();
            c.vel = velocity; c.gravity = gravity; c.spin = gravity > 0f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s ? s : Fx.Dot; sr.sortingOrder = 15;
            if (!s) sr.color = new Color(1f, .82f, .25f);
            float k = s ? size / Mathf.Max(.05f, s.bounds.size.y) : size * 2f;
            go.transform.localScale = new Vector3(k, k, 1f);
            var col = go.AddComponent<CircleCollider2D>(); col.isTrigger = true;
            col.radius = s ? .5f * s.bounds.size.y * .8f : .15f;
            return c;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            vel.y -= gravity * Time.deltaTime;
            transform.position += (Vector3)(vel * Time.deltaTime);
            // giro "de canto": la moneda se aplasta y se estira como si girara
            float sx = spin ? Mathf.Abs(Mathf.Cos(Time.time * 14f + transform.position.x)) * .8f + .2f : 1f;
            var s = transform.localScale; transform.localScale = new Vector3(Mathf.Abs(s.y) * sx, s.y, 1f);

            var p = PlayerController.Instance;
            if (p && p.Col.bounds.Intersects(new Bounds(transform.position, Vector3.one * .4f)))
            {
                p.Hurt(1, transform.position, true);
                Sfx.Play("coin", .7f);
                Fx.Burst(transform.position, new Color(1f, .85f, .3f), 8, 4f);
                Destroy(gameObject);
                return;
            }
            var hit = Physics2D.OverlapPoint(transform.position, Layers.SolidMask);
            if (hit && !hit.isTrigger && !hit.usedByEffector)
            {
                Fx.Burst(transform.position, new Color(1f, .85f, .3f), 5, 3f);
                Destroy(gameObject);
            }
        }

        public bool TakeHit(HitInfo hit)
        {
            Sfx.Play("blocked", .5f);
            Fx.Text(transform.position + Vector3.up * .6f, "¡DESVIADA!", new Color(1f, .85f, .3f));
            Fx.Burst(transform.position, new Color(1f, .85f, .3f), 8);
            Destroy(gameObject);
            return true;
        }
    }
}

using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Carpeta-shuriken de Haena. Daña al tocar; una patada o una pluma la desvía.</summary>
    public class FolderProjectile : MonoBehaviour, IHittable
    {
        Vector2 vel;
        float life = 4f;
        SpriteRenderer sr;

        public static FolderProjectile Spawn(Sprite s, Vector3 pos, Vector2 velocity)
        {
            var go = new GameObject("CarpetaShuriken");
            go.layer = LayerMask.NameToLayer("Enemy") < 0 ? 0 : LayerMask.NameToLayer("Enemy");
            go.transform.position = pos;
            var f = go.AddComponent<FolderProjectile>();
            f.sr = go.AddComponent<SpriteRenderer>();
            f.sr.sprite = s ? s : Fx.Dot; f.sr.sortingOrder = 15;
            if (!s) f.sr.color = new Color(1f, .85f, .5f);
            go.transform.localScale = Vector3.one * .8f;
            var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = .35f;
            f.vel = velocity;
            return f;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            transform.position += (Vector3)(vel * Time.deltaTime);
            transform.Rotate(0, 0, 900f * Time.deltaTime);
            var p = PlayerController.Instance;
            if (p && p.Col.bounds.Intersects(new Bounds(transform.position, Vector3.one * .6f)))
            {
                p.Hurt(1, transform.position, true);
                Fx.Burst(transform.position, new Color(1f, .9f, .6f), 8);
                Destroy(gameObject);
                return;
            }
            if (Physics2D.OverlapPoint(transform.position, Layers.SolidMask & ~(1 << 2)) is Collider2D w && !w.isTrigger && !w.usedByEffector)
            {
                Fx.Burst(transform.position, new Color(1f, .9f, .6f), 5, 3f);
                Destroy(gameObject);
            }
        }

        public bool TakeHit(HitInfo hit)
        {
            Sfx.Play("blocked", .5f);
            Fx.Text(transform.position + Vector3.up * .6f, "¡DESVIADA!", new Color(1f, .9f, .5f));
            Fx.Burst(transform.position, new Color(1f, .9f, .6f), 8);
            Destroy(gameObject);
            return true;
        }
    }
}

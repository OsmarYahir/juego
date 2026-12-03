using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Pluma Filo: proyectil recto que daña enemigos (doble daño en Modo Rush).</summary>
    public class FeatherProjectile : MonoBehaviour
    {
        public float life = 0.9f;
        int damage = 1;
        Vector2 velocity;

        public void Launch(Sprite sprite, Vector2 vel, int dmg)
        {
            velocity = vel; damage = dmg;
            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite ? sprite : Fx.Dot;
            sr.sortingOrder = 20;
            sr.flipX = vel.x < 0;
            if (!sprite) sr.color = new Color(1f, .2f, .3f);
            transform.localScale = Vector3.one * 0.9f;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            Vector2 p = transform.position;
            Vector2 step = velocity * Time.deltaTime;
            // impacto contra enemigos / objetos golpeables y paredes
            foreach (var hit in Physics2D.CircleCastAll(p, 0.25f, step.normalized, step.magnitude, Physics2D.AllLayers))
            {
                var col = hit.collider;
                if (PlayerController.Instance && col.attachedRigidbody == PlayerController.Instance.Body) continue;
                var h = col.GetComponentInParent<IHittable>();
                if (h != null)
                {
                    if (h.TakeHit(new HitInfo(damage, HitKind.Feather, p)))
                    {
                        Fx.Burst(hit.point, new Color(1f, .3f, .35f), 8);
                        Sfx.Play("hit", .6f);
                        Destroy(gameObject);
                        return;
                    }
                    continue;
                }
                if (!col.isTrigger && !col.usedByEffector && col.gameObject.layer != Layers.Enemy)
                {
                    Fx.Burst(hit.point, new Color(.8f, .8f, 1f), 5, 3f);
                    Destroy(gameObject);
                    return;
                }
            }
            transform.position = p + step;
        }
    }
}

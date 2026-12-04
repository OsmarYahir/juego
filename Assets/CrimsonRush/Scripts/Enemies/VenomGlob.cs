using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Escupitajo venenoso de Vipera: daña al tocar y, al caer al suelo, deja un charco de veneno 4 s.</summary>
    public class VenomGlob : MonoBehaviour, IHittable
    {
        Vector2 vel; float gravity, life = 4f;
        Sprite puddle;
        public static readonly System.Collections.Generic.List<VenomGlob> All = new System.Collections.Generic.List<VenomGlob>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static VenomGlob Spawn(Sprite s, Sprite puddleSprite, Vector3 pos, Vector2 velocity, float gravity)
        {
            var go = new GameObject("Veneno");
            int e = LayerMask.NameToLayer("Enemy"); go.layer = e < 0 ? 0 : e;
            go.transform.position = pos;
            var v = go.AddComponent<VenomGlob>();
            v.vel = velocity; v.gravity = gravity; v.puddle = puddleSprite;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s ? s : Fx.Dot; sr.sortingOrder = 15;
            sr.color = new Color(.6f, 1f, .45f);
            go.transform.localScale = Vector3.one * (s ? .5f / Mathf.Max(.05f, s.bounds.size.y) : 1.2f);
            var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = s ? .45f * s.bounds.size.y : .2f;
            return v;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            vel.y -= gravity * Time.deltaTime;
            transform.position += (Vector3)(vel * Time.deltaTime);
            if (Random.value < .4f) Fx.Burst(transform.position, new Color(.5f, 1f, .3f, .7f), 1, .8f);
            var p = PlayerController.Instance;
            if (p && p.Col.bounds.Intersects(new Bounds(transform.position, Vector3.one * .5f)))
            {
                if (p.Hurt(1, transform.position, true)) Sfx.Play("acid", .8f);
                Fx.Burst(transform.position, new Color(.5f, 1f, .3f), 10, 5f);
                Destroy(gameObject);
                return;
            }
            var hit = Physics2D.OverlapPoint(transform.position, Layers.SolidMask);
            if (hit && !hit.isTrigger && (!hit.usedByEffector || vel.y < 0f))
            {
                Fx.Burst(transform.position, new Color(.5f, 1f, .3f), 10, 4f);
                Sfx.At("acid", transform.position, .5f);
                if (vel.y < 0f) MakePuddle(transform.position);
                Destroy(gameObject);
            }
        }

        void MakePuddle(Vector3 at)
        {
            // apoya el charco sobre la superficie que golpeó
            var up = Physics2D.Raycast(at + Vector3.up * .6f, Vector2.down, 1.5f, Layers.SolidMask);
            float y = up.collider ? up.point.y : at.y;
            var go = new GameObject("CharcoVeneno") { layer = 2 };
            go.transform.position = new Vector3(at.x, y, 0);
            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.8f, .5f); box.offset = new Vector2(0, .2f);
            go.AddComponent<AcidPuddle>();
            var sr = new GameObject("charco").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(go.transform, false);
            sr.sprite = puddle ? puddle : Fx.Dot; sr.sortingOrder = 3; sr.color = new Color(.6f, 1f, .5f, .9f);
            if (puddle) sr.transform.localScale = new Vector3(1.9f / puddle.bounds.size.x, .55f / puddle.bounds.size.y, 1);
            sr.transform.localPosition = new Vector3(0f, -.05f, 0f);
            Destroy(go, 4f);
        }

        public bool TakeHit(HitInfo hit)
        {
            Sfx.Play("blocked", .5f);
            Fx.Burst(transform.position, new Color(.5f, 1f, .3f), 8);
            Destroy(gameObject);
            return true;
        }
    }
}

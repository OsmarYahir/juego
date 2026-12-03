using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Proyectiles de la Warningbug. Acid: bola de ácido hirviente con trayectoria parabólica.
    /// Bomb: bomba de humo que cae y deja una nube morada que frena unos segundos.
    /// Una patada o una pluma los desvía.
    /// </summary>
    public class AcidProjectile : MonoBehaviour, IHittable
    {
        public enum Kind { Acid, Bomb }
        Kind kind; Vector2 vel; float gravity; float life = 5f;
        Sprite smokeCloud;

        public static AcidProjectile Spawn(Kind kind, Sprite s, Sprite cloud, Vector3 pos, Vector2 velocity, float gravity)
        {
            var go = new GameObject(kind == Kind.Acid ? "AcidoHirviente" : "BombaHumo");
            int e = LayerMask.NameToLayer("Enemy"); go.layer = e < 0 ? 0 : e;
            go.transform.position = pos;
            var p = go.AddComponent<AcidProjectile>();
            p.kind = kind; p.vel = velocity; p.gravity = gravity; p.smokeCloud = cloud;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s ? s : Fx.Dot; sr.sortingOrder = 15;
            if (!s) sr.color = new Color(.6f, 1f, .2f);
            go.transform.localScale = Vector3.one * (kind == Kind.Acid ? .7f : .75f);
            var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = .3f;
            return p;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            vel.y -= gravity * Time.deltaTime;
            transform.position += (Vector3)(vel * Time.deltaTime);
            if (kind == Kind.Bomb) transform.Rotate(0, 0, 360f * Time.deltaTime);
            if (Random.value < .3f) Fx.Burst(transform.position, kind == Kind.Acid ? new Color(.6f, 1f, .2f, .7f) : new Color(.7f, .7f, .6f, .6f), 1, .8f);

            var pl = PlayerController.Instance;
            if (pl && pl.Col.bounds.Intersects(new Bounds(transform.position, Vector3.one * .55f))) { Impact(true); return; }
            var hit = Physics2D.OverlapPoint(transform.position, Layers.SolidMask);
            if (hit && !hit.isTrigger && !hit.usedByEffector) Impact(false);
        }

        void Impact(bool onPlayer)
        {
            var pl = PlayerController.Instance;
            if (kind == Kind.Acid)
            {
                if (onPlayer && pl) { if (pl.Hurt(1, transform.position, true)) Sfx.Play("acid", .9f); }
                Fx.Burst(transform.position, new Color(.6f, 1f, .2f), 12, 5f);
                Sfx.At("acid", transform.position, .5f);
            }
            else
            {
                Sfx.At("explosion", transform.position, .7f);
                Fx.Burst(transform.position, new Color(.8f, .8f, .6f), 16, 6f);
                Fx.Ring(transform.position, new Color(.7f, 1f, .3f, .8f), 1.6f / .4375f, .3f);
                CameraFollow.Instance?.Shake(.12f, .18f);
                if (pl && Vector2.Distance(pl.Col.bounds.center, transform.position) < 1.6f) pl.Hurt(1, transform.position, true);
                SpawnCloud(transform.position);
            }
            Destroy(gameObject);
        }

        void SpawnCloud(Vector3 at)
        {
            var go = new GameObject("NubeHumo");
            go.transform.position = at + Vector3.up * .8f;
            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(2.4f, 2f);
            go.layer = 2;
            var gz = go.AddComponent<GasZone>(); gz.kind = GasZone.Kind.Slow; gz.zone = -1;
            var sr = new GameObject("nube").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(go.transform, false);
            sr.sprite = smokeCloud ? smokeCloud : Fx.Dot; sr.sortingOrder = 16; sr.color = new Color(1, 1, 1, 0);
            if (smokeCloud) sr.transform.localScale = Vector3.one * (2.2f / Mathf.Max(.1f, smokeCloud.bounds.size.x));
            gz.clouds = new[] { sr };
            go.AddComponent<SelfDestruct>().seconds = 3.5f;
        }

        public bool TakeHit(HitInfo hit)
        {
            Sfx.Play("blocked", .5f);
            Fx.Text(transform.position + Vector3.up * .6f, "¡DESVIADO!", new Color(.7f, 1f, .4f));
            Fx.Burst(transform.position, new Color(.6f, 1f, .2f), 8);
            Destroy(gameObject);
            return true;
        }

        class SelfDestruct : MonoBehaviour
        {
            public float seconds;
            void Update()
            {
                seconds -= Time.deltaTime;
                if (seconds < .6f) { var g = GetComponent<GasZone>(); if (g) g.Ventilate(5f); }
                if (seconds <= 0f) Destroy(gameObject);
            }
        }
    }
}

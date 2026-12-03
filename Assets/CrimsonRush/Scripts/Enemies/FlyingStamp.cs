using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Sello volador "REPROBADO": flota, te sigue y cae en picada cuando pasas debajo.
    /// Si te aplasta te deja quieto 1 s. Al caer se queda clavado un momento (vulnerable). Muere de un golpe.
    /// </summary>
    public class FlyingStamp : MonoBehaviour, IHittable
    {
        public AnimPlayer anim;
        public SpriteRenderer sprite;
        public float followSpeed = 2.6f;
        public float leash = 4.5f;
        public float diveSpeed = 15f;
        public float stunTime = 1f;

        Vector3 home;
        bool busy, dead;
        float bob;

        void Start() { home = transform.position; bob = Random.value * 6f; anim?.Play("fly"); }

        void Update()
        {
            if (busy || dead) return;
            var p = PlayerController.Instance; if (!p) return;
            float dx = p.transform.position.x - transform.position.x;
            Vector3 pos = transform.position;
            if (Mathf.Abs(p.transform.position.x - home.x) < 9f)
                pos.x = Mathf.MoveTowards(pos.x, Mathf.Clamp(p.transform.position.x, home.x - leash, home.x + leash), followSpeed * Time.deltaTime);
            pos.y = home.y + Mathf.Sin(Time.time * 3f + bob) * .2f;
            transform.position = pos;
            if (sprite) sprite.flipX = dx < 0;
            if (Mathf.Abs(dx) < .9f && p.transform.position.y < transform.position.y - .5f) StartCoroutine(Dive());
        }

        IEnumerator Dive()
        {
            busy = true;
            anim?.Play("dive", true);
            Sfx.Play("stamp_warn", .6f);
            Vector3 b = transform.position;
            for (float t = 0; t < .25f; t += Time.deltaTime) { transform.position = b + (Vector3)(Random.insideUnitCircle * .05f); yield return null; }
            transform.position = b;
            var hit = Physics2D.Raycast(transform.position, Vector2.down, 20f, Layers.SolidMask);
            float floor = hit.collider ? hit.point.y : transform.position.y - 10f;
            bool squashed = false;
            while (transform.position.y > floor + .05f && !dead)
            {
                transform.position += Vector3.down * diveSpeed * Time.deltaTime;
                if (transform.position.y < floor) transform.position = new Vector3(transform.position.x, floor, 0);
                var p = PlayerController.Instance;
                var pb = p ? p.Col.bounds : default;
                if (!squashed && p && transform.position.x > pb.min.x - .5f && transform.position.x < pb.max.x + .5f &&
                    transform.position.y < pb.max.y && transform.position.y > pb.min.y - .1f)
                {
                    squashed = true;
                    if (p.Hurt(1, transform.position, false)) p.Stun(stunTime);
                }
                yield return null;
            }
            if (dead) yield break;
            anim?.Play("stuck", true);
            Sfx.Play("stamp", .9f);
            CameraFollow.Instance?.Shake(.1f, .15f);
            Fx.Burst(transform.position, new Color(.9f, .2f, .25f), 8, 4f);
            Fx.Text(transform.position + Vector3.up * .8f, "REPROBADO", new Color(1f, .3f, .3f));
            yield return new WaitForSeconds(1.1f);
            anim?.Play("fly", true);
            while (!dead && Vector3.Distance(transform.position, home) > .05f)
            {
                transform.position = Vector3.MoveTowards(transform.position, home, 5f * Time.deltaTime);
                yield return null;
            }
            busy = false;
        }

        public bool TakeHit(HitInfo hit)
        {
            if (dead) return false;
            dead = true;
            StopAllCoroutines();
            Sfx.Play("virus_die", .7f);
            Fx.Burst(transform.position + Vector3.up * .5f, new Color(1f, 1f, 1f), 12, 6f);
            Fx.Text(transform.position + Vector3.up * 1.2f, "¡APROBADO!", new Color(.5f, 1f, .5f));
            Destroy(gameObject);
            return true;
        }
    }
}

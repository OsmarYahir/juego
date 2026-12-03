using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Matraz explosivo: patrulla; cuando te ve, se enciende, corre hacia ti y estalla (radio de daño).
    /// Si lo golpeas antes, estalla en el acto con menos alcance: mejor romperlo de lejos con la Pluma.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class ExplosiveFlask : MonoBehaviour, IHittable
    {
        public float walkSpeed = 1.6f;
        public float runSpeed = 6.5f;
        public float sight = 7f;
        public float fuse = 1.4f;
        public float radius = 1.9f;
        public int direction = -1;
        public AnimPlayer anim;
        public SpriteRenderer sprite;
        public Transform visual;
        public Sprite smoke;

        Rigidbody2D rb; Collider2D col;
        bool lit, done;
        float stuckTime, lastX;

        void Awake() { rb = GetComponent<Rigidbody2D>(); col = GetComponent<Collider2D>(); rb.freezeRotation = true; }

        void FixedUpdate()
        {
            if (done || lit) return;
            var b = col.bounds;
            Vector2 front = new Vector2(direction > 0 ? b.max.x + .05f : b.min.x - .05f, b.min.y + .1f);
            bool groundAhead = Physics2D.Raycast(front, Vector2.down, .6f, Layers.SolidMask);
            bool wallAhead = Physics2D.Raycast(new Vector2(front.x, b.center.y), Vector2.right * direction, .1f, Layers.SolidMask);
            if (!groundAhead || wallAhead) direction = -direction;
            rb.linearVelocity = new Vector2(direction * walkSpeed, rb.linearVelocity.y);
            if (Mathf.Abs(rb.position.x - lastX) < walkSpeed * Time.fixedDeltaTime * .2f) stuckTime += Time.fixedDeltaTime; else stuckTime = 0f;
            lastX = rb.position.x;
            if (stuckTime > .5f) { stuckTime = 0f; direction = -direction; }

            var p = PlayerController.Instance;
            if (p && !p.GravityInverted)
            {
                Vector2 d = p.transform.position - transform.position;
                if (Mathf.Abs(d.y) < 1.6f && Mathf.Abs(d.x) < sight) StartCoroutine(Fuse());
            }
        }

        IEnumerator Fuse()
        {
            lit = true;
            anim?.Play("fuse", true);
            Sfx.At("fuse", transform.position, .7f);
            Fx.Text(transform.position + Vector3.up * 1.8f, "¡¡!!", new Color(.7f, 1f, .3f));
            float t = 0;
            while (t < fuse && !done)
            {
                t += Time.deltaTime;
                var p = PlayerController.Instance;
                if (p)
                {
                    direction = p.transform.position.x > transform.position.x ? 1 : -1;
                    var b = col.bounds;
                    Vector2 front = new Vector2(direction > 0 ? b.max.x + .05f : b.min.x - .05f, b.min.y + .1f);
                    bool ground = Physics2D.Raycast(front, Vector2.down, .6f, Layers.SolidMask);
                    rb.linearVelocity = new Vector2(ground ? direction * runSpeed : 0f, rb.linearVelocity.y);
                    if (Vector2.Distance(p.Col.bounds.center, col.bounds.center) < 1.1f) break;
                }
                if (sprite) sprite.color = Color.Lerp(Color.white, new Color(.8f, 1f, .4f), Mathf.PingPong(t * (6f + t * 8f), 1f));
                yield return null;
            }
            Explode(radius);
        }

        void Explode(float r)
        {
            if (done) return;
            done = true;
            StopAllCoroutines();
            rb.linearVelocity = Vector2.zero; col.enabled = false; rb.simulated = false;
            Vector3 c = col.bounds.center;
            Sfx.At("explosion", c, .9f);
            Fx.Burst(c, new Color(.6f, 1f, .2f), 22, 8f);
            Fx.Burst(c, new Color(1f, .7f, .2f), 10, 6f);
            Fx.Ring(c, new Color(.6f, 1f, .3f, .9f), r * 2f / .4375f * .5f, .35f);
            Fx.Debris(c, smoke, 3, .4f);
            CameraFollow.Instance?.Shake(.2f, .25f);
            var p = PlayerController.Instance;
            if (p && Vector2.Distance(p.Col.bounds.center, c) < r) p.Hurt(1, c, true);
            StartCoroutine(BoomAnim());
        }

        IEnumerator BoomAnim()
        {
            anim?.Play("boom", true);
            yield return new WaitForSeconds(.6f);
            float t = 0;
            while (t < .3f) { t += Time.deltaTime; if (sprite) sprite.color = new Color(1, 1, 1, 1 - t / .3f); yield return null; }
            Destroy(gameObject);
        }

        public bool TakeHit(HitInfo hit)
        {
            if (done) return false;
            Fx.Text(transform.position + Vector3.up * 1.6f, "¡CRASH!", new Color(.7f, 1f, .4f));
            Explode(radius * (hit.kind == HitKind.Feather ? .6f : .8f));
            return true;
        }

        void Update()
        {
            if (visual) { var s = visual.localScale; s.x = Mathf.Abs(s.x) * (direction > 0 ? 1 : -1); visual.localScale = s; }
            if (!lit && !done && anim) anim.Play("run");
        }
    }
}

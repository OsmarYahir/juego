using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Guardia de DN: patrulla y, si te ve delante, embiste con su tolete. Aguanta 3 golpes;
    /// la Embestida o la silla ejecutiva lo derriban de una.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Guard : MonoBehaviour, IHittable
    {
        public int hp = 3;
        public float walkSpeed = 1.8f;
        public float chargeSpeed = 9f;
        public float sight = 6.5f;
        public int direction = -1;
        public AnimPlayer anim;
        public SpriteRenderer sprite;
        public Transform visual;

        Rigidbody2D rb; Collider2D col;
        bool charging, dead;
        float cooldown, hitCooldown, stunUntil, stuckTime, lastX;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>(); col = GetComponent<Collider2D>();
            rb.freezeRotation = true;
        }

        void FixedUpdate()
        {
            if (dead) return;
            cooldown -= Time.fixedDeltaTime; hitCooldown -= Time.fixedDeltaTime;
            var p = PlayerController.Instance;
            if (Time.time < stunUntil) { rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); return; }

            if (!charging)
            {
                var b = col.bounds;
                Vector2 front = new Vector2(direction > 0 ? b.max.x + .05f : b.min.x - .05f, b.min.y + .1f);
                bool groundAhead = Physics2D.Raycast(front, Vector2.down, .6f, Layers.SolidMask);
                bool wallAhead = Physics2D.Raycast(new Vector2(front.x, b.center.y), Vector2.right * direction, .1f, Layers.SolidMask);
                if (!groundAhead || wallAhead) direction = -direction;
                rb.linearVelocity = new Vector2(direction * walkSpeed, rb.linearVelocity.y);
                // red de seguridad: si quiere andar pero no avanza (atascado en una junta de tiles), salta y gira
                if (Mathf.Abs(rb.position.x - lastX) < walkSpeed * Time.fixedDeltaTime * .2f) stuckTime += Time.fixedDeltaTime;
                else stuckTime = 0f;
                lastX = rb.position.x;
                if (stuckTime > .5f) { stuckTime = 0f; direction = -direction; rb.linearVelocity = new Vector2(direction * walkSpeed, 4f); }
                if (p && cooldown <= 0f)
                {
                    Vector2 d = p.transform.position - transform.position;
                    if (Mathf.Abs(d.y) < 1.6f && Mathf.Abs(d.x) < sight && Mathf.Sign(d.x) == direction) StartCoroutine(Charge());
                }
            }
            if (p && hitCooldown <= 0f && p.Col.bounds.Intersects(col.bounds))
            {
                if (p.IsDashing || p.InChair) { TakeHit(new HitInfo(3, HitKind.Dash, p.transform.position)); return; }
                if (p.Hurt(1, transform.position, true)) { p.ApplySlow(1.5f); hitCooldown = .6f; }
            }
        }

        IEnumerator Charge()
        {
            charging = true;
            anim?.Play("alert", true);
            Sfx.At("guard_alert", transform.position, .8f);
            Fx.Text(transform.position + Vector3.up * 2.2f, "¡ALTO!", new Color(1f, .85f, .3f));
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            yield return new WaitForSeconds(.45f);
            anim?.Play("charge", true);
            Sfx.At("guard_charge", transform.position, .8f);
            float t = 0;
            while (t < .8f && !dead)
            {
                t += Time.deltaTime;
                var b = col.bounds;
                Vector2 front = new Vector2(direction > 0 ? b.max.x + .05f : b.min.x - .05f, b.min.y + .1f);
                if (!Physics2D.Raycast(front, Vector2.down, .6f, Layers.SolidMask)) break; // no se tira al vacío
                rb.linearVelocity = new Vector2(direction * chargeSpeed, rb.linearVelocity.y);
                yield return null;
            }
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim?.Play("idle", true);
            yield return new WaitForSeconds(.6f);
            cooldown = 1.2f;
            charging = false;
        }

        void Update()
        {
            if (visual) { var s = visual.localScale; s.x = Mathf.Abs(s.x) * (direction > 0 ? 1 : -1); visual.localScale = s; }
            if (!dead && !charging && anim) anim.Play(Time.time < stunUntil ? "idle" : "walk");
        }

        public bool TakeHit(HitInfo hit)
        {
            if (dead) return false;
            hp -= hit.kind == HitKind.Dash ? 99 : hit.damage;
            Fx.Flash(sprite, new Color(1f, .5f, .5f), .08f);
            var p = PlayerController.Instance;
            if (p) direction = p.transform.position.x > transform.position.x ? 1 : -1;
            if (hp > 0)
            {
                stunUntil = Time.time + .35f;
                rb.linearVelocity = new Vector2(-direction * 4f, 3f);
                return true;
            }
            StopAllCoroutines();
            StartCoroutine(Die());
            return true;
        }

        IEnumerator Die()
        {
            dead = true;
            col.enabled = false;
            rb.linearVelocity = new Vector2(-direction * 6f, 8f);
            rb.gravityScale = 3f;
            Sfx.Play("guard_down", .8f);
            Fx.Text(transform.position + Vector3.up * 2f, "¡FUERA DE SERVICIO!", new Color(.6f, .8f, 1f));
            float t = 0;
            while (t < .8f)
            {
                t += Time.deltaTime;
                if (visual) visual.Rotate(0, 0, 540f * Time.deltaTime * -direction);
                if (sprite) sprite.color = new Color(1, 1, 1, 1 - t / .8f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}

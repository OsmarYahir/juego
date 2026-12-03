using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Virus caminante: patrulla su plataforma (gira en bordes y paredes). Al recibir el primer golpe se divide
    /// en dos virus pequeños. Se vence con Pluma Filo o Embestida. Al tocar a Crimson lo daña y lo frena.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class VirusWalker : MonoBehaviour, IHittable
    {
        public bool isSmall;
        public float speed = 2.2f;
        public int direction = -1;
        public AnimPlayer anim;
        public SpriteRenderer sprite;
        public Transform visual;

        Rigidbody2D rb; Collider2D col;
        bool dying; float stunUntil; float hitCooldown;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>(); col = GetComponent<Collider2D>();
            rb.freezeRotation = true;
            if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();
            if (!anim) anim = GetComponentInChildren<AnimPlayer>();
            if (!visual && sprite) visual = sprite.transform;
        }

        void FixedUpdate()
        {
            if (dying) return;
            hitCooldown -= Time.fixedDeltaTime;
            if (Time.time < stunUntil) { rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); return; }

            var b = col.bounds;
            Vector2 front = new Vector2(direction > 0 ? b.max.x + 0.05f : b.min.x - 0.05f, b.min.y + 0.1f);
            bool groundAhead = Physics2D.Raycast(front, Vector2.down, 0.6f, Layers.SolidMask);
            bool wallAhead = Physics2D.Raycast(new Vector2(front.x, b.center.y), Vector2.right * direction, 0.1f, Layers.SolidMask);
            if (!groundAhead || wallAhead) direction = -direction;
            rb.linearVelocity = new Vector2(direction * speed * (isSmall ? 1.5f : 1f), rb.linearVelocity.y);

            // contacto con Crimson
            var p = PlayerController.Instance;
            if (p && hitCooldown <= 0f && p.Col.bounds.Intersects(b))
            {
                if (p.IsDashing) { TakeHit(new HitInfo(2, HitKind.Dash, p.transform.position)); return; }
                if (p.Hurt(1, transform.position, true)) { p.ApplySlow(1.5f); hitCooldown = 0.5f; }
            }
        }

        void Update()
        {
            if (visual) { var s = visual.localScale; s.x = Mathf.Abs(s.x) * (direction > 0 ? -1 : 1); visual.localScale = s; }
            if (!dying && anim) anim.Play(Time.time < stunUntil ? "hurt" : "walk");
        }

        public bool TakeHit(HitInfo hit)
        {
            if (dying) return false;
            if (!isSmall)
            {
                StartCoroutine(SplitRoutine());
                return true;
            }
            StartCoroutine(DieRoutine());
            return true;
        }

        IEnumerator SplitRoutine()
        {
            dying = true;
            rb.linearVelocity = Vector2.zero;
            if (anim) anim.Play("split", true);
            Sfx.Play("virus_split", .8f);
            Fx.Burst(col.bounds.center, new Color(.3f, 1f, .9f), 10);
            Fx.Text(transform.position + Vector3.up * 1.5f, "¡SE DIVIDE!", new Color(.6f, 1f, .6f));
            yield return new WaitForSeconds(0.35f);
            for (int i = -1; i <= 1; i += 2)
            {
                var clone = Instantiate(gameObject, transform.position + Vector3.right * 0.35f * i, Quaternion.identity, transform.parent);
                clone.name = name + "_mini";
                clone.transform.localScale = transform.localScale * 0.62f;
                var v = clone.GetComponent<VirusWalker>();
                v.isSmall = true; v.dying = false; v.direction = i; v.stunUntil = Time.time + 0.25f;
                v.StopAllCoroutines();
                var crb = clone.GetComponent<Rigidbody2D>();
                crb.linearVelocity = new Vector2(i * 4f, 6f);
            }
            Destroy(gameObject);
        }

        IEnumerator DieRoutine()
        {
            dying = true;
            rb.linearVelocity = new Vector2(0, 4f);
            col.enabled = false;
            if (anim) anim.Play("hurt", true);
            Sfx.Play("virus_die", .7f);
            Fx.Burst(transform.position + Vector3.up * .4f, new Color(.3f, 1f, .5f), 12);
            float t = 0;
            while (t < .35f) { t += Time.deltaTime; if (sprite) sprite.color = new Color(1, 1, 1, 1 - t / .35f); yield return null; }
            Destroy(gameObject);
        }
    }
}

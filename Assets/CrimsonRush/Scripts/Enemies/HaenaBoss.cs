using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Jefa del Nivel 2 · Haena, la Hiena Ejecutiva.
    /// Ataques: risa sónica que frena, carpetas-shuriken y corbata-látigo.
    /// Fase 1: desde su escritorio (lanza carpetas). Fase 2 (≤50%): baja al mármol con el látigo.
    /// Punto débil: se detiene al reírse — sólo recibe daño mientras se ríe a carcajadas.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class HaenaBoss : MonoBehaviour, IHittable, IBoss
    {
        [Header("Referencias")]
        public Transform visual;
        public SpriteRenderer sprite;
        public AnimPlayer anim;
        public Collider2D body;
        public Sprite folderSprite;

        [Header("Arena")]
        public float arenaMinX;
        public float arenaMaxX;
        public float floorY = 2f;

        [Header("Stats")]
        public int maxHp = 14;
        public float laughTime = 2.2f;
        public float folderSpeed = 9f;
        public float walkSpeed = 3.2f;
        public float whipRange = 3.2f;
        public float laughRadius = 9f;

        public int Hp { get; private set; }
        public bool Laughing { get; private set; }
        bool Phase2 => Hp <= maxHp / 2;

        Rigidbody2D rb;
        BossArena arena;
        Vector3 deskPos;
        Coroutine brain;
        bool dead, visible = true, onFloor;
        int facing = -1;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            deskPos = transform.position;
            Hp = maxHp;
        }

        void OnEnable() { Bosses.All.Add(this); }
        void OnDisable() { Bosses.All.Remove(this); }
        void Start() { anim?.Play("desk"); Face(-1); }

        // ------------------------------------------------------------- IBoss
        public void StartFight(BossArena a)
        {
            arena = a;
            if (brain != null) StopCoroutine(brain);
            brain = StartCoroutine(Brain());
        }

        public void ResetFight()
        {
            if (dead) return;
            StopAllCoroutines(); brain = null;
            Hp = maxHp; Laughing = false; onFloor = false;
            transform.position = deskPos; rb.linearVelocity = Vector2.zero;
            if (sprite) sprite.color = Color.white;
            anim?.Play("desk", true); Face(-1);
            HUD.Instance?.BossBar(false);
            AudioManager.Instance?.LevelMusic();
            if (arena) arena.ResetArena();
        }

        // ------------------------------------------------------------- IA
        IEnumerator Brain()
        {
            HUD.Instance?.Banner("HAENA · LA HIENA EJECUTIVA",
                "\"¿El campus? Ya está vendido, pajarito. Sólo falta mi firma… ¡JA, JA, JA!\"", 4f);
            HUD.Instance?.BossBar(true, 1f, "HAENA · LA HIENA EJECUTIVA");
            yield return new WaitForSeconds(2f);
            while (!dead)
            {
                if (!Phase2)
                {
                    yield return Volley(3, .25f);
                    yield return Wait(.9f);
                    yield return Volley(2, .3f);
                    yield return Wait(.6f);
                    yield return Laugh();
                    yield return Wait(.8f);
                }
                else
                {
                    if (!onFloor) yield return JumpDown();
                    yield return Approach(2.2f);
                    yield return Whip();
                    yield return Whip();
                    yield return Volley(1, 0f);
                    yield return Laugh();
                    yield return Wait(.5f);
                }
            }
        }

        IEnumerator Wait(float t) { anim?.Play(onFloor ? "idle" : "desk"); yield return new WaitForSeconds(t); }

        IEnumerator Volley(int count, float gap)
        {
            for (int i = 0; i < count && !dead; i++)
            {
                FacePlayer();
                anim?.Play("throw", true);
                yield return new WaitForSeconds(.3f);
                var p = PlayerController.Instance;
                Vector3 from = transform.position + new Vector3(facing * .8f, 1.5f, 0);
                Vector2 dir = p ? ((Vector2)(p.Col.bounds.center - from)).normalized : Vector2.right * facing;
                dir = Quaternion.Euler(0, 0, Random.Range(-8f, 8f)) * dir;
                FolderProjectile.Spawn(folderSprite, from, dir * folderSpeed * (Phase2 ? 1.2f : 1f));
                Sfx.Play("folder", .8f);
                yield return new WaitForSeconds(gap);
            }
        }

        IEnumerator Laugh()
        {
            Laughing = true;
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim?.Play("laugh", true);
            Sfx.Play("laugh", 1f, 0f);
            Fx.Text(transform.position + Vector3.up * 3f, "¡JA, JA, JA!", new Color(1f, .85f, .3f));
            HUD.Instance?.Flash("¡Se está riendo! ¡AHORA es vulnerable!", 1.5f);
            StartCoroutine(SonicWave());
            float t = 0;
            while (t < laughTime && !dead)
            {
                t += Time.deltaTime;
                if (sprite) sprite.color = Color.Lerp(Color.white, new Color(1f, .85f, .4f), Mathf.PingPong(t * 6f, 1f));
                yield return null;
            }
            if (sprite) sprite.color = Color.white;
            Laughing = false;
        }

        /// <summary>Risa sónica: anillo que se expande y frena/empuja a Crimson (no hace daño).</summary>
        IEnumerator SonicWave()
        {
            Vector3 c = transform.position + Vector3.up * 1.6f;
            Fx.Ring(c, new Color(1f, .85f, .3f, .85f), laughRadius / .4375f, 1.2f);
            float t = 0; bool affected = false;
            while (t < 1.2f && !dead)
            {
                t += Time.deltaTime;
                float r = Mathf.Lerp(laughRadius * .3f, laughRadius, t / 1.2f);
                var p = PlayerController.Instance;
                if (!affected && p)
                {
                    float d = Vector2.Distance(p.Col.bounds.center, c);
                    if (Mathf.Abs(d - r) < .8f)
                    {
                        affected = true;
                        if (!p.Meter.RushActive)
                        {
                            p.ApplySlow(2f);
                            Vector2 push = ((Vector2)(p.Col.bounds.center - c)).normalized;
                            p.Body.linearVelocity = new Vector2(push.x * 8f, Mathf.Max(p.Body.linearVelocity.y, 3f));
                            Fx.Text(p.transform.position + Vector3.up * 2.2f, "¡FRENADO!", new Color(1f, .85f, .3f));
                        }
                    }
                }
                yield return null;
            }
        }

        IEnumerator JumpDown()
        {
            HUD.Instance?.Flash("Haena: \"¡Basta de papeleo! Ven aquí, pajarito…\"", 2.5f);
            anim?.Play("walk", true);
            float targetX = Mathf.Clamp((arenaMinX + arenaMaxX) * .5f, arenaMinX + 2f, arenaMaxX - 2f);
            Face(targetX - transform.position.x);
            rb.linearVelocity = new Vector2(Mathf.Sign(targetX - transform.position.x) * 6f, 11f);
            Sfx.Play("jump", .9f, 0f);
            yield return new WaitForSeconds(.4f);
            float t = 0;
            while (t < 2f && transform.position.y > floorY + .2f) { t += Time.deltaTime; yield return null; }
            rb.linearVelocity = Vector2.zero;
            onFloor = true;
            CameraFollow.Instance?.Shake(.25f, .3f);
            Fx.Burst(transform.position, new Color(.9f, .85f, .75f), 16, 6f);
            Sfx.Play("stamp", 1f, 0f);
            yield return new WaitForSeconds(.4f);
        }

        IEnumerator Approach(float maxTime)
        {
            anim?.Play("walk");
            float t = 0;
            while (t < maxTime && !dead)
            {
                var p = PlayerController.Instance; if (!p) yield break;
                float dx = p.transform.position.x - transform.position.x;
                Face(dx);
                if (Mathf.Abs(dx) < whipRange * .85f) break;
                float x = transform.position.x;
                float v = Mathf.Sign(dx) * walkSpeed;
                if ((x < arenaMinX + 1f && v < 0) || (x > arenaMaxX - 1f && v > 0)) v = 0;
                rb.linearVelocity = new Vector2(v, rb.linearVelocity.y);
                t += Time.deltaTime;
                yield return null;
            }
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        IEnumerator Whip()
        {
            FacePlayer();
            anim?.Play("whip", true);
            // aviso
            float t = 0;
            while (t < .35f) { t += Time.deltaTime; if (sprite) sprite.color = Color.Lerp(Color.white, new Color(1f, .5f, .5f), Mathf.PingPong(t * 8f, 1f)); yield return null; }
            if (sprite) sprite.color = Color.white;
            Sfx.Play("whip", 1f);
            t = 0; bool hit = false;
            while (t < .25f)
            {
                t += Time.deltaTime;
                var p = PlayerController.Instance;
                var box = new Bounds(transform.position + new Vector3(facing * whipRange * .5f, 1.2f, 0), new Vector3(whipRange, 1.6f, 1));
                if (!hit && p && box.Intersects(p.Col.bounds)) hit = p.Hurt(1, transform.position, true);
                yield return null;
            }
            yield return new WaitForSeconds(.35f);
        }

        // ------------------------------------------------------------- daño
        public bool TakeHit(HitInfo hit)
        {
            if (dead || !visible) return false;
            if (!Laughing)
            {
                Sfx.Play("blocked", .7f);
                Fx.Text(transform.position + Vector3.up * 3f, "¡Inútil! Espera a que me ría…", new Color(1f, .85f, .4f));
                return true;
            }
            Hp = Mathf.Max(0, Hp - hit.damage);
            Sfx.Play("hit", 1f);
            Fx.Flash(sprite, new Color(1f, .4f, .4f), .08f);
            Fx.Text(transform.position + Vector3.up * 3f, $"-{hit.damage}", new Color(1f, .5f, .3f));
            CameraFollow.Instance?.Shake(.1f, .15f);
            HUD.Instance?.BossBar(true, Hp / (float)maxHp);
            if (Hp <= 0) StartCoroutine(Die());
            return true;
        }

        IEnumerator Die()
        {
            dead = true; Laughing = false;
            if (brain != null) StopCoroutine(brain);
            rb.linearVelocity = Vector2.zero;
            anim?.Play("laugh", true);
            HUD.Instance?.BossBar(true, 0f);
            Sfx.Play("boss_defeat", 1f, 0f);
            for (int i = 0; i < 6; i++)
            {
                Fx.Burst(transform.position + Vector3.up * 1.5f + (Vector3)Random.insideUnitCircle, new Color(1f, .85f, .4f), 14, 8f);
                Fx.Debris(transform.position + Vector3.up * 1.5f, folderSprite, 2, .4f);
                CameraFollow.Instance?.Shake(.15f, .25f);
                yield return new WaitForSeconds(.2f);
            }
            float t = 0;
            while (t < .6f) { t += Time.deltaTime; if (sprite) sprite.color = new Color(1, 1, 1, 1 - t / .6f); yield return null; }
            visible = false;
            if (sprite) sprite.enabled = false;
            if (body) body.enabled = false;
            HUD.Instance?.Banner("¡Haena derrotada!", "Los contratos de venta del campus quedan anulados.");
            yield return new WaitForSeconds(1.8f);
            if (arena) arena.Release();
            GameManager.Instance?.CompleteLevel();
        }

        // ------------------------------------------------------------- util
        void FacePlayer() { var p = PlayerController.Instance; if (p) Face(p.transform.position.x - transform.position.x); }

        void Face(float dx)
        {
            if (Mathf.Abs(dx) < .05f) return;
            facing = dx > 0 ? 1 : -1;
            if (visual) { var s = visual.localScale; s.x = Mathf.Abs(s.x) * facing; visual.localScale = s; }
        }

        void Update()
        {
            if (transform.position.y < floorY - 3f)
            {
                transform.position = new Vector3(Mathf.Clamp(transform.position.x, arenaMinX + 1f, arenaMaxX - 1f), floorY + .1f, 0);
                rb.linearVelocity = Vector2.zero;
            }
        }
    }
}

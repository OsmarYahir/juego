using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Jefe del Nivel 1 · Kenji, el Zorro Ninja.
    /// Ataques: cortes rápidos de katanas dobles, teletransporte por fibra óptica e invocación de clones de sombra Wi-Fi.
    /// Fase 1 (&gt;50% vida): duelo cuerpo a cuerpo. Fase 2: lanza 2 clones, sólo el real hace daño.
    /// Punto débil: queda expuesto exactamente 2 s al reaparecer de su teletransporte (sólo entonces recibe daño).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class KenjiBoss : MonoBehaviour, IHittable, IBoss
    {
        public static readonly List<KenjiBoss> Active = new List<KenjiBoss>();

        [Header("Referencias")]
        public Transform visual;
        public SpriteRenderer sprite;
        public AnimPlayer anim;
        public Collider2D body;

        [Header("Arena")]
        public float arenaMinX;
        public float arenaMaxX;
        public float groundY;

        [Header("Stats")]
        public int maxHp = 12;
        public float exposedTime = 2f;          // "2 segundos exactos"
        public float moveSpeed = 4.5f;
        public float slashRange = 2.4f;
        public float slashWindup = 0.4f;
        public float slashActive = 0.22f;
        public float lungeSpeed = 9f;
        public float teleportHide = 0.55f;

        public int Hp { get; private set; }
        public bool Exposed { get; private set; }
        public bool Phase2 => Hp <= maxHp / 2;

        Rigidbody2D rb;
        BossArena arena;
        Vector3 spawnPos;
        Coroutine brain;
        int facing = -1;
        bool dead;
        readonly List<KenjiClone> clones = new List<KenjiClone>();

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            spawnPos = transform.position;
            Hp = maxHp;
            if (!sprite && visual) sprite = visual.GetComponent<SpriteRenderer>();
            if (!anim && visual) anim = visual.GetComponent<AnimPlayer>();
        }

        void OnEnable() { Active.Add(this); Bosses.All.Add(this); }
        void OnDisable() { Active.Remove(this); Bosses.All.Remove(this); }

        void Start() { anim?.Play("idle"); }

        // ------------------------------------------------------------------ control externo
        public void StartFight(BossArena a)
        {
            arena = a;
            if (brain != null) StopCoroutine(brain);
            brain = StartCoroutine(Brain());
        }

        public void ResetFight()
        {
            if (dead) return;
            if (brain != null) StopCoroutine(brain);
            brain = null;
            StopAllCoroutines();
            KillClones();
            Hp = maxHp; Exposed = false;
            transform.position = spawnPos;
            rb.linearVelocity = Vector2.zero;
            SetVisible(true);
            if (sprite) sprite.color = Color.white;
            anim?.Play("idle", true);
            HUD.Instance?.BossBar(false);
            AudioManager.Instance?.LevelMusic();
            if (arena) arena.ResetArena();
        }

        // ------------------------------------------------------------------ IA
        IEnumerator Brain()
        {
            HUD.Instance?.Banner("KENJI · EL ZORRO NINJA", "Administra la red del campus. ¡Golpéalo cuando quede EXPUESTO al reaparecer!");
            HUD.Instance?.BossBar(true, 1f, "KENJI · EL ZORRO NINJA");
            anim?.Play("stance");
            yield return new WaitForSeconds(1.6f);

            while (!dead)
            {
                if (!Phase2)
                {
                    // Fase 1: duelo cuerpo a cuerpo → combo → teletransporte → expuesto
                    yield return Approach(2.5f);
                    yield return Slash();
                    yield return new WaitForSeconds(0.15f);
                    yield return Slash();
                    yield return Teleport(false);
                    yield return ExposedWindow();
                }
                else
                {
                    // Fase 2: clones de sombra Wi-Fi, sólo el real daña
                    yield return Summon();
                    yield return ExposedWindow();
                    if (dead) break;
                    yield return CloneAssault();
                    KillClones();
                    yield return Teleport(false);
                    yield return ExposedWindow();
                }
            }
        }

        IEnumerator Approach(float maxTime)
        {
            anim?.Play("run");
            float t = 0;
            while (t < maxTime && !dead)
            {
                var p = PlayerController.Instance; if (!p) yield break;
                float dx = p.transform.position.x - transform.position.x;
                Face(dx);
                if (Mathf.Abs(dx) < slashRange * 0.8f) break;
                rb.linearVelocity = new Vector2(Mathf.Sign(dx) * moveSpeed * (Phase2 ? 1.3f : 1f), rb.linearVelocity.y);
                t += Time.deltaTime;
                yield return null;
            }
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        IEnumerator Slash()
        {
            var p = PlayerController.Instance;
            if (p) Face(p.transform.position.x - transform.position.x);
            anim?.Play("windup", true);
            // aviso visual
            float t = 0;
            while (t < slashWindup) { t += Time.deltaTime; if (sprite) sprite.color = Color.Lerp(Color.white, new Color(.5f, 1f, 1f), Mathf.PingPong(t * 8f, 1f)); yield return null; }
            if (sprite) sprite.color = Color.white;
            anim?.Play("slash", true);
            Sfx.Play("slash", .9f);
            t = 0; bool hit = false;
            while (t < slashActive)
            {
                t += Time.deltaTime;
                rb.linearVelocity = new Vector2(facing * lungeSpeed, rb.linearVelocity.y);
                if (!hit && SlashHits(transform.position, facing)) hit = PlayerController.Instance.Hurt(1, transform.position, true);
                yield return null;
            }
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            yield return new WaitForSeconds(0.25f);
        }

        public bool SlashHits(Vector3 from, int dir)
        {
            var p = PlayerController.Instance; if (!p) return false;
            var box = new Bounds(from + new Vector3(dir * slashRange * 0.5f, 1.1f, 0), new Vector3(slashRange, 2.2f, 1));
            return box.Intersects(p.Col.bounds);
        }

        IEnumerator Teleport(bool keepFar)
        {
            anim?.Play("tele", true);
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.3f);
            Sfx.Play("teleport", .8f);
            Fx.Burst(transform.position + Vector3.up, new Color(.2f, .9f, 1f), 18, 7f);
            SetVisible(false);
            yield return new WaitForSeconds(teleportHide);
            transform.position = new Vector3(PickSpot(keepFar), groundY, 0);
            Appear();
        }

        void Appear()
        {
            SetVisible(true);
            anim?.Play("appear", true);
            Sfx.Play("appear", .8f);
            Fx.Ring(transform.position + Vector3.up, new Color(.2f, .9f, 1f), 3f, .3f);
            var p = PlayerController.Instance; if (p) Face(p.transform.position.x - transform.position.x);
        }

        float PickSpot(bool far)
        {
            var p = PlayerController.Instance;
            float px = p ? p.transform.position.x : (arenaMinX + arenaMaxX) * .5f;
            for (int i = 0; i < 12; i++)
            {
                float x = Random.Range(arenaMinX + 1.5f, arenaMaxX - 1.5f);
                float d = Mathf.Abs(x - px);
                // reaparece a una distancia alcanzable en los 2 s de exposición
                if (d > (far ? 5f : 2.5f) && d < (far ? 9f : 6.5f)) return x;
            }
            return px < (arenaMinX + arenaMaxX) * .5f ? arenaMaxX - 3f : arenaMinX + 3f;
        }

        IEnumerator ExposedWindow()
        {
            Exposed = true;
            anim?.Play("exposed", true);
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            Sfx.Play("exposed", .8f, 0f);
            Fx.Text(transform.position + Vector3.up * 2.8f, "¡EXPUESTO!", new Color(1f, .85f, .3f));
            Fx.Ring(transform.position + Vector3.up, new Color(1f, .85f, .3f, .9f), 3.5f, .4f);
            float t = 0;
            while (t < exposedTime && !dead)
            {
                t += Time.deltaTime;
                if (sprite) sprite.color = Color.Lerp(Color.white, new Color(1f, .85f, .4f), Mathf.PingPong(t * 6f, 1f));
                yield return null;
            }
            Exposed = false;
            if (sprite) sprite.color = Color.white;
        }

        IEnumerator Summon()
        {
            anim?.Play("summon", true);
            HUD.Instance?.Flash("¡Clones de sombra Wi-Fi! Sólo el real hace daño");
            Sfx.Play("clones", .9f, 0f);
            yield return new WaitForSeconds(0.6f);
            Fx.Burst(transform.position + Vector3.up, new Color(.2f, .9f, 1f), 18, 7f);
            SetVisible(false);
            KillClones();
            yield return new WaitForSeconds(teleportHide);
            // tres puntos distintos: uno para el real, dos para los clones
            var spots = new List<float>();
            for (int i = 0; i < 3; i++)
            {
                float x = PickSpot(false);
                for (int k = 0; k < 8 && spots.Exists(s => Mathf.Abs(s - x) < 2.5f); k++) x = Random.Range(arenaMinX + 1.5f, arenaMaxX - 1.5f);
                spots.Add(x);
            }
            for (int i = 1; i < 3; i++) clones.Add(KenjiClone.Spawn(this, new Vector3(spots[i], groundY, 0)));
            transform.position = new Vector3(spots[0], groundY, 0);
            Appear();
        }

        IEnumerator CloneAssault()
        {
            foreach (var c in clones) if (c) c.Attack();
            yield return Approach(1.2f);
            yield return Slash();
        }

        void KillClones()
        {
            foreach (var c in clones) if (c) c.Dissolve();
            clones.Clear();
        }

        // ------------------------------------------------------------------ daño
        public bool TakeHit(HitInfo hit)
        {
            if (dead || !visualOn) return false;
            if (!Exposed)
            {
                Sfx.Play("blocked", .7f);
                Fx.Text(transform.position + Vector3.up * 2.5f, "¡BLOQUEADO!", new Color(.5f, 1f, 1f));
                Fx.Burst(transform.position + Vector3.up * 1.2f, new Color(.5f, 1f, 1f), 6, 4f);
                return true;
            }
            Hp = Mathf.Max(0, Hp - hit.damage);
            Sfx.Play("hit", 1f);
            Fx.Flash(sprite, new Color(1f, .4f, .4f), .08f);
            Fx.Text(transform.position + Vector3.up * 2.5f, hit.damage > 1 ? $"-{hit.damage}!" : "-1", new Color(1f, .5f, .3f));
            CameraFollow.Instance?.Shake(.1f, .15f);
            HUD.Instance?.BossBar(true, Hp / (float)maxHp);
            bool enteredPhase2 = Hp <= maxHp / 2 && Hp + hit.damage > maxHp / 2;
            if (Hp <= 0) { StartCoroutine(Die()); return true; }
            if (enteredPhase2) HUD.Instance?.Flash("Kenji: \"Ahora verás la red de verdad…\"");
            return true;
        }

        IEnumerator Die()
        {
            dead = true;
            Exposed = false;
            if (brain != null) StopCoroutine(brain);
            KillClones();
            rb.linearVelocity = Vector2.zero;
            anim?.Play("exposed", true);
            HUD.Instance?.BossBar(true, 0f);
            Sfx.Play("boss_defeat", 1f, 0f);
            for (int i = 0; i < 6; i++)
            {
                Fx.Burst(transform.position + Vector3.up + (Vector3)Random.insideUnitCircle, new Color(.2f, .9f, 1f), 14, 8f);
                CameraFollow.Instance?.Shake(.15f, .25f);
                yield return new WaitForSeconds(.2f);
            }
            anim?.Play("tele", true);
            yield return new WaitForSeconds(.3f);
            SetVisible(false);
            HUD.Instance?.Banner("¡Kenji derrotado!", "La red del campus vuelve a estar en línea.");
            yield return new WaitForSeconds(1.8f);
            if (arena) arena.Release();
            GameManager.Instance?.CompleteLevel();
        }

        // ------------------------------------------------------------------ util
        bool visualOn = true;
        void SetVisible(bool on)
        {
            visualOn = on;
            if (sprite) sprite.enabled = on;
            if (body) body.enabled = on;
            rb.simulated = on;
        }

        void Face(float dx)
        {
            if (Mathf.Abs(dx) < 0.05f) return;
            facing = dx > 0 ? 1 : -1;
            if (visual) { var s = visual.localScale; s.x = Mathf.Abs(s.x) * facing; visual.localScale = s; }
        }

        void Update()
        {
            // red de seguridad: si algo falla con el suelo, nunca se pierde fuera del mapa
            if (transform.position.y < groundY - 3f)
            {
                transform.position = new Vector3(Mathf.Clamp(transform.position.x, arenaMinX + 1f, arenaMaxX - 1f), groundY + .1f, 0);
                rb.linearVelocity = Vector2.zero;
            }
            if (!dead && anim && visualOn && rb.linearVelocity.sqrMagnitude < 0.01f && !Exposed && brain == null) anim.Play("idle");
        }
    }
}

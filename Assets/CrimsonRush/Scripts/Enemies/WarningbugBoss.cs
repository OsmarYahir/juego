using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Jefa del Nivel 3 · Warningbug, el Escarabajo Bombardero.
    /// Ataques: cañón de ácido hirviente y bombas de humo.
    /// Fase 1: dispara desde el suelo. Fase 2 (≤50%): vuela y bombardea.
    /// Punto débil: tras 3 disparos (o 3 tandas de bombas) se SOBRECALIENTA y se enfría: recibe DAÑO DOBLE.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class WarningbugBoss : MonoBehaviour, IHittable, IBoss
    {
        [Header("Referencias")]
        public Transform visual;
        public SpriteRenderer sprite;
        public AnimPlayer anim;
        public Collider2D body;
        public Sprite acidSprite, bombSprite, smokeSprite;

        [Header("Arena")]
        public float arenaMinX, arenaMaxX;
        public float floorY = 2f;
        public float flyY = 7.2f;

        [Header("Stats")]
        public int maxHp = 20;
        public float overheatTime = 2.6f;
        public float acidSpeed = 11f;

        public int Hp { get; private set; }
        public bool Overheated { get; private set; }
        bool Phase2 => Hp <= maxHp / 2;

        Rigidbody2D rb;
        BossArena arena;
        Vector3 spawn;
        Coroutine brain;
        bool dead, flying;
        int facing = -1;

        void Awake() { rb = GetComponent<Rigidbody2D>(); rb.freezeRotation = true; spawn = transform.position; Hp = maxHp; }
        void OnEnable() { Bosses.All.Add(this); }
        void OnDisable() { Bosses.All.Remove(this); }
        void Start() { anim?.Play("idle"); Face(-1); }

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
            Hp = maxHp; Overheated = false; SetFlying(false);
            transform.position = spawn; rb.linearVelocity = Vector2.zero;
            if (sprite) sprite.color = Color.white;
            anim?.Play("idle", true); Face(-1);
            HUD.Instance?.BossBar(false);
            AudioManager.Instance?.LevelMusic();
            if (arena) arena.ResetArena();
        }

        // ------------------------------------------------------------- IA
        IEnumerator Brain()
        {
            HUD.Instance?.Banner("WARNINGBUG · EL ESCARABAJO BOMBARDERO",
                "Experimento fallido del laboratorio. No piensa: sólo dispara. ¡Espera a que se sobrecaliente!", 4f);
            HUD.Instance?.BossBar(true, 1f, "WARNINGBUG · EL ESCARABAJO BOMBARDERO");
            yield return new WaitForSeconds(2f);
            while (!dead)
            {
                if (!Phase2)
                {
                    yield return Reposition();
                    for (int i = 0; i < 3 && !dead; i++) yield return ShootAcid();
                    yield return Overheat();
                }
                else
                {
                    if (!flying) yield return TakeOff();
                    for (int i = 0; i < 3 && !dead; i++) yield return BombRun();
                    yield return Land();
                    yield return Overheat();
                }
            }
        }

        IEnumerator Reposition()
        {
            var p = PlayerController.Instance;
            float px = p ? p.transform.position.x : (arenaMinX + arenaMaxX) * .5f;
            // se coloca en el lado contrario de la arena respecto a Crimson
            float target = px < (arenaMinX + arenaMaxX) * .5f ? arenaMaxX - 2.5f : arenaMinX + 2.5f;
            anim?.Play("idle");
            Face(target - transform.position.x);
            rb.linearVelocity = new Vector2(Mathf.Sign(target - transform.position.x) * 5f, 9f);   // salto con las alas
            Sfx.Play("wings", .8f);
            float t = 0;
            while (t < 1.2f && Mathf.Abs(transform.position.x - target) > .4f) { t += Time.deltaTime; yield return null; }
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            yield return new WaitForSeconds(.4f);
        }

        IEnumerator ShootAcid()
        {
            FacePlayer();
            anim?.Play("aim", true);
            float t = 0;
            while (t < .45f) { t += Time.deltaTime; if (sprite) sprite.color = Color.Lerp(Color.white, new Color(.7f, 1f, .5f), Mathf.PingPong(t * 8f, 1f)); yield return null; }
            if (sprite) sprite.color = Color.white;
            anim?.Play("shoot", true);
            var p = PlayerController.Instance;
            Vector3 muzzle = transform.position + new Vector3(facing * 1.3f, 1.1f, 0);
            Vector2 target = p ? (Vector2)p.Col.bounds.center : (Vector2)muzzle + Vector2.right * facing * 6f;
            // tiro parabólico que llega al jugador
            float g = 14f, dx = target.x - muzzle.x, time = Mathf.Clamp(Mathf.Abs(dx) / acidSpeed, .35f, 1.1f);
            float vx = dx / time, vy = (target.y - muzzle.y + .5f * g * time * time) / time;
            AcidProjectile.Spawn(AcidProjectile.Kind.Acid, acidSprite, smokeSprite, muzzle, new Vector2(vx, vy), g);
            if (Phase2) AcidProjectile.Spawn(AcidProjectile.Kind.Acid, acidSprite, smokeSprite, muzzle, new Vector2(vx * .7f, vy * 1.15f), g);
            Sfx.Play("acid_shot", 1f);
            CameraFollow.Instance?.Shake(.08f, .1f);
            yield return new WaitForSeconds(.55f);
        }

        IEnumerator Overheat()
        {
            Overheated = true;
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim?.Play("cool", true);
            Sfx.Play("overheat", 1f, 0f);
            Fx.Text(transform.position + Vector3.up * 3.2f, "¡SOBRECALENTADA! DAÑO x2", new Color(1f, .8f, .2f));
            HUD.Instance?.Flash("¡Se sobrecalentó! Ahora recibe DAÑO DOBLE", 1.6f);
            float t = 0, smoke = 0;
            while (t < overheatTime && !dead)
            {
                t += Time.deltaTime; smoke -= Time.deltaTime;
                if (smoke <= 0f) { smoke = .15f; Fx.Burst(transform.position + Vector3.up * 2.4f, new Color(.6f, .6f, .55f, .7f), 2, 2f); }
                if (sprite) sprite.color = Color.Lerp(Color.white, new Color(1f, .6f, .3f), Mathf.PingPong(t * 5f, 1f));
                yield return null;
            }
            if (sprite) sprite.color = Color.white;
            Overheated = false;
        }

        IEnumerator TakeOff()
        {
            HUD.Instance?.Flash("Warningbug: \"¡BZZZ! ¡BOMBAS!\"", 2f);
            SetFlying(true);
            anim?.Play("fly", true);
            Sfx.Play("wings", 1f, 0f);
            Vector3 from = transform.position, to = new Vector3(transform.position.x, flyY, 0);
            for (float t = 0; t < .8f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, t / .8f); yield return null; }
        }

        IEnumerator BombRun()
        {
            var p = PlayerController.Instance;
            float targetX = Mathf.Clamp(p ? p.transform.position.x : transform.position.x, arenaMinX + 2f, arenaMaxX - 2f);
            Face(targetX - transform.position.x);
            anim?.Play("fly");
            while (Mathf.Abs(transform.position.x - targetX) > .3f && !dead)
            {
                float x = Mathf.MoveTowards(transform.position.x, targetX, 7f * Time.deltaTime);
                transform.position = new Vector3(x, flyY + Mathf.Sin(Time.time * 6f) * .15f, 0);
                yield return null;
            }
            anim?.Play("drop", true);
            for (int i = -1; i <= 1; i++)
            {
                AcidProjectile.Spawn(AcidProjectile.Kind.Bomb, bombSprite, smokeSprite, transform.position + Vector3.up * .3f, new Vector2(i * 3f, 2f), 18f);
                Sfx.Play("bomb_drop", .8f);
                yield return new WaitForSeconds(.12f);
            }
            yield return new WaitForSeconds(.7f);
        }

        IEnumerator Land()
        {
            anim?.Play("fly");
            Vector3 from = transform.position, to = new Vector3(Mathf.Clamp(transform.position.x, arenaMinX + 2f, arenaMaxX - 2f), floorY, 0);
            for (float t = 0; t < .6f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, t / .6f); yield return null; }
            transform.position = to;
            SetFlying(false);
            CameraFollow.Instance?.Shake(.2f, .25f);
            Fx.Burst(transform.position, new Color(.7f, .8f, .6f), 14, 5f);
            Sfx.Play("stamp", 1f, 0f);
        }

        void SetFlying(bool on)
        {
            flying = on;
            rb.bodyType = on ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
            rb.linearVelocity = Vector2.zero;
        }

        // ------------------------------------------------------------- daño
        public bool TakeHit(HitInfo hit)
        {
            if (dead) return false;
            int dmg = hit.damage * (Overheated ? 2 : 1);
            Hp = Mathf.Max(0, Hp - dmg);
            Sfx.Play("hit", 1f);
            Fx.Flash(sprite, new Color(1f, .4f, .4f), .08f);
            Fx.Text(transform.position + Vector3.up * 3f, Overheated ? $"-{dmg} ¡x2!" : $"-{dmg}", Overheated ? new Color(1f, .8f, .2f) : new Color(1f, .5f, .3f));
            CameraFollow.Instance?.Shake(.1f, .15f);
            HUD.Instance?.BossBar(true, Hp / (float)maxHp);
            if (Hp <= 0) StartCoroutine(Die());
            return true;
        }

        IEnumerator Die()
        {
            dead = true; Overheated = false;
            if (brain != null) StopCoroutine(brain);
            if (flying) { SetFlying(false); rb.gravityScale = 3f; }
            anim?.Play("cool", true);
            HUD.Instance?.BossBar(true, 0f);
            Sfx.Play("boss_defeat", 1f, 0f);
            for (int i = 0; i < 6; i++)
            {
                Fx.Burst(transform.position + Vector3.up * 1.5f + (Vector3)Random.insideUnitCircle, new Color(.6f, 1f, .2f), 14, 8f);
                CameraFollow.Instance?.Shake(.15f, .25f);
                yield return new WaitForSeconds(.2f);
            }
            float t = 0;
            while (t < .6f) { t += Time.deltaTime; if (sprite) sprite.color = new Color(1, 1, 1, 1 - t / .6f); yield return null; }
            if (sprite) sprite.enabled = false;
            if (body) body.enabled = false;
            HUD.Instance?.Banner("¡Warningbug derrotada!", "La fuga de gas está controlada. Obtienes la credencial de Rectoría.");
            GameManager.Instance?.GiveCredential();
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
            // los dibujos de la Warningbug miran a la derecha
            if (visual) { var s = visual.localScale; s.x = Mathf.Abs(s.x) * facing; visual.localScale = s; }
        }

        void Update()
        {
            if (!flying && transform.position.y < floorY - 3f)
            {
                transform.position = new Vector3(Mathf.Clamp(transform.position.x, arenaMinX + 1f, arenaMaxX - 1f), floorY + .1f, 0);
                rb.linearVelocity = Vector2.zero;
            }
        }
    }
}

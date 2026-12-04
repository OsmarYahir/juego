using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// JEFA FINAL · Nivel 4 · La Rectora Vipera (serpiente).
    /// Ataques: SACOS DE DINERO, LLUVIA DE MONEDAS y MORDIDA VENENOSA (escupe veneno que deja charcos).
    /// Fase 1 · Salón: pelea en su salón.
    /// Fase 2 · Escapa por la torre (≤ 2/3 de vida): abre una trampilla y sube por la torre; persíguela hacia arriba
    ///          mientras te lanza sacos, veneno y drones de prensa.
    /// Fase 3 · Carrera final (≤ 1/3): derrumba la torre y huye por la azotea; el derrumbe te persigue.
    /// PUNTO DÉBIL: un escudo de becas la protege. Sólo sus SACOS devueltos con la EMBESTIDA la dañan
    /// (y la dejan MAREADA unos segundos: ahí también le entran patadas y plumas).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ViperaBoss : MonoBehaviour, IHittable, IBoss
    {
        public static ViperaBoss Instance { get; private set; }

        [Header("Referencias")]
        public Transform visual;
        public SpriteRenderer sprite;
        public AnimPlayer anim;
        public CapsuleCollider2D body;
        public Sprite sackSprite, coinSprite, venomSprite, puddleSprite;
        public AudioClip finalMusic;

        [Header("Fase 1 · Salón")]
        public float arenaMinX, arenaMaxX, floorY, arenaCeilY;

        [Header("Fase 2 · Torre")]
        [Tooltip("Se desactiva al empezar la fase 2 (techo del salón que da a la torre).")]
        public GameObject trapdoor;
        [Tooltip("Repisas por las que sube, de abajo hacia arriba. La última es la cima (azotea).")]
        public Vector2[] perches = new Vector2[0];
        public Vector2 checkpoint2;

        [Header("Fase 3 · Carrera final")]
        public Vector2 roofEnd;
        public float roofCeilY;
        public Vector2 checkpoint3;
        public TowerCollapse collapse;
        [Tooltip("Barreras que se abren al vencerla (camino a la tirolesa de escape).")]
        public GameObject[] barriers = new GameObject[0];

        [Header("Drones de prensa que invoca")]
        public GameObject dronePrefab;

        [Header("Stats")]
        public int maxHp = 30;
        public int sackDamage = 3;
        public float[] dizzyTime = { 2.2f, 1.9f, 1.7f };

        public int Hp { get; private set; }
        public int Phase { get; private set; } = 1;
        public bool Dizzy { get; private set; }
        public bool Defeated { get; private set; }
        public bool CanBeHitBySack => !Defeated && !transitioning && visible;
        public Vector3 Center => body ? (Vector3)body.bounds.center : transform.position + Vector3.up;

        Rigidbody2D rb;
        BossArena arena;
        Vector3 spawn;
        Coroutine brain;
        bool transitioning, visible = true, contactHurts, started;
        int facing = -1, perchIdx;
        float nextShieldMsg;
        Vector2 standSize, standOffset;
        readonly List<GameObject> summoned = new List<GameObject>();

        int PhaseFloor => Phase == 1 ? maxHp * 2 / 3 : Phase == 2 ? maxHp / 3 : 0;

        void Awake()
        {
            Instance = this;
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
            spawn = transform.position;
            Hp = maxHp;
            if (body) { standSize = body.size; standOffset = body.offset; }
        }

        void OnEnable() { Bosses.All.Add(this); }
        void OnDisable() { Bosses.All.Remove(this); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Start() { anim?.Play("idle"); Face(-1); if (dronePrefab) dronePrefab.SetActive(false); }

        // ================================================================= IBoss
        public void StartFight(BossArena a)
        {
            arena = a;
            started = true;
            Restart(Phase1Intro());
        }

        public void ResetFight()
        {
            if (!started) return;
            StopAllCoroutines(); brain = null;
            ClearProjectiles();
            Dizzy = false; transitioning = false; contactHurts = false;
            SetLow(false);
            if (sprite) sprite.color = Color.white;

            if (Defeated)
            {
                // murió escapando: el derrumbe vuelve a empezar detrás de ella
                if (collapse) { collapse.ResetCollapse(); StartCoroutine(DelayedEscape()); }
                return;
            }
            if (Phase == 1)
            {
                Hp = maxHp; started = false;
                transform.position = spawn; anim?.Play("idle", true); Face(-1);
                HUD.Instance?.BossBar(false);
                AudioManager.Instance?.LevelMusic();
                if (arena) arena.ResetArena();
                return;
            }
            if (Phase == 2)
            {
                Hp = maxHp * 2 / 3; perchIdx = 0;
                transform.position = perches.Length > 0 ? (Vector3)perches[0] : spawn;
                HUD.Instance?.BossBar(true, Hp / (float)maxHp);
                Restart(Delay(1.2f, Phase2Loop()));
                return;
            }
            // fase 3
            Hp = maxHp / 3;
            perchIdx = Mathf.Max(0, perches.Length - 1);
            transform.position = perches.Length > 0 ? (Vector3)perches[perches.Length - 1] : spawn;
            HUD.Instance?.BossBar(true, Hp / (float)maxHp);
            if (collapse) collapse.ResetCollapse();
            Restart(Delay(1.2f, Phase3Start(false)));
        }

        IEnumerator DelayedEscape()
        {
            yield return new WaitForSeconds(1f);
            collapse.Begin(); collapse.mode = TowerCollapse.Mode.Escape;
        }

        IEnumerator Delay(float t, IEnumerator next) { yield return new WaitForSeconds(t); yield return next; }

        void Restart(IEnumerator routine)
        {
            if (brain != null) StopCoroutine(brain);
            contactHurts = false; SetLow(false);
            brain = StartCoroutine(routine);
        }

        // ================================================================= FASE 1 · SALÓN
        IEnumerator Phase1Intro()
        {
            Phase = 1;
            HUD.Instance?.BossBar(true, 1f, "LA RECTORA VIPERA");
            HUD.Instance?.Banner("LA RECTORA VIPERA",
                "\"¿Un estudiante en MI torre? En este campus todo tiene precio, pajarito.\"", 3f);
            anim?.Play("idle", true);
            yield return new WaitForSeconds(2.2f);
            HUD.Instance?.Flash("Crimson: \"La universidad no se vende.\"", 1.8f);
            yield return new WaitForSeconds(1.6f);
            HUD.Instance?.Flash("Vipera: \"Todo se vende. Empezando por ti.\"", 1.8f);
            Sfx.Play("hiss", 1f, 0f);
            yield return new WaitForSeconds(.8f);
            yield return Phase1Loop();
        }

        IEnumerator Phase1Loop()
        {
            while (true)
            {
                yield return Reposition(arenaMinX + 2.5f, arenaMaxX - 2.5f);
                yield return ThrowSacks(2, 3.2f);
                yield return Wait(.5f);
                yield return VenomBite(arenaMinX + 1.5f, arenaMaxX - 1.5f);
                yield return Wait(.4f);
                yield return CoinRain(2, (arenaMinX + arenaMaxX) * .5f, (arenaMaxX - arenaMinX) * .5f - .5f, arenaCeilY, 3f);
                yield return Wait(.5f);
            }
        }

        // ================================================================= FASE 2 · ESCAPA POR LA TORRE
        IEnumerator Phase2Start()
        {
            transitioning = true;
            SnapToGround();
            Phase = 2;
            ClearProjectiles();
            HUD.Instance?.Banner("FASE 2 · ¡ESCAPA POR LA TORRE!", "Vipera: \"¡Basta! Seguridad… ¡a la torre!\"", 3f);
            Sfx.Play("hiss", 1f, 0f);
            ScreenFlash.Pulse(new Color(.6f, 1f, .4f), .35f, .4f);
            // repta hasta el pie de la torre
            Vector2 first = perches.Length > 0 ? perches[0] : (Vector2)transform.position;
            yield return SlitherTo(first.x, 9f);
            if (trapdoor && trapdoor.activeSelf)
            {
                Fx.Debris(trapdoor.transform.position, coinSprite, 6, .3f);
                Fx.Burst(trapdoor.transform.position, new Color(.7f, .4f, .4f), 18, 7f);
                Sfx.Play("break", 1f, 0f);
                CameraFollow.Instance?.Shake(.35f, .3f);
                trapdoor.SetActive(false);
            }
            if (arena) CameraFollow.Instance?.Unlock();
            GameManager.Instance?.SetCheckpoint(checkpoint2);
            perchIdx = 0;
            yield return MoveTo(first, .5f);
            SummonDrone();
            transitioning = false;
            yield return Phase2Loop();
        }

        IEnumerator Phase2Loop()
        {
            Phase = 2;
            int top = perches.Length - 1;
            float lastDrone = Time.time;
            while (true)
            {
                if (perchIdx < top)
                {
                    // ataca desde la repisa hasta que Crimson se acerca; entonces sube a la siguiente
                    if (PlayerClose(perches[perchIdx]))
                    {
                        perchIdx++;
                        HUD.Instance?.Flash(perchIdx == top ? "Vipera: \"¡A la azotea!\"" : "Vipera sube por la torre…", 1.4f);
                        yield return MoveTo(perches[perchIdx], .7f);
                        continue;
                    }
                    yield return ThrowSacks(1, 2.6f);
                    if (PlayerClose(perches[perchIdx])) continue;
                    yield return Wait(.35f);
                    yield return SpitAtPlayer(3);
                    if (Time.time - lastDrone > 7f && PressDrone.Alive < 2) { SummonDrone(); lastDrone = Time.time; }
                    yield return Wait(.5f);
                }
                else
                {
                    // en la cima: pelea en la azotea
                    Vector2 c = perches[top];
                    yield return ThrowSacks(2, 2.8f);
                    yield return Wait(.4f);
                    yield return VenomBite(c.x - 1f, c.x + 9f);
                    yield return Wait(.3f);
                    yield return CoinRain(2, c.x + 4f, 6f, roofCeilY, 2.6f);
                    if (Time.time - lastDrone > 9f && PressDrone.Alive < 2) { SummonDrone(); lastDrone = Time.time; }
                    yield return Reposition(c.x, c.x + 8f);
                }
            }
        }

        bool PlayerClose(Vector2 perch)
        {
            var p = PlayerController.Instance; if (!p) return false;
            Vector2 d = (Vector2)p.transform.position - perch;
            return d.y > -2.2f && Mathf.Abs(d.x) < 7f;
        }

        // ================================================================= FASE 3 · CARRERA FINAL
        IEnumerator Phase3Start(bool intro = true)
        {
            transitioning = true;
            SnapToGround();
            Phase = 3;
            ClearProjectiles();
            // si no llegó a la cima, sube primero y espera a Crimson en la azotea
            int top = perches.Length - 1;
            if (top >= 0 && perchIdx < top)
            {
                HUD.Instance?.Flash("Vipera: \"¡No me alcanzarás!\"", 1.6f);
                for (; perchIdx < top; ) { perchIdx++; yield return MoveTo(perches[perchIdx], .45f); }
            }
            // el derrumbe sólo empieza cuando Crimson ya está en la azotea
            anim?.Play("idle");
            var pl = PlayerController.Instance;
            bool told = false;
            while (top >= 0 && pl && pl.transform.position.y < perches[top].y - 1.5f)
            {
                if (!told) { told = true; HUD.Instance?.Flash("¡Sube a la azotea!", 1.6f); }
                FacePlayer(); yield return null;
            }
            if (intro)
            {
                HUD.Instance?.Banner("FASE 3 · ¡CARRERA FINAL!",
                    "Vipera: \"¡Si la universidad no es mía, no será de nadie!\"", 3.2f);
                anim?.Play("rain", true);
                Sfx.Play("hiss", 1f, 0f);
                yield return new WaitForSeconds(.9f);
            }
            ScreenFlash.Pulse(new Color(1f, .3f, .2f), .45f, .5f);
            Sfx.Play("collapse", 1f, 0f);
            CameraFollow.Instance?.Shake(.3f, .1f);
            if (finalMusic) AudioManager.Instance?.PlayMusic(finalMusic, .5f);
            GameManager.Instance?.SetCheckpoint(checkpoint3);
            if (collapse) { collapse.holdX = roofEnd.x - 18f; collapse.Begin(); }
            HUD.Instance?.Flash("¡La torre se derrumba! ¡Alcanza a Vipera y devuélvele los sacos!", 2.6f);
            transitioning = false;
            yield return Phase3Loop();
        }

        IEnumerator Phase3Loop()
        {
            Phase = 3;
            float nextThrow = Time.time + 1.5f; int throws = 0;
            // 1) huye por la azotea manteniéndose por delante de Crimson
            while (transform.position.x < roofEnd.x - .1f)
            {
                var p = PlayerController.Instance;
                float px = p ? p.transform.position.x : transform.position.x;
                float target = Mathf.Clamp(Mathf.Max(px + 9f, transform.position.x), transform.position.x, roofEnd.x);
                float speed = Mathf.Clamp((target - transform.position.x) * 2f, 0f, 10f);
                anim?.Play(speed > .5f ? "slither" : "idle");
                SetLow(speed > .5f); contactHurts = speed > .5f;
                Face(1);
                transform.position = new Vector3(Mathf.MoveTowards(transform.position.x, target, speed * Time.deltaTime), roofEnd.y, 0);
                if (Time.time >= nextThrow)
                {
                    SetLow(false); contactHurts = false;
                    throws++;
                    if (throws % 3 == 0) yield return CoinRain(1, px, 4.5f, roofCeilY, 2.4f);
                    else yield return ThrowSacks(1, 2.2f);
                    nextThrow = Time.time + 2f;
                }
                yield return null;
            }
            SetLow(false); contactHurts = false;
            // 2) acorralada al final de la azotea
            if (collapse) collapse.mode = TowerCollapse.Mode.Corner;   // el derrumbe se detiene: pelea tranquila
            HUD.Instance?.Flash("Vipera: \"¡Aléjate! ¡Es MI dinero!\"", 1.6f);
            while (true)
            {
                yield return ThrowSacks(2, 2.3f);
                yield return Wait(.3f);
                yield return VenomBite(roofEnd.x - 8f, roofEnd.x);
                yield return Wait(.2f);
                var p = PlayerController.Instance;
                yield return CoinRain(1, p ? p.transform.position.x : roofEnd.x - 4f, 4f, roofCeilY, 2.4f);
                yield return SlitherTo(roofEnd.x, 8f);
            }
        }

        // ================================================================= ATAQUES
        IEnumerator Wait(float t) { anim?.Play("idle"); yield return new WaitForSeconds(t); }

        IEnumerator Reposition(float minX, float maxX)
        {
            var p = PlayerController.Instance;
            float px = p ? p.transform.position.x : (minX + maxX) * .5f;
            float target = px < (minX + maxX) * .5f ? maxX : minX;
            if (Mathf.Abs(target - transform.position.x) > 1f) yield return SlitherTo(target, 8f);
        }

        /// <summary>Repta por el suelo (cuerpo bajo: tocarla daña).</summary>
        IEnumerator SlitherTo(float x, float speed)
        {
            anim?.Play("slither", true);
            Sfx.Play("slither", .7f);
            Face(x - transform.position.x);
            SetLow(true); contactHurts = true;
            while (Mathf.Abs(transform.position.x - x) > .05f)
            {
                transform.position = new Vector3(Mathf.MoveTowards(transform.position.x, x, speed * Time.deltaTime), transform.position.y, 0);
                yield return null;
            }
            SetLow(false); contactHurts = false;
            anim?.Play("idle");
        }

        /// <summary>Se desliza hasta una posición (subir por la torre).</summary>
        IEnumerator MoveTo(Vector2 to, float time)
        {
            anim?.Play("slither", true);
            Sfx.Play("slither", .8f);
            Face(to.x - transform.position.x);
            Vector3 from = transform.position;
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                Vector3 p = Vector3.Lerp(from, to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 1.2f;
                transform.position = p;
                if (Random.value < .3f) Fx.Burst(transform.position, new Color(.4f, .8f, .3f, .6f), 1, 2f);
                yield return null;
            }
            transform.position = to;
            anim?.Play("idle");
            FacePlayer();
        }

        IEnumerator ThrowSacks(int n, float restTime)
        {
            for (int i = 0; i < n; i++)
            {
                FacePlayer();
                anim?.Play("throw", true);
                float t = 0;
                while (t < .35f) { t += Time.deltaTime; if (sprite) sprite.color = Color.Lerp(Color.white, new Color(1f, .9f, .4f), Mathf.PingPong(t * 8f, 1f)); yield return null; }
                if (sprite) sprite.color = Color.white;
                var p = PlayerController.Instance;
                Vector3 hand = transform.position + new Vector3(facing * 1.1f, 1.9f, 0);
                Vector2 target = p ? (Vector2)p.transform.position + new Vector2(Random.Range(-1.2f, 1.2f) + (p.Body.linearVelocity.x * .25f), .4f)
                                   : (Vector2)hand + Vector2.right * facing * 5f;
                const float g = 18f;
                float dx = target.x - hand.x, dy = target.y - hand.y;
                float time = Mathf.Clamp(Mathf.Abs(dx) / 8f + Mathf.Max(0f, -dy) * .04f, .75f, 1.4f);
                Vector2 v = new Vector2(dx / time, (dy + .5f * g * time * time) / time);
                MoneySack.Spawn(this, sackSprite, coinSprite, hand, v, restTime);
                Sfx.Play("sack_throw", .9f);
                yield return new WaitForSeconds(.4f);
            }
            anim?.Play("idle");
        }

        IEnumerator CoinRain(int waves, float cx, float halfW, float ceilY, float gap)
        {
            anim?.Play("rain", true);
            Sfx.Play("coin_rain", 1f, 0f);
            Fx.Text(transform.position + Vector3.up * 3f, "¡LLUVIA DE MONEDAS!", new Color(1f, .85f, .3f));
            for (int w = 0; w < waves; w++)
            {
                float min = cx - halfW, max = cx + halfW;
                float g0 = Random.Range(min + 1f, max - 1f - gap);
                var xs = new List<float>();
                for (float x = min; x <= max; x += 1.05f) if (x < g0 || x > g0 + gap) xs.Add(x + Random.Range(-.15f, .15f));
                // aviso: destellos en el techo donde van a caer
                for (float t = 0; t < .6f; t += .12f)
                {
                    foreach (var x in xs) Fx.Burst(new Vector3(x, ceilY - .3f, 0), new Color(1f, .9f, .4f, .8f), 1, 1f);
                    yield return new WaitForSeconds(.12f);
                }
                foreach (var x in xs)
                    CoinProjectile.Spawn(coinSprite, new Vector3(x, ceilY - .4f, 0), new Vector2(0, -2f), 20f, .5f);
                Sfx.Play("coin", .8f);
                yield return new WaitForSeconds(.85f);
            }
            anim?.Play("idle");
        }

        /// <summary>Mordida venenosa: sisea, se lanza hacia Crimson con las fauces abiertas y escupe veneno.</summary>
        IEnumerator VenomBite(float minX, float maxX)
        {
            FacePlayer();
            anim?.Play("bite", true);
            Sfx.Play("hiss", .9f);
            float t = 0;
            while (t < .5f) { t += Time.deltaTime; if (sprite) sprite.color = Color.Lerp(Color.white, new Color(.5f, 1f, .4f), Mathf.PingPong(t * 10f, 1f)); yield return null; }
            if (sprite) sprite.color = Color.white;
            var p = PlayerController.Instance;
            float tx = Mathf.Clamp(p ? p.transform.position.x - facing * .6f : transform.position.x + facing * 4f, minX, maxX);
            Vector3 from = transform.position; float baseY = from.y;
            contactHurts = true;
            Sfx.Play("bite", 1f);
            for (t = 0; t < .42f; t += Time.deltaTime)
            {
                float k = t / .42f;
                transform.position = new Vector3(Mathf.Lerp(from.x, tx, k), baseY + Mathf.Sin(k * Mathf.PI) * 1.3f, 0);
                if (p && BiteBox().Intersects(p.Col.bounds)) p.Hurt(1, transform.position, true);
                yield return null;
            }
            transform.position = new Vector3(tx, baseY, 0);
            contactHurts = false;
            CameraFollow.Instance?.Shake(.12f, .15f);
            // escupe veneno en abanico
            anim?.Play("spit", true);
            Vector3 mouth = transform.position + new Vector3(facing * 1.2f, 1.6f, 0);
            for (int i = 0; i < 3; i++)
                VenomGlob.Spawn(venomSprite, puddleSprite, mouth, new Vector2(facing * (5f + i * 2.2f), 5.5f - i * 1.6f), 16f);
            Sfx.Play("venom", 1f);
            yield return new WaitForSeconds(.6f);
            anim?.Play("idle");
        }

        Bounds BiteBox() => new Bounds(transform.position + new Vector3(facing * 1.2f, 1.2f, 0), new Vector3(1.6f, 1.6f, 1));

        /// <summary>Desde lo alto de la torre: escupe veneno apuntando a Crimson (fase 2).</summary>
        IEnumerator SpitAtPlayer(int n)
        {
            FacePlayer();
            anim?.Play("bite", true);
            Sfx.Play("hiss", .8f);
            yield return new WaitForSeconds(.4f);
            anim?.Play("spit", true);
            var p = PlayerController.Instance;
            Vector3 mouth = transform.position + new Vector3(facing * 1.2f, 1.6f, 0);
            for (int i = 0; i < n; i++)
            {
                Vector2 target = p ? (Vector2)p.Col.bounds.center + new Vector2((i - 1) * 1.6f, 0) : (Vector2)mouth + Vector2.down * 4f;
                const float g = 14f; float time = .8f;
                Vector2 v = new Vector2((target.x - mouth.x) / time, (target.y - mouth.y + .5f * g * time * time) / time);
                VenomGlob.Spawn(venomSprite, puddleSprite, mouth, v, g);
                yield return new WaitForSeconds(.12f);
            }
            Sfx.Play("venom", 1f);
            yield return new WaitForSeconds(.4f);
            anim?.Play("idle");
        }

        void SummonDrone()
        {
            if (!dronePrefab) return;
            var p = PlayerController.Instance;
            Vector3 at = transform.position + new Vector3(-facing * 2f, 3f, 0);
            var d = Instantiate(dronePrefab, at, Quaternion.identity);
            d.SetActive(true);
            var pd = d.GetComponent<PressDrone>(); if (pd) pd.free = true;
            summoned.Add(d);
            Sfx.Play("drone", .8f);
            Fx.Ring(at, new Color(1f, 1f, .7f, .8f), 2f, .3f);
            HUD.Instance?.Flash("Vipera: \"¡Prensa! ¡Que nadie vea esto!\"", 1.6f);
        }

        // ================================================================= DAÑO
        public bool TakeHit(HitInfo hit)
        {
            if (Defeated || !visible) return false;
            if (transitioning) return true;
            if (!Dizzy)
            {
                Sfx.Play("blocked", .7f);
                Fx.Burst(Center, new Color(1f, .85f, .3f), 6, 4f);
                if (Time.time > nextShieldMsg)
                {
                    nextShieldMsg = Time.time + 1.2f;
                    Fx.Text(transform.position + Vector3.up * 3f, "¡ESCUDO DE BECAS!", new Color(1f, .85f, .3f));
                    HUD.Instance?.Flash("Devuélvele un SACO con la EMBESTIDA (Shift / K)", 1.6f);
                }
                return true;
            }
            Damage(hit.damage);
            return true;
        }

        /// <summary>Un saco devuelto con la Embestida la golpea: daño y MAREO.</summary>
        public void SackReturned(Vector3 at)
        {
            if (!CanBeHitBySack) return;
            Fx.Text(transform.position + Vector3.up * 3.4f, "¡SU PROPIO DINERO!", new Color(1f, .4f, .45f));
            CameraFollow.Instance?.Shake(.25f, .3f);
            Damage(sackDamage);
            if (!Defeated && !transitioning) Restart(DizzyRoutine());
        }

        void Damage(int dmg)
        {
            int floor = PhaseFloor;
            Hp = Mathf.Max(floor, Hp - dmg);
            Sfx.Play("hit", 1f);
            Fx.Flash(sprite, new Color(1f, .4f, .4f), .08f);
            Fx.Text(transform.position + Vector3.up * 2.8f, $"-{dmg}", new Color(1f, .5f, .3f));
            CameraFollow.Instance?.Shake(.1f, .15f);
            HUD.Instance?.BossBar(true, Hp / (float)maxHp);
            if (Hp > floor) return;
            Dizzy = false;
            if (sprite) sprite.color = Color.white;
            if (Phase == 1) Restart(Phase2Start());
            else if (Phase == 2) Restart(Phase3Start());
            else StartCoroutine(Die());
        }

        /// <summary>La deja sobre el suelo de la fase actual (por si la interrumpieron en el aire).</summary>
        void SnapToGround()
        {
            Vector3 p = transform.position;
            if (Phase == 1) p.y = floorY;
            else if (Phase == 2 && perches.Length > 0) p = perches[Mathf.Clamp(perchIdx, 0, perches.Length - 1)];
            else if (Phase == 3) p.y = roofEnd.y;
            transform.position = p;
        }

        IEnumerator DizzyRoutine()
        {
            SnapToGround();
            Dizzy = true;
            SetLow(false); contactHurts = false;
            anim?.Play("hurt", true);
            Sfx.Play("dizzy", 1f, 0f);
            HUD.Instance?.Flash("¡MAREADA! ¡Patéala (J) y lánzale plumas (L)!", 1.5f);
            yield return new WaitForSeconds(.35f);
            anim?.Play("dizzy", true);
            float t = 0, dur = dizzyTime[Mathf.Clamp(Phase - 1, 0, dizzyTime.Length - 1)];
            while (t < dur)
            {
                t += Time.deltaTime;
                if (sprite) sprite.color = Color.Lerp(Color.white, new Color(1f, .7f, .7f), Mathf.PingPong(t * 4f, 1f));
                if (Random.value < .1f) Fx.Burst(transform.position + Vector3.up * 2.4f, new Color(.8f, .7f, 1f), 1, 1.5f);
                yield return null;
            }
            if (sprite) sprite.color = Color.white;
            Dizzy = false;
            Sfx.Play("hiss", .8f);
            anim?.Play("idle");
            yield return new WaitForSeconds(.25f);
            brain = StartCoroutine(Phase == 1 ? Phase1Loop() : Phase == 2 ? Phase2Loop() : Phase3Loop());
        }

        IEnumerator Die()
        {
            Defeated = true; Dizzy = false; transitioning = false; contactHurts = false;
            if (brain != null) StopCoroutine(brain);
            ClearProjectiles();
            HUD.Instance?.BossBar(true, 0f);
            Sfx.Play("boss_defeat", 1f, 0f);
            anim?.Play("hurt", true);
            for (int i = 0; i < 7; i++)
            {
                Fx.Burst(Center + (Vector3)Random.insideUnitCircle, new Color(1f, .85f, .3f), 14, 8f);
                Fx.Debris(Center, coinSprite, 3, .3f);
                CameraFollow.Instance?.Shake(.15f, .25f);
                yield return new WaitForSeconds(.18f);
            }
            anim?.Play("defeat", true);
            HUD.Instance?.Banner("¡LA RECTORA VIPERA HA CAÍDO!",
                "La Rectoría vuelve a los estudiantes… ¡pero la torre se derrumba! ¡Corre a la tirolesa!", 4f);
            foreach (var b in barriers) if (b) { Fx.Burst(b.transform.position + Vector3.up * 1.5f, new Color(1f, .85f, .3f), 16, 6f); b.SetActive(false); }
            if (collapse) collapse.mode = TowerCollapse.Mode.Escape;
            yield return new WaitForSeconds(1.6f);
            HUD.Instance?.BossBar(false);
            float t = 0;
            while (t < .8f) { t += Time.deltaTime; if (sprite) sprite.color = new Color(1, 1, 1, 1 - t / .8f); yield return null; }
            visible = false;
            if (sprite) sprite.enabled = false;
            if (body) body.enabled = false;
        }

        /// <summary>Crimson llegó a la salida: el derrumbe se detiene.</summary>
        public void Escaped() { if (collapse) collapse.mode = TowerCollapse.Mode.Off; }

        void ClearProjectiles()
        {
            foreach (var s in MoneySack.All.ToArray()) if (s) Destroy(s.gameObject);
            foreach (var v in VenomGlob.All.ToArray()) if (v) Destroy(v.gameObject);
            foreach (var d in summoned) if (d) Destroy(d);
            summoned.Clear();
        }

        // ================================================================= util
        void SetLow(bool low)
        {
            if (!body) return;
            if (low) { body.direction = CapsuleDirection2D.Horizontal; body.size = new Vector2(standSize.x * 2.2f, standSize.y * .5f); body.offset = new Vector2(0, standSize.y * .25f); }
            else { body.direction = CapsuleDirection2D.Vertical; body.size = standSize; body.offset = standOffset; }
        }

        void FacePlayer() { var p = PlayerController.Instance; if (p) Face(p.transform.position.x - transform.position.x); }

        void Face(float dx)
        {
            if (Mathf.Abs(dx) < .05f) return;
            facing = dx > 0 ? 1 : -1;
            // los dibujos de Vipera miran a la derecha
            if (visual) { var s = visual.localScale; s.x = Mathf.Abs(s.x) * facing; visual.localScale = s; }
        }

        void Update()
        {
            if (!contactHurts || Defeated || Dizzy || !body) return;
            var p = PlayerController.Instance;
            if (p && body.bounds.Intersects(p.Col.bounds)) p.Hurt(1, transform.position, true);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CrimsonRush
{
    public enum PlayerState { Idle, Run, Jump, DoubleJump, Fall, Slide, Dash, Hurt, Zipline, Chair, Dead }

    /// <summary>
    /// Crimson. Máquina de estados en C# sobre Rigidbody2D + CapsuleCollider2D.
    /// Controles (teclado / mando):
    ///   A-D / flechas / stick ........ moverse
    ///   Espacio / W / ↑ / (A) ........ saltar y doble salto (soltar antes = salto corto)
    ///   S / ↓ / (B) mientras corres .. deslizarse
    ///   Shift / K / (RB) ............. Embestida Carmesí (consume 1 barra)
    ///   J / (X) ...................... Patada (cuerpo a cuerpo, gratis)
    ///   L o U / (Y) .................. Pluma Filo (lanza una pluma, gratis)
    ///   E / (LB) ..................... Interactuar (montar/bajar de la silla ejecutiva)
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    [RequireComponent(typeof(CrimsonMeter), typeof(PlayerHealth))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Referencias")]
        public Transform visual;
        public SpriteRenderer spriteRenderer;
        public AnimPlayer anim;
        public Sprite featherSprite;

        [Header("Carrera")]
        public float maxSpeed = 9f;
        public float groundAccel = 70f;
        public float airAccel = 40f;
        public float groundDecel = 55f;
        [Range(0.5f, 1f)] public float meterSpeedThreshold = 0.85f;

        [Header("Salto")]
        public float jumpVelocity = 15f;
        public float doubleJumpVelocity = 13f;
        public float gravityScale = 3.4f;
        public float fallGravityMultiplier = 1.35f;
        public float maxFallSpeed = 22f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.12f;

        [Header("Deslizamiento")]
        public float slideTime = 0.55f;
        public float slideMinSpeed = 9.5f;

        [Header("Embestida Carmesí")]
        public float dashSpeed = 21f;
        public float dashTime = 0.28f;
        public float dashCooldown = 0.35f;

        [Header("Pluma Filo")]
        public float featherCooldown = 0.35f;
        public float featherSpeed = 18f;

        [Header("Daño")]
        public Vector2 knockback = new Vector2(7f, 7f);
        public float hurtTime = 0.35f;
        public float slowFactor = 0.5f;

        public PlayerState State { get; private set; }
        public int Facing { get; private set; } = 1;
        public bool Grounded { get; private set; }
        public bool IsDashing => State == PlayerState.Dash;
        public bool IsSliding => State == PlayerState.Slide;
        public CrimsonMeter Meter { get; private set; }
        public PlayerHealth Health { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public Collider2D Col => capsule;
        public bool InputLocked { get; set; }
        /// <summary>Pisando mármol resbaladizo (SlipperySurface).</summary>
        public bool OnIce { get; private set; }
        public bool Stunned => stunTimer > 0f;
        public bool InChair => State == PlayerState.Chair;

        [Header("Mármol resbaladizo")]
        [Range(0.05f, 1f)] public float iceAccelFactor = 0.22f;
        [Range(0.01f, 1f)] public float iceDecelFactor = 0.05f;

        float stunTimer;
        ExecutiveChair chair;
        readonly HashSet<IHittable> chairHits = new HashSet<IHittable>();
        float chairHitsReset;

        CapsuleCollider2D capsule;
        Vector2 standSize, standOffset;
        float stateTimer, coyoteTimer, jumpBufferTimer, dashCooldownTimer, featherTimer, slowTimer, zipCooldown;
        bool usedDoubleJump, jumpHeld;
        float moveInput;
        Vector2 lastVelocity;
        Zipline zip; float zipT; float zipSpeed;
        float ghostTimer;
        readonly List<Collider2D> overlap = new List<Collider2D>();
        readonly HashSet<IHittable> dashHits = new HashSet<IHittable>();

        // gravedad invertida (gas verde del Nivel 3): 1 normal, -1 invertida
        float G = 1f;
        int invertZones;
        public bool GravityInverted => G < 0f;

        void Awake()
        {
            Instance = this;
            Body = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();
            Meter = GetComponent<CrimsonMeter>();
            Health = GetComponent<PlayerHealth>();
            standSize = capsule.size; standOffset = capsule.offset;
            Body.gravityScale = gravityScale;
            Body.freezeRotation = true;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (!spriteRenderer && visual) spriteRenderer = visual.GetComponent<SpriteRenderer>();
            if (!anim && visual) anim = visual.GetComponent<AnimPlayer>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---------------------------------------------------------------- input
        void ReadInput()
        {
            var kb = Keyboard.current; var gp = Gamepad.current;
            float x = 0f;
            bool jumpDown = false, slideDown = false, dashDown = false, featherDown = false, kickDown = false, interactDown = false;
            jumpHeld = false;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                jumpDown |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                jumpHeld |= kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;
                slideDown |= kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                dashDown |= kb.leftShiftKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame;
                kickDown |= kb.jKey.wasPressedThisFrame;
                featherDown |= kb.lKey.wasPressedThisFrame || kb.uKey.wasPressedThisFrame;
                interactDown |= kb.eKey.wasPressedThisFrame;
            }
            if (gp != null)
            {
                float sx = gp.leftStick.x.ReadValue() + gp.dpad.x.ReadValue();
                if (Mathf.Abs(sx) > 0.3f) x = Mathf.Sign(sx);
                jumpDown |= gp.buttonSouth.wasPressedThisFrame;
                jumpHeld |= gp.buttonSouth.isPressed;
                slideDown |= gp.buttonEast.wasPressedThisFrame || gp.leftStick.down.wasPressedThisFrame;
                dashDown |= gp.rightShoulder.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame;
                kickDown |= gp.buttonWest.wasPressedThisFrame;
                featherDown |= gp.buttonNorth.wasPressedThisFrame;
                interactDown |= gp.leftShoulder.wasPressedThisFrame;
            }
            if (InputLocked || Stunned) { x = 0; jumpDown = slideDown = dashDown = featherDown = kickDown = interactDown = false; jumpHeld = false; }
            if (interactDown) TryInteract();
            if (InChair) { slideDown = dashDown = kickDown = false; }
            if (kickDown) TryKick();
            moveInput = Mathf.Clamp(x, -1f, 1f);
            if (jumpDown) jumpBufferTimer = jumpBuffer;
            if (slideDown) TrySlide();
            if (dashDown) TryDash();
            if (featherDown) TryFeather();
        }

        // ---------------------------------------------------------------- loop
        void Update()
        {
            if (State == PlayerState.Dead) return;
            float dt = Time.deltaTime;
            jumpBufferTimer -= dt; dashCooldownTimer -= dt; featherTimer -= dt; slowTimer -= dt; zipCooldown -= dt; stunTimer -= dt;
            ReadInput();
            UpdateVisuals(dt);

            // El medidor se llena corriendo a alta velocidad de forma continua (la tirolesa cuenta).
            bool fast = State == PlayerState.Zipline || State == PlayerState.Dash || State == PlayerState.Chair ||
                        Mathf.Abs(Body.linearVelocity.x) >= maxSpeed * meterSpeedThreshold * 0.98f;
            Meter.TickRunning(fast && State != PlayerState.Hurt, dt);

            if (GameManager.Instance && transform.position.y < GameManager.Instance.killY)
                GameManager.Instance.PlayerFellInPit();
        }

        void FixedUpdate()
        {
            if (State == PlayerState.Dead) return;
            float dt = Time.fixedDeltaTime;
            stateTimer -= dt;
            CheckGround();

            switch (State)
            {
                case PlayerState.Zipline: TickZipline(dt); break;
                case PlayerState.Chair: TickChair(dt); break;
                case PlayerState.Dash: TickDash(); break;
                case PlayerState.Slide: TickSlide(); break;
                case PlayerState.Hurt:
                    if (stateTimer <= 0f) SetState(Grounded ? PlayerState.Idle : PlayerState.Fall);
                    ApplyGravityTweaks();
                    break;
                default: TickMove(dt); break;
            }
            lastVelocity = Body.linearVelocity;
        }

        void CheckGround()
        {
            Vector2 p = (Vector2)transform.position + new Vector2(capsule.offset.x, 0.02f * G);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Layers.SolidMask);
            overlap.Clear();
            Physics2D.OverlapBox(p, new Vector2(capsule.size.x * 0.85f, 0.12f), 0f, filter, overlap);
            bool g = false, ice = false, moving = false;
            foreach (var c in overlap)
                if (c != capsule && c.attachedRigidbody != Body)
                {
                    g = true;
                    if (c.GetComponent<SlipperySurface>()) ice = true;
                    if (c.attachedRigidbody && c.attachedRigidbody.bodyType == RigidbodyType2D.Kinematic) moving = true;
                }
            OnIce = g && ice;
            if (g && !moving && Body.linearVelocity.y * G > 0.5f && State != PlayerState.Slide) g = false; // subiendo por plataformas de un sentido
            Grounded = g;
            if (Grounded) { coyoteTimer = coyoteTime; usedDoubleJump = false; }
            else coyoteTimer -= Time.fixedDeltaTime;
        }

        void TickMove(float dt)
        {
            float speedCap = maxSpeed * (slowTimer > 0f && !Meter.RushActive ? slowFactor : 1f);
            if (Meter.RushActive) speedCap *= 1.15f;
            float target = moveInput * speedCap;
            Vector2 v = Body.linearVelocity;
            float accel = Grounded ? (Mathf.Abs(target) > 0.01f ? groundAccel : groundDecel) : airAccel;
            if (OnIce && Grounded) // mármol: aceleras lento, frenas y giras muy tarde
                accel = Mathf.Abs(target) > 0.01f && Mathf.Sign(target) == Mathf.Sign(v.x) ? groundAccel * iceAccelFactor : groundDecel * iceDecelFactor * (Mathf.Abs(target) > 0.01f ? 3f : 1f);
            v.x = Mathf.MoveTowards(v.x, target, accel * dt);
            if (Mathf.Abs(moveInput) > 0.01f) Facing = moveInput > 0 ? 1 : -1;

            // saltos (con buffer y coyote time)
            if (jumpBufferTimer > 0f)
            {
                if (coyoteTimer > 0f) { v.y = jumpVelocity * G; jumpBufferTimer = 0; coyoteTimer = 0; SetState(PlayerState.Jump); Sfx.Play("jump", .7f); }
                else if (!usedDoubleJump) { v.y = doubleJumpVelocity * G; usedDoubleJump = true; jumpBufferTimer = 0; SetState(PlayerState.DoubleJump); Sfx.Play("doublejump", .7f); Fx.Ring(transform.position, new Color(1f, .3f, .35f, .8f)); }
            }
            Body.linearVelocity = v;
            ApplyGravityTweaks();

            // tirolesa
            if (!Grounded && zipCooldown <= 0f && !GravityInverted) TryAttachZipline();

            // estado lógico
            if (State == PlayerState.Zipline) return;
            if (Grounded && v.y * G <= 0.01f)
                SetState(Mathf.Abs(v.x) > 0.6f ? PlayerState.Run : PlayerState.Idle);
            else if (!Grounded && Body.linearVelocity.y * G < -0.5f && State != PlayerState.DoubleJump)
                SetState(PlayerState.Fall);
            else if (State == PlayerState.DoubleJump && Body.linearVelocity.y * G < -2f)
                SetState(PlayerState.Fall);
        }

        void ApplyGravityTweaks()
        {
            Vector2 v = Body.linearVelocity;
            float g = gravityScale;
            float vy = v.y * G;   // velocidad vertical relativa a la gravedad actual
            if (vy < 0f) g *= fallGravityMultiplier;
            else if (vy > 0f && !jumpHeld && State != PlayerState.Hurt) g *= 2f; // salto variable
            Body.gravityScale = g * G;
            if (vy < -maxFallSpeed) { v.y = -maxFallSpeed * G; Body.linearVelocity = v; }
        }

        // ---------------------------------------------------------------- slide
        void TrySlide()
        {
            if (!Grounded || State == PlayerState.Dash || State == PlayerState.Slide || State == PlayerState.Hurt || State == PlayerState.Zipline) return;
            if (Mathf.Abs(Body.linearVelocity.x) < 2f && Mathf.Abs(moveInput) < 0.1f) return;
            SetState(PlayerState.Slide);
            Sfx.Play("slide", .6f);
            stateTimer = slideTime;
            capsule.direction = CapsuleDirection2D.Horizontal;
            capsule.size = new Vector2(standSize.y * 0.75f, standSize.x * 1.0f);
            capsule.offset = new Vector2(0f, capsule.size.y * 0.5f * G);
            var v = Body.linearVelocity;
            v.x = Facing * Mathf.Max(Mathf.Abs(v.x), slideMinSpeed);
            Body.linearVelocity = v;
        }

        void TickSlide()
        {
            var v = Body.linearVelocity;
            v.x = Facing * Mathf.Max(Mathf.Abs(v.x) - 4f * Time.fixedDeltaTime, slideMinSpeed * 0.8f);
            Body.linearVelocity = v;
            ApplyGravityTweaks();
            bool blocked = CeilingBlocked();
            if ((stateTimer <= 0f && !blocked) || (!Grounded && stateTimer <= 0f))
            {
                EndSlide();
                SetState(Grounded ? PlayerState.Run : PlayerState.Fall);
            }
            else if (jumpBufferTimer > 0f && !blocked)
            {
                EndSlide();
                v.y = jumpVelocity * G; Body.linearVelocity = v; jumpBufferTimer = 0;
                SetState(PlayerState.Jump);
            }
        }

        bool CeilingBlocked()
        {
            Vector2 p = (Vector2)transform.position + new Vector2(0f, standSize.y * 0.75f * G);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Layers.SolidMask);
            overlap.Clear();
            Physics2D.OverlapBox(p, new Vector2(standSize.x * 0.8f, standSize.y * 0.45f), 0f, filter, overlap);
            foreach (var c in overlap)
                if (c != capsule && c.attachedRigidbody != Body && !c.usedByEffector) return true;
            return false;
        }

        void EndSlide()
        {
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = standSize; capsule.offset = new Vector2(standOffset.x, standOffset.y * G);
        }

        // ---------------------------------------------------------------- dash (Embestida Carmesí)
        void TryDash()
        {
            if (dashCooldownTimer > 0f || State == PlayerState.Dash || State == PlayerState.Hurt) return;
            if (!Meter.TrySpend()) { Sfx.Play("denied", .6f, 0f); HUD.Instance?.Flash("¡Sin barras! Corre o recoge Plumas Carmesí"); return; }
            if (State == PlayerState.Slide) EndSlide();
            if (State == PlayerState.Zipline) DetachZipline();
            if (Mathf.Abs(moveInput) > 0.01f) Facing = moveInput > 0 ? 1 : -1;
            dashHits.Clear();
            SetState(PlayerState.Dash);
            Sfx.Play("dash", .9f);
            stateTimer = dashTime;
            Body.gravityScale = 0f;
            Body.linearVelocity = new Vector2(Facing * dashSpeed, 0f);
            Health.SetInvulnerable(dashTime + 0.05f);
            Fx.Ring(transform.position + Vector3.up, new Color(1f, .2f, .25f, .9f));
            CameraFollow.Instance?.Shake(0.12f, 0.12f);
        }

        void TickDash()
        {
            Body.gravityScale = 0f;
            Body.linearVelocity = new Vector2(Facing * dashSpeed, 0f);
            // golpear todo lo que esté delante
            Vector2 c = (Vector2)transform.position + new Vector2(Facing * (standSize.x * 0.5f + 0.35f), standSize.y * 0.5f * G);
            foreach (var col in Physics2D.OverlapBoxAll(c, new Vector2(0.9f, standSize.y * 0.9f), 0f, Physics2D.AllLayers))
            {
                if (col.attachedRigidbody == Body) continue;
                var h = col.GetComponentInParent<IHittable>();
                if (h == null || dashHits.Contains(h)) continue;
                dashHits.Add(h);
                if (h.TakeHit(new HitInfo(Meter.RushActive ? 4 : 2, HitKind.Dash, transform.position)))
                    CameraFollow.Instance?.Shake(0.15f, 0.2f);
            }
            if (stateTimer <= 0f)
            {
                dashCooldownTimer = dashCooldown;
                Body.gravityScale = gravityScale * G;
                Body.linearVelocity = new Vector2(Facing * maxSpeed, 0f);
                SetState(Grounded ? PlayerState.Run : PlayerState.Fall);
            }
        }

        // ---------------------------------------------------------------- Pluma Filo
        void TryFeather()
        {
            if (featherTimer > 0f || State == PlayerState.Dash || State == PlayerState.Hurt) return;
            featherTimer = featherCooldown;
            Sfx.Play("feather", .6f, .12f);
            var go = new GameObject("PlumaFilo");
            go.transform.position = transform.position + new Vector3(Facing * 0.6f, standSize.y * 0.55f * G, 0f);
            var p = go.AddComponent<FeatherProjectile>();
            p.Launch(featherSprite, new Vector2(Facing * featherSpeed, 0f), Meter.RushActive ? 2 : 1);
            anim?.Play("kick", true);
            kickAnimUntil = Time.time + 0.25f;
        }
        float kickAnimUntil;

        // ---------------------------------------------------------------- Patada (cuerpo a cuerpo, gratis)
        [Header("Patada")]
        public float kickCooldown = 0.3f;
        public Vector2 kickBox = new Vector2(1.5f, 1.5f);
        float kickTimer;

        void TryKick()
        {
            if (Time.time < kickTimer || State == PlayerState.Dash || State == PlayerState.Hurt || State == PlayerState.Zipline) return;
            kickTimer = Time.time + kickCooldown;
            Sfx.Play("kick", .7f, .1f);
            anim?.Play("kick", true);
            kickAnimUntil = Time.time + 0.25f;
            Vector2 c = (Vector2)transform.position + new Vector2(Facing * (standSize.x * 0.5f + kickBox.x * 0.5f), standSize.y * 0.5f * G);
            var done = new HashSet<IHittable>();
            bool any = false;
            foreach (var col in Physics2D.OverlapBoxAll(c, kickBox, 0f, Physics2D.AllLayers))
            {
                if (col.attachedRigidbody == Body) continue;
                var h = col.GetComponentInParent<IHittable>();
                if (h == null || !done.Add(h)) continue;
                if (h.TakeHit(new HitInfo(Meter.RushActive ? 2 : 1, HitKind.Kick, transform.position))) any = true;
            }
            if (any) { Sfx.Play("hit", .7f); Fx.Burst(c, new Color(1f, .5f, .5f), 8, 5f); CameraFollow.Instance?.Shake(.06f, .08f); }
            else Fx.Ring(c, new Color(1f, .4f, .45f, .5f), 1.2f, .15f);
        }

        // ---------------------------------------------------------------- tirolesa
        void TryAttachZipline()
        {
            if (Body.linearVelocity.y > 3f) return;
            Vector2 hand = (Vector2)transform.position + Vector2.up * (standSize.y + 0.1f);
            foreach (var z in Zipline.All)
            {
                if (z.Distance(hand, out float t) < 0.5f && t < 0.97f)
                {
                    zip = z; zipT = t;
                    zipSpeed = Mathf.Max(Mathf.Abs(Body.linearVelocity.x), z.minSpeed);
                    if (Meter.RushActive) zipSpeed *= 1.2f;
                    Facing = z.Direction.x >= 0 ? 1 : -1;
                    if (State == PlayerState.Slide) EndSlide();
                    SetState(PlayerState.Zipline);
                    Sfx.Play("zipline", .6f);
                    Body.gravityScale = 0f;
                    usedDoubleJump = false;
                    return;
                }
            }
        }

        void TickZipline(float dt)
        {
            if (zip == null) { SetState(PlayerState.Fall); return; }
            zipSpeed = Mathf.Min(zipSpeed + zip.acceleration * dt, zip.maxSpeed);
            zipT += zipSpeed * dt / Mathf.Max(0.01f, zip.Length);
            Vector2 hand = zip.PointAt(Mathf.Min(zipT, 1f));
            Vector2 target = hand - Vector2.up * (standSize.y + 0.1f);
            Body.linearVelocity = zip.Direction * zipSpeed;
            Body.MovePosition(target);
            if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer = 0f;
                DetachZipline();
                Body.linearVelocity = new Vector2(zip == null ? Facing * zipSpeed : zipSpeed * Facing, jumpVelocity * 0.9f);
                SetState(PlayerState.Jump);
            }
            else if (zipT >= 1f)
            {
                DetachZipline();
                Body.linearVelocity = new Vector2(Facing * zipSpeed, 2f);
                SetState(PlayerState.Fall);
            }
        }

        void DetachZipline()
        {
            zip = null;
            zipCooldown = 0.35f;
            Body.gravityScale = gravityScale;
        }

        // ---------------------------------------------------------------- interacción / silla ejecutiva
        void TryInteract()
        {
            if (InChair) { DismountChair(false); return; }
            if (State == PlayerState.Dash || State == PlayerState.Hurt || State == PlayerState.Zipline) return;
            foreach (var c in ExecutiveChair.All)
            {
                if (c.Rider == null && Vector2.Distance(c.transform.position, transform.position) < 1.8f)
                { MountChair(c); return; }
            }
        }

        void MountChair(ExecutiveChair c)
        {
            if (State == PlayerState.Slide) EndSlide();
            chair = c;
            if (Mathf.Abs(moveInput) > 0.01f) Facing = moveInput > 0 ? 1 : -1;
            c.Attach(this);
            chairHits.Clear();
            SetState(PlayerState.Chair);
            var v = Body.linearVelocity;
            v.x = Facing * Mathf.Max(Mathf.Abs(v.x), c.launchSpeed);
            Body.linearVelocity = v;
            Sfx.Play("chair", .9f, 0f);
            HUD.Instance?.Flash("¡Silla ejecutiva! Embiste guardias · E para bajar");
        }

        public void DismountChair(bool crashed)
        {
            if (chair == null) { if (InChair) SetState(PlayerState.Fall); return; }
            chair.Detach(crashed);
            chair = null;
            if (visual) visual.localPosition = Vector3.zero;
            if (State == PlayerState.Chair) SetState(Grounded ? PlayerState.Run : PlayerState.Fall);
            if (crashed) Body.linearVelocity = new Vector2(-Facing * 4f, 6f);
        }

        void TickChair(float dt)
        {
            if (chair == null) { SetState(PlayerState.Fall); return; }
            var v = Body.linearVelocity;
            float top = chair.speed * (Meter.RushActive ? 1.15f : 1f);
            // girar / frenar empujando al lado contrario
            if (Mathf.Abs(moveInput) > 0.01f && Mathf.Sign(moveInput) != Facing)
            {
                v.x = Mathf.MoveTowards(v.x, 0f, chair.brake * dt);
                if (Mathf.Abs(v.x) < 0.8f) Facing = -Facing;
            }
            else if (OnIce || !Grounded) v.x = Mathf.MoveTowards(v.x, Facing * top, chair.accel * dt);
            else v.x = Mathf.MoveTowards(v.x, 0f, chair.floorFriction * dt);   // fuera del mármol se frena

            if (jumpBufferTimer > 0f && coyoteTimer > 0f) { v.y = jumpVelocity * 0.9f; jumpBufferTimer = 0; coyoteTimer = 0; Sfx.Play("jump", .6f); }
            Body.linearVelocity = v;
            ApplyGravityTweaks();

            // embestir todo lo que esté delante
            if (Time.time > chairHitsReset) { chairHits.Clear(); chairHitsReset = Time.time + 0.6f; }
            if (Mathf.Abs(v.x) > 4f)
            {
                Vector2 c = (Vector2)transform.position + new Vector2(Facing * 0.9f, 0.8f);
                foreach (var col in Physics2D.OverlapBoxAll(c, new Vector2(1.2f, 1.4f), 0f, Physics2D.AllLayers))
                {
                    if (col.attachedRigidbody == Body || col.GetComponentInParent<ExecutiveChair>()) continue;
                    var h = col.GetComponentInParent<IHittable>();
                    if (h == null || !chairHits.Add(h)) continue;
                    if (h.TakeHit(new HitInfo(Meter.RushActive ? 6 : 3, HitKind.Dash, transform.position)))
                    { Sfx.Play("hit", 1f); CameraFollow.Instance?.Shake(.12f, .18f); }
                }
            }
            if (Grounded && !OnIce && Mathf.Abs(v.x) < 1.2f) DismountChair(false);
        }

        /// <summary>Te deja quieto (Sello volador). El Modo Rush lo ignora.</summary>
        public void Stun(float seconds)
        {
            if (Meter.RushActive || State == PlayerState.Dead) return;
            if (InChair) DismountChair(false);
            stunTimer = Mathf.Max(stunTimer, seconds);
            Body.linearVelocity = new Vector2(0f, Mathf.Min(0f, Body.linearVelocity.y));
            Fx.Text(transform.position + Vector3.up * 2.2f, "¡SELLADO!", new Color(1f, .4f, .4f));
        }

        // ---------------------------------------------------------------- gravedad invertida (gas verde)
        public void EnterInvertGas() { invertZones++; if (invertZones == 1) SetGravity(-1f); }
        public void ExitInvertGas() { invertZones = Mathf.Max(0, invertZones - 1); if (invertZones == 0) SetGravity(1f); }

        void SetGravity(float dir)
        {
            if (Mathf.Approximately(G, dir)) return;
            G = dir;
            // el pivote (pies) pasa al otro extremo del cuerpo: el cuerpo no se mueve en el mundo
            Body.position += Vector2.up * standSize.y * (dir < 0 ? 1f : -1f);
            transform.position = Body.position;
            if (State == PlayerState.Slide) EndSlide();
            if (State == PlayerState.Zipline) DetachZipline();
            if (InChair) DismountChair(false);
            capsule.offset = new Vector2(capsule.offset.x, Mathf.Abs(capsule.offset.y) * G);
            if (State != PlayerState.Dash) Body.gravityScale = gravityScale * G;
            usedDoubleJump = false;
            if (State != PlayerState.Dead && State != PlayerState.Dash) SetState(PlayerState.Fall);
            Sfx.Play("gravity", .8f, 0f);
            Fx.Ring(transform.position, G < 0 ? new Color(.6f, 1f, .3f, .9f) : new Color(1f, 1f, 1f, .6f), 2.5f, .3f);
            if (G < 0) HUD.Instance?.Flash("¡GRAVEDAD INVERTIDA!", 1.2f);
        }

        // ---------------------------------------------------------------- daño
        /// <summary>Golpe al jugador. brakes = el efecto intenta frenarlo (ignorado en Modo Rush).</summary>
        public bool Hurt(int damage, Vector2 from, bool brakes = true)
        {
            if (State == PlayerState.Dead || State == PlayerState.Dash) return false;
            if (!Health.Damage(damage)) return false;
            if (InChair) DismountChair(false);
            Meter.LoseBar();
            Sfx.Play("hurt", .9f, .03f);
            CameraFollow.Instance?.Shake(0.2f, 0.25f);
            Fx.Flash(spriteRenderer, Color.white, 0.1f);
            if (Health.Hearts <= 0) return true;
            if (brakes && !Meter.RushActive)
            {
                if (State == PlayerState.Slide) EndSlide();
                if (State == PlayerState.Zipline) DetachZipline();
                float dir = Mathf.Sign(transform.position.x - from.x); if (dir == 0) dir = -Facing;
                Body.gravityScale = gravityScale * G;
                Body.linearVelocity = new Vector2(dir * knockback.x, knockback.y * G);
                SetState(PlayerState.Hurt);
                stateTimer = hurtTime;
                slowTimer = 1.2f;
            }
            return true;
        }

        /// <summary>Efecto de frenado sin daño (ondas, enemigos que empujan…).</summary>
        public void ApplySlow(float seconds)
        {
            if (Meter.RushActive) return;
            slowTimer = Mathf.Max(slowTimer, seconds);
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            // Chocar de frente contra un obstáculo a toda velocidad vacía una barra.
            if (InChair)
            {
                foreach (var cp in c.contacts)
                    if (Mathf.Abs(cp.normal.x) > 0.8f && !c.collider.usedByEffector && c.collider.gameObject.layer != Layers.Enemy)
                    { Sfx.Play("bump", .8f); CameraFollow.Instance?.Shake(.15f, .2f); DismountChair(true); break; }
                return;
            }
            if (State == PlayerState.Zipline || Meter.RushActive) return;
            if (c.collider.gameObject.layer == Layers.Enemy) return;
            if (c.collider.usedByEffector) return;
            foreach (var cp in c.contacts)
            {
                if (Mathf.Abs(cp.normal.x) > 0.8f && Mathf.Abs(lastVelocity.x) > maxSpeed * 0.9f && Mathf.Sign(cp.normal.x) != Mathf.Sign(lastVelocity.x))
                {
                    if (Meter.Bars > 0 || Meter.Progress > 0f)
                    {
                        Meter.LoseBar();
                        HUD.Instance?.Flash("¡Choque! -1 barra");
                    }
                    Body.linearVelocity = new Vector2(cp.normal.x * 3f, Body.linearVelocity.y);
                    Sfx.Play("bump", .7f);
                    CameraFollow.Instance?.Shake(0.1f, 0.15f);
                    Fx.Burst(cp.point, new Color(.6f, .8f, 1f), 6);
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- vida / respawn
        public void Kill()
        {
            if (State == PlayerState.Dead) return;
            if (InChair) DismountChair(false);
            if (State == PlayerState.Slide) EndSlide();
            if (State == PlayerState.Zipline) DetachZipline();
            SetState(PlayerState.Dead);
            Body.linearVelocity = Vector2.zero;
            Body.simulated = false;
        }

        public void Respawn(Vector2 pos)
        {
            invertZones = 0; SetGravity(1f);
            if (State == PlayerState.Slide) EndSlide();
            if (chair != null) DismountChair(false);
            stunTimer = 0f;
            zip = null;
            transform.position = pos;
            Body.simulated = true;
            Body.gravityScale = gravityScale;
            Body.linearVelocity = Vector2.zero;
            Facing = 1;
            SetState(PlayerState.Idle);
        }

        // ---------------------------------------------------------------- visuales
        void SetState(PlayerState s)
        {
            if (State == s) return;
            State = s;
        }

        void UpdateVisuals(float dt)
        {
            if (visual)
            {
                var sc = visual.localScale; sc.x = Mathf.Abs(sc.x) * Facing; sc.y = Mathf.Abs(sc.y) * G; visual.localScale = sc;
                visual.localPosition = InChair && chair ? new Vector3(0f, chair.seatHeight, 0f) : Vector3.zero;
            }
            if (anim)
            {
                if (Time.time < kickAnimUntil && State != PlayerState.Dash) { }
                else
                {
                    switch (State)
                    {
                        case PlayerState.Idle: anim.Play("idle"); break;
                        case PlayerState.Run: anim.Play("run"); anim.Speed = Mathf.Lerp(0.6f, 1.4f, Mathf.Abs(Body.linearVelocity.x) / maxSpeed); break;
                        case PlayerState.Jump: anim.Play("jump"); break;
                        case PlayerState.DoubleJump: anim.Play("doublejump"); break;
                        case PlayerState.Fall: anim.Play("fall"); break;
                        case PlayerState.Slide: anim.Play("slide"); break;
                        case PlayerState.Dash: anim.Play("dash"); break;
                        case PlayerState.Hurt: anim.Play("hurt"); break;
                        case PlayerState.Zipline: anim.Play("zipline"); break;
                        case PlayerState.Chair: anim.Play("chair"); break;
                    }
                    if (State != PlayerState.Run) anim.Speed = 1f;
                }
            }
            if (spriteRenderer)
            {
                Color c = Color.white;
                if (Meter.RushActive) c = Color.Lerp(Color.white, new Color(1f, .45f, .5f), 0.5f + 0.5f * Mathf.Sin(Time.time * 18f));
                if (Health.Invulnerable && State != PlayerState.Dash) c.a = (Mathf.Repeat(Time.time * 12f, 1f) > 0.5f) ? 0.35f : 1f;
                spriteRenderer.color = c;
            }
            // estelas en Modo Rush / Embestida
            ghostTimer -= dt;
            if ((Meter.RushActive || State == PlayerState.Dash) && ghostTimer <= 0f && spriteRenderer && spriteRenderer.sprite)
            {
                ghostTimer = State == PlayerState.Dash ? 0.03f : 0.07f;
                Fx.Ghost(spriteRenderer, new Color(1f, .15f, .2f, .55f));
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.position, new Vector3(0.6f, 0.12f, 0));
        }
    }
}

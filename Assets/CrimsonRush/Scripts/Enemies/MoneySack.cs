using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Saco de dinero de Vipera. Vuela en arco; al caer se queda unos segundos en el suelo y revienta en monedas.
    /// PUNTO DÉBIL DE VIPERA: si lo golpeas con la EMBESTIDA (Shift/K), sale disparado de vuelta hacia ella,
    /// la daña y la deja MAREADA. La patada y la pluma no lo mueven.
    /// </summary>
    public class MoneySack : MonoBehaviour, IHittable
    {
        enum State { Flying, Resting, Returning }

        public static readonly System.Collections.Generic.List<MoneySack> All = new System.Collections.Generic.List<MoneySack>();

        State state;
        Vector2 vel;
        float gravity = 18f, restTimer, life = 9f;
        SpriteRenderer sr;
        Sprite coin;
        ViperaBoss owner;
        float baseScale;

        public static MoneySack Spawn(ViperaBoss owner, Sprite s, Sprite coin, Vector3 pos, Vector2 velocity, float restTime)
        {
            var go = new GameObject("SacoDinero");
            int e = LayerMask.NameToLayer("Enemy"); go.layer = e < 0 ? 0 : e;
            go.transform.position = pos;
            var m = go.AddComponent<MoneySack>();
            m.owner = owner; m.vel = velocity; m.coin = coin; m.restTimer = restTime;
            m.sr = go.AddComponent<SpriteRenderer>(); m.sr.sprite = s ? s : Fx.Dot; m.sr.sortingOrder = 15;
            if (!s) m.sr.color = new Color(.7f, .55f, .3f);
            m.baseScale = s ? .85f / Mathf.Max(.05f, s.bounds.size.y) : 1.6f;
            go.transform.localScale = Vector3.one * m.baseScale;
            var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = s ? .5f * s.bounds.size.y : .25f;
            return m;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Burst(false); return; }
            var p = PlayerController.Instance;
            switch (state)
            {
                case State.Flying:
                {
                    vel.y -= gravity * Time.deltaTime;
                    Vector3 next = transform.position + (Vector3)(vel * Time.deltaTime);
                    transform.Rotate(0, 0, -vel.x * 40f * Time.deltaTime);
                    // ¿toca el suelo?
                    if (vel.y < 0f)
                    {
                        var hit = Physics2D.Raycast(transform.position, Vector2.down, Mathf.Max(.45f, -vel.y * Time.deltaTime + .45f), Layers.SolidMask);
                        if (hit.collider && !hit.collider.isTrigger)
                        {
                            transform.position = new Vector3(next.x, hit.point.y + .42f, 0);
                            transform.rotation = Quaternion.identity;
                            state = State.Resting;
                            Sfx.At("sack_land", transform.position, .7f);
                            Fx.Burst(hit.point, new Color(1f, .85f, .4f), 6, 3f);
                            break;
                        }
                    }
                    if (Physics2D.OverlapPoint(next, Layers.SolidMask) is Collider2D w && !w.isTrigger && !w.usedByEffector) { Burst(true); return; }
                    transform.position = next;
                    if (p && p.Col.bounds.Intersects(new Bounds(transform.position, Vector3.one * .7f)) && !p.IsDashing)
                    {
                        p.Hurt(1, transform.position, true);
                        Burst(false);
                    }
                    break;
                }
                case State.Resting:
                {
                    restTimer -= Time.deltaTime;
                    // parpadea y tiembla cuando va a reventar
                    float k = restTimer < 1f ? 1f - restTimer : 0f;
                    if (sr) sr.color = k > 0f && Mathf.Repeat(Time.time * (6f + k * 14f), 1f) > .5f ? new Color(1f, .6f, .4f) : Color.white;
                    transform.localScale = Vector3.one * baseScale * (1f + .12f * k * Mathf.Abs(Mathf.Sin(Time.time * 20f)));
                    if (restTimer <= 0f) Burst(true);
                    break;
                }
                case State.Returning:
                {
                    if (owner == null || !owner.CanBeHitBySack) { Burst(false); return; }
                    Vector3 target = owner.Center;
                    Vector3 d = target - transform.position;
                    // persigue a Vipera (no se puede esquivar)
                    vel = Vector2.Lerp(vel, (Vector2)d.normalized * 19f, 8f * Time.deltaTime);
                    transform.position += (Vector3)(vel * Time.deltaTime);
                    transform.Rotate(0, 0, 900f * Time.deltaTime);
                    if (Random.value < .5f) Fx.Burst(transform.position, new Color(1f, .3f, .35f, .8f), 1, 1.5f);
                    if (d.magnitude < 1.1f) { owner.SackReturned(transform.position); Burst(false, 14); }
                    break;
                }
            }
        }

        /// <summary>Revienta en monedas. scatter = las monedas salen disparadas y dañan.</summary>
        void Burst(bool scatter, int sparks = 10)
        {
            Sfx.At("coin_burst", transform.position, .8f);
            Fx.Burst(transform.position, new Color(1f, .85f, .3f), sparks, 6f);
            if (scatter)
                for (int i = 0; i < 5; i++)
                {
                    float a = Mathf.Lerp(35f, 145f, i / 4f) * Mathf.Deg2Rad;
                    CoinProjectile.Spawn(coin, transform.position + Vector3.up * .2f, new Vector2(Mathf.Cos(a) * 5.5f, Mathf.Sin(a) * 8f), 20f, .38f);
                }
            Destroy(gameObject);
        }

        public bool TakeHit(HitInfo hit)
        {
            if (state == State.Returning) return false;
            if (hit.kind != HitKind.Dash)
            {
                Sfx.Play("blocked", .5f);
                Fx.Text(transform.position + Vector3.up * .9f, "¡Sólo la EMBESTIDA lo devuelve!", new Color(1f, .85f, .4f));
                return true;
            }
            state = State.Returning;
            transform.rotation = Quaternion.identity;
            if (sr) sr.color = new Color(1f, .75f, .75f);
            vel = new Vector2(Mathf.Sign(transform.position.x - hit.source.x) * 14f, 6f);
            Sfx.Play("sack_return", 1f, 0f);
            Fx.Ring(transform.position, new Color(1f, .25f, .3f, .9f), 2.5f, .25f);
            Fx.Text(transform.position + Vector3.up * .9f, "¡DEVUELTO!", new Color(1f, .4f, .45f));
            CameraFollow.Instance?.Shake(.1f, .15f);
            return true;
        }
    }
}

using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Dron de prensa (Rectoría): flota cerca de Crimson, enfoca la lente y dispara un FLASH que
    /// nubla la pantalla 1 s. Si te toca, te daña. Muere de un golpe (pluma, patada o Embestida).
    /// </summary>
    public class PressDrone : MonoBehaviour, IHittable
    {
        public SpriteRenderer sprite;
        public Sprite[] flyFrames = new Sprite[0];
        public Sprite aimSprite, fallSprite, crashSprite, flashSprite;

        public float range = 11f;
        public float flashRange = 10f;
        public float followSpeed = 3.2f;
        public float leash = 6f;
        public float cooldown = 3.2f;
        public float blindTime = 1f;
        [Tooltip("Los que invoca Vipera no tienen correa: persiguen por toda la arena.")]
        public bool free;

        Vector3 home;
        bool busy, dead;
        float timer, bob, frameT;
        int frame;

        public static int Alive;

        void OnEnable() { Alive++; }
        void OnDisable() { Alive--; }

        void Start() { home = transform.position; bob = Random.value * 6f; timer = Random.Range(1f, cooldown); }

        void Update()
        {
            if (dead) return;
            frameT += Time.deltaTime * 14f;
            if (!busy && flyFrames.Length > 0 && sprite) sprite.sprite = flyFrames[(int)frameT % flyFrames.Length];
            var p = PlayerController.Instance; if (!p) return;
            Vector3 target = p.transform.position + Vector3.up * 3.2f;
            float dist = Vector2.Distance(p.transform.position, transform.position);
            Vector3 pos = transform.position;
            if (dist < range || free)
            {
                float tx = free ? target.x : Mathf.Clamp(target.x, home.x - leash, home.x + leash);
                float ty = free ? target.y : home.y;
                pos.x = Mathf.MoveTowards(pos.x, tx + Mathf.Sin(Time.time * .9f + bob) * 1.5f, followSpeed * Time.deltaTime);
                pos.y = Mathf.MoveTowards(pos.y, ty, followSpeed * .6f * Time.deltaTime);
                if (!busy) { timer -= Time.deltaTime; if (timer <= 0f && dist < flashRange) StartCoroutine(Flash()); }
            }
            pos.y += Mathf.Sin(Time.time * 3f + bob) * .004f;
            transform.position = pos;
            if (sprite) sprite.flipX = p.transform.position.x < pos.x;

            if (p.Col.bounds.Intersects(new Bounds(transform.position, new Vector3(.9f, .7f, 1f)))) p.Hurt(1, transform.position, true);
        }

        IEnumerator Flash()
        {
            busy = true;
            if (sprite && aimSprite) sprite.sprite = aimSprite;
            Sfx.At("camera_focus", transform.position, .8f);
            Fx.Text(transform.position + Vector3.up * 1f, "¡PRENSA!", new Color(1f, 1f, .7f));
            float t = 0;
            while (t < .75f && !dead)
            {
                t += Time.deltaTime;
                if (sprite) sprite.color = Color.Lerp(Color.white, new Color(1f, 1f, .5f), Mathf.PingPong(t * 10f, 1f));
                yield return null;
            }
            if (dead) yield break;
            if (sprite) sprite.color = Color.white;
            Sfx.Play("camera_flash", 1f, 0f);
            Fx.Ring(transform.position, new Color(1f, 1f, .8f, .9f), 6f, .25f);
            if (flashSprite) StartCoroutine(BigFlash());
            var p = PlayerController.Instance;
            if (p && Vector2.Distance(p.transform.position, transform.position) < flashRange && !p.Meter.RushActive)
            {
                ScreenFlash.Blind(blindTime);
                Fx.Text(p.transform.position + Vector3.up * 2.2f, "¡CEGADO!", new Color(1f, 1f, .7f));
            }
            yield return new WaitForSeconds(.4f);
            timer = cooldown;
            busy = false;
        }

        IEnumerator BigFlash()
        {
            var go = new GameObject("fx_flash");
            go.transform.position = transform.position;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = flashSprite; sr.sortingOrder = 40;
            float t = 0;
            while (t < .3f) { t += Time.deltaTime; float k = t / .3f; go.transform.localScale = Vector3.one * (.6f + k * 1.2f); sr.color = new Color(1, 1, 1, 1 - k); yield return null; }
            Destroy(go);
        }

        public bool TakeHit(HitInfo hit)
        {
            if (dead) return false;
            dead = true;
            StopAllCoroutines();
            if (sprite) sprite.color = Color.white;
            Sfx.Play("drone_die", .8f);
            Fx.Burst(transform.position, new Color(1f, .9f, .5f), 12, 6f);
            Fx.Text(transform.position + Vector3.up, "¡SIN EXCLUSIVA!", new Color(1f, .9f, .5f));
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            StartCoroutine(Fall());
            return true;
        }

        IEnumerator Fall()
        {
            if (sprite && fallSprite) sprite.sprite = fallSprite;
            float v = 0; Vector3 pos = transform.position;
            var hit = Physics2D.Raycast(pos, Vector2.down, 30f, Layers.SolidMask);
            float floor = hit.collider ? hit.point.y : pos.y - 30f;
            while (pos.y > floor + .2f)
            {
                v += 25f * Time.deltaTime; pos.y -= v * Time.deltaTime;
                pos.x += .8f * Time.deltaTime;
                transform.position = pos;
                transform.Rotate(0, 0, 200f * Time.deltaTime);
                if (Random.value < .3f) Fx.Burst(pos, new Color(.6f, .6f, .6f, .7f), 1, 1.5f);
                yield return null;
            }
            transform.rotation = Quaternion.identity;
            transform.position = new Vector3(pos.x, floor, 0);
            if (sprite && crashSprite) sprite.sprite = crashSprite;
            Sfx.At("break", pos, .5f);
            Fx.Burst(transform.position, new Color(1f, .9f, .4f), 8, 4f);
            yield return new WaitForSeconds(1f);
            float t = 0;
            while (t < .5f) { t += Time.deltaTime; if (sprite) sprite.color = new Color(1, 1, 1, 1 - t / .5f); yield return null; }
            Destroy(gameObject);
        }
    }
}

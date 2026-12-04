using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Torreta dorada (Rectoría): apunta a Crimson, brilla y dispara RÁFAGAS DE 3 MONEDAS a la altura del pecho.
    /// Esquívalas saltando o deslizándote, o desvíalas con J / L. 3 golpes (o una Embestida y un golpe) la destruyen.
    /// </summary>
    public class GoldTurret : MonoBehaviour, IHittable
    {
        public SpriteRenderer sprite;
        [Header("Sprites (miran a la derecha)")]
        public Sprite idle, charge, chargeB, fire, hurt1, hurt2, broken, rubble;
        public Sprite coinSprite;

        [Header("Ajustes")]
        public int maxHp = 3;
        public float range = 13f;
        public float cooldown = 1.6f;
        public float chargeTime = .55f;
        public float coinSpeed = 10f;
        public float muzzleHeight = 1.05f;

        int hp; bool dead; int facing = 1;
        float timer;

        void Start() { hp = maxHp; timer = Random.Range(.4f, cooldown); Show(idle); }

        void Show(Sprite s)
        {
            if (!sprite || !s) return;
            // con daño se ve agrietada
            if (s == idle && hp <= 1 && hurt2) s = hurt2;
            else if (s == idle && hp == 2 && hurt1) s = hurt1;
            sprite.sprite = s;
        }

        void Update()
        {
            if (dead || busy) return;
            var p = PlayerController.Instance; if (!p) return;
            Vector2 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.x) > range || d.y < -3f || d.y > 4f) return;
            Face(d.x);
            timer -= Time.deltaTime;
            if (timer <= 0f) StartCoroutine(Burst());
        }

        bool busy;
        IEnumerator Burst()
        {
            busy = true;
            Sfx.At("turret_charge", transform.position, .8f);
            float t = 0;
            while (t < chargeTime && !dead)
            {
                t += Time.deltaTime;
                Show(Mathf.Repeat(t * 10f, 1f) > .5f ? charge : chargeB);
                yield return null;
            }
            for (int i = 0; i < 3 && !dead; i++)
            {
                Show(fire);
                Vector3 muzzle = transform.position + new Vector3(facing * .8f, muzzleHeight, 0);
                CoinProjectile.Spawn(coinSprite, muzzle, new Vector2(facing * coinSpeed, 0f), 0f, .42f);
                Sfx.At("turret_shot", transform.position, .8f);
                Fx.Burst(muzzle, new Color(1f, .9f, .4f), 4, 3f);
                yield return new WaitForSeconds(.09f);
                if (!dead) Show(idle);
                yield return new WaitForSeconds(.11f);
            }
            if (!dead) Show(idle);
            timer = cooldown;
            busy = false;
        }

        void Face(float dx)
        {
            if (Mathf.Abs(dx) < .05f) return;
            facing = dx > 0 ? 1 : -1;
            if (sprite) sprite.flipX = facing < 0;
        }

        public bool TakeHit(HitInfo hit)
        {
            if (dead) return false;
            hp -= hit.damage;
            Fx.Flash(sprite, new Color(1f, .5f, .4f), .08f);
            Fx.Burst(transform.position + Vector3.up, new Color(1f, .85f, .3f), 6, 4f);
            if (hp <= 0) { StartCoroutine(Die()); return true; }
            Sfx.Play("hit", .7f);
            if (!busy) Show(idle);
            return true;
        }

        IEnumerator Die()
        {
            dead = true;
            Sfx.Play("explosion", .8f);
            CameraFollow.Instance?.Shake(.15f, .2f);
            Fx.Text(transform.position + Vector3.up * 2f, "¡TORRETA FUERA!", new Color(1f, .85f, .3f));
            if (sprite && broken) sprite.sprite = broken;
            for (int i = 0; i < 3; i++)
            {
                Fx.Burst(transform.position + Vector3.up * .8f + (Vector3)Random.insideUnitCircle * .4f, new Color(1f, .8f, .3f), 10, 6f);
                Fx.Debris(transform.position + Vector3.up, coinSprite, 2, .25f);
                yield return new WaitForSeconds(.15f);
            }
            if (sprite && rubble) { sprite.sprite = rubble; sprite.color = new Color(.75f, .7f, .65f); }
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        }
    }
}

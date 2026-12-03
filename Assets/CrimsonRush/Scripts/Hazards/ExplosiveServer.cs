using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Servidor explosivo: se sobrecalienta cuando Crimson pasa junto a él y explota 2 s después.</summary>
    public class ExplosiveServer : MonoBehaviour
    {
        public float triggerDistance = 2.2f;
        public float fuse = 2f;
        public float radius = 2.4f;
        public float rearmTime = 6f;
        public SpriteRenderer sprite;
        public Sprite normalSprite;
        public Sprite overheatSprite;
        public Sprite debris;

        bool armed = true;

        void Update()
        {
            if (!armed) return;
            var p = PlayerController.Instance;
            if (!p) return;
            Vector2 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.x) < triggerDistance && d.y > -1f && d.y < 3.5f) StartCoroutine(Fuse());
        }

        IEnumerator Fuse()
        {
            armed = false;
            if (sprite && overheatSprite) sprite.sprite = overheatSprite;
            Sfx.Play("fuse", .6f, 0f);
            Fx.Text(transform.position + Vector3.up * 2.4f, "¡SOBRECALENTADO!", new Color(1f, .8f, .2f));
            float t = 0;
            Vector3 basePos = sprite ? sprite.transform.localPosition : Vector3.zero;
            while (t < fuse)
            {
                t += Time.deltaTime;
                float k = t / fuse;
                if (sprite)
                {
                    sprite.color = Color.Lerp(Color.white, new Color(1f, .35f, .25f), Mathf.Repeat(t * (4f + k * 12f), 1f) > .5f ? k : 0f);
                    sprite.transform.localPosition = basePos + (Vector3)(Random.insideUnitCircle * 0.04f * k);
                }
                yield return null;
            }
            Explode();
            if (sprite) { sprite.transform.localPosition = basePos; sprite.color = new Color(.35f, .35f, .4f); }
            yield return new WaitForSeconds(rearmTime);
            if (sprite) { sprite.color = Color.white; if (normalSprite) sprite.sprite = normalSprite; }
            armed = true;
        }

        void Explode()
        {
            Vector3 c = transform.position + Vector3.up * 1f;
            Sfx.At("explosion", c, 1f);
            Fx.Burst(c, new Color(1f, .7f, .2f), 22, 9f);
            Fx.Burst(c, new Color(1f, .3f, .1f), 14, 6f);
            Fx.Ring(c, new Color(1f, .6f, .2f, .9f), radius * 2f, .35f);
            Fx.Debris(c, debris, 5, .3f);
            CameraFollow.Instance?.Shake(.3f, .35f);
            var p = PlayerController.Instance;
            if (p && Vector2.Distance(p.Col.bounds.center, c) < radius) p.Hurt(1, c, true);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, .5f, 0, .5f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up, radius);
        }
    }
}

using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Maletín trampa: se pone nervioso cuando te acercas y "muerde" si pasas a su lado (daño + te frena).
    /// Se rompe de un golpe; se rearma a los pocos segundos si sigue entero.
    /// </summary>
    public class BriefcaseTrap : MonoBehaviour, IHittable
    {
        public SpriteRenderer sprite;
        public Sprite closedSprite, angrySprite, snapSprite;
        public Sprite debris;
        public float snapRange = 1.4f;
        public float rearm = 3f;

        bool busy, broken;
        Vector3 basePos;

        void Start() { if (sprite) basePos = sprite.transform.localPosition; }

        void Update()
        {
            if (busy || broken || !sprite) return;
            var p = PlayerController.Instance; if (!p) return;
            Vector2 d = p.transform.position - transform.position;
            bool level = Mathf.Abs(d.y) < 1.5f;
            if (level && Mathf.Abs(d.x) < snapRange) { StartCoroutine(Snap()); return; }
            bool near = level && Mathf.Abs(d.x) < 4f;
            sprite.sprite = near && angrySprite ? angrySprite : closedSprite;
            sprite.transform.localPosition = basePos + (near ? new Vector3(0, Mathf.Abs(Mathf.Sin(Time.time * 14f)) * .12f, 0) : Vector3.zero);
        }

        IEnumerator Snap()
        {
            busy = true;
            if (snapSprite) sprite.sprite = snapSprite;
            sprite.transform.localPosition = basePos + Vector3.up * .25f;
            Sfx.Play("snap", .9f);
            var p = PlayerController.Instance;
            if (p && Mathf.Abs(p.transform.position.x - transform.position.x) < snapRange + .2f)
            {
                if (p.Hurt(1, transform.position, false)) p.Stun(.6f);
            }
            yield return new WaitForSeconds(.4f);
            sprite.transform.localPosition = basePos;
            yield return new WaitForSeconds(rearm);
            if (!broken) { sprite.sprite = closedSprite; busy = false; }
        }

        public bool TakeHit(HitInfo hit)
        {
            if (broken) return false;
            broken = true;
            StopAllCoroutines();
            Sfx.Play("break", .7f);
            Fx.Debris(transform.position + Vector3.up * .5f, debris, 6, .35f);
            Fx.Burst(transform.position + Vector3.up * .5f, new Color(.6f, .4f, .25f), 10);
            Destroy(gameObject);
            return true;
        }
    }
}

using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Clon de sombra Wi-Fi de Kenji (Fase 2). Imita al real pero NO hace daño; se disuelve al golpearlo.
    /// Delata su naturaleza con pequeños "glitches" (parpadeos) — un jugador atento lo nota.
    /// </summary>
    public class KenjiClone : MonoBehaviour, IHittable
    {
        KenjiBoss owner;
        SpriteRenderer sr;
        AnimPlayer anim;
        int facing = 1;
        bool dissolving;
        float nextGlitch;

        public static KenjiClone Spawn(KenjiBoss owner, Vector3 pos)
        {
            var go = new GameObject("KenjiClone");
            go.layer = owner.gameObject.layer;
            go.transform.position = pos;
            var c = go.AddComponent<KenjiClone>();
            c.owner = owner;

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = owner.visual.localScale;
            c.sr = vis.AddComponent<SpriteRenderer>();
            c.sr.sprite = owner.sprite.sprite;
            c.sr.sortingOrder = owner.sprite.sortingOrder - 1;
            c.sr.sharedMaterial = owner.sprite.sharedMaterial;
            var a = vis.AddComponent<Animator>();
            a.runtimeAnimatorController = owner.visual.GetComponent<Animator>().runtimeAnimatorController;
            c.anim = vis.AddComponent<AnimPlayer>();

            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.0f, 2.0f); box.offset = new Vector2(0, 1.0f);

            Fx.Ring(pos + Vector3.up, new Color(.2f, .9f, 1f), 3f, .3f);
            c.anim.Play("exposed", true);
            c.Face();
            return c;
        }

        void Face()
        {
            var p = PlayerController.Instance; if (!p) return;
            facing = p.transform.position.x > transform.position.x ? 1 : -1;
            var t = sr.transform; var s = t.localScale; s.x = Mathf.Abs(s.x) * facing; t.localScale = s;
        }

        void Update()
        {
            if (dissolving || !sr) return;
            if (Time.time > nextGlitch)
            {
                nextGlitch = Time.time + Random.Range(0.5f, 1.2f);
                StartCoroutine(Glitch());
            }
        }

        IEnumerator Glitch()
        {
            var basePos = sr.transform.localPosition;
            for (int i = 0; i < 3; i++)
            {
                sr.color = new Color(.6f, 1f, 1f, .55f);
                sr.transform.localPosition = basePos + new Vector3(Random.Range(-.08f, .08f), 0, 0);
                yield return new WaitForSeconds(.03f);
                sr.color = Color.white;
                sr.transform.localPosition = basePos;
                yield return new WaitForSeconds(.03f);
            }
        }

        public void Attack() { if (!dissolving) StartCoroutine(AttackCo()); }

        IEnumerator AttackCo()
        {
            Face();
            float t = 0;
            anim.Play("run");
            var p = PlayerController.Instance;
            while (t < 1.0f && p && Mathf.Abs(p.transform.position.x - transform.position.x) > 1.8f)
            {
                t += Time.deltaTime;
                transform.position += Vector3.right * facing * 5.5f * Time.deltaTime;
                yield return null;
            }
            anim.Play("windup", true);
            yield return new WaitForSeconds(owner ? owner.slashWindup : .4f);
            anim.Play("slash", true);
            Sfx.Play("slash", .4f);
            t = 0;
            while (t < .22f) { t += Time.deltaTime; transform.position += Vector3.right * facing * 8f * Time.deltaTime; yield return null; }
            // no hace daño: sólo el Kenji real puede herir a Crimson
            anim.Play("stance");
        }

        public bool TakeHit(HitInfo hit)
        {
            if (dissolving) return false;
            Sfx.Play("virus_die", .7f);
            Fx.Text(transform.position + Vector3.up * 2.4f, "¡Era un clon!", new Color(.5f, 1f, 1f));
            Dissolve();
            return true;
        }

        public void Dissolve()
        {
            if (dissolving || !this) return;
            dissolving = true;
            StopAllCoroutines();
            StartCoroutine(DissolveCo());
        }

        IEnumerator DissolveCo()
        {
            Fx.Burst(transform.position + Vector3.up, new Color(.2f, .9f, 1f), 16, 6f);
            if (anim) anim.Play("tele", true);
            float t = 0;
            while (t < .35f && sr) { t += Time.deltaTime; sr.color = new Color(.4f, 1f, 1f, 1f - t / .35f); yield return null; }
            Destroy(gameObject);
        }
    }
}

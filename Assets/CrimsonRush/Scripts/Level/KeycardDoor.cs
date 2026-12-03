using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Puerta con lector: sólo se abre si tienes la credencial del nivel.</summary>
    public class KeycardDoor : MonoBehaviour
    {
        public Collider2D solid;
        public SpriteRenderer sprite;
        public SpriteRenderer lamp;
        bool open; float nextMsg;

        void Update()
        {
            if (open) return;
            var p = PlayerController.Instance; var gm = GameManager.Instance;
            if (!p || !gm) return;
            float d = Mathf.Abs(p.transform.position.x - transform.position.x);
            if (d < 2.2f && Mathf.Abs(p.transform.position.y - transform.position.y) < 3f)
            {
                if (gm.hasCredential) StartCoroutine(Open());
                else if (Time.time > nextMsg) { Sfx.Play("denied", .6f, 0f); HUD.Instance?.Flash("Puerta bloqueada · Necesitas la CREDENCIAL del nivel"); nextMsg = Time.time + 2.5f; }
            }
            if (lamp) lamp.color = gm.hasCredential ? new Color(.3f, 1f, .5f) : new Color(1f, .25f, .3f, .6f + .4f * Mathf.Sin(Time.time * 6f));
        }

        IEnumerator Open()
        {
            open = true;
            HUD.Instance?.Flash("Acceso concedido");
            Sfx.Play("pickup_key", .6f, 0f); Sfx.Play("door", .9f, 0f);
            if (lamp) lamp.color = new Color(.3f, 1f, .5f);
            Vector3 start = sprite ? sprite.transform.localPosition : Vector3.zero;
            float t = 0;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                if (sprite) sprite.transform.localPosition = start + Vector3.up * (t / .6f) * 3f;
                yield return null;
            }
            if (solid) solid.enabled = false;
            if (sprite) sprite.enabled = false;
        }
    }
}

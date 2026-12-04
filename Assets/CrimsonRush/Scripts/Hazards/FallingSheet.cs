using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Lámina del techo: cae cuando Crimson pasa por debajo. Una sombra en el suelo avisa dónde caerá.
    /// </summary>
    public class FallingSheet : MonoBehaviour
    {
        public SpriteRenderer sheet;
        public SpriteRenderer shadow;
        public float groundY;
        public float triggerAhead = 3.5f;
        public float warnTime = 0.6f;
        public float fallGravity = 40f;
        public float respawnTime = 4f;
        public Sprite debris;

        Vector3 home; bool busy;

        void Start()
        {
            if (sheet) home = sheet.transform.position;
            if (shadow) { shadow.transform.position = new Vector3(transform.position.x, groundY + 0.05f, 0); shadow.color = new Color(0, 0, 0, 0); }
        }

        void Update()
        {
            if (busy || !sheet) return;
            var p = PlayerController.Instance;
            if (!p) return;
            float dx = transform.position.x - p.transform.position.x;
            // se activa cuando Crimson se acerca (desde cualquier lado) y está por debajo
            if (Mathf.Abs(dx) < triggerAhead && p.transform.position.y < home.y && p.transform.position.y > groundY - 1.5f) StartCoroutine(Drop());
        }

        IEnumerator Drop()
        {
            busy = true;
            Sfx.At("sheet_creak", transform.position, .7f);
            float t = 0;
            Vector3 basePos = home;
            while (t < warnTime)
            {
                t += Time.deltaTime; float k = t / warnTime;
                if (shadow) { shadow.color = new Color(0, 0, 0, .6f * k); shadow.transform.localScale = new Vector3(.6f + .6f * k, 1, 1); }
                sheet.transform.position = basePos + new Vector3(Mathf.Sin(t * 60f) * .05f, 0, 0);
                yield return null;
            }
            float v = 0; Vector3 pos = basePos;
            bool hit = false;
            while (pos.y > groundY + 0.4f)
            {
                v += fallGravity * Time.deltaTime;
                pos.y -= v * Time.deltaTime;
                sheet.transform.position = pos;
                var pl = PlayerController.Instance;
                if (!hit && pl && pl.Col.bounds.Intersects(sheet.bounds)) { hit = pl.Hurt(1, pos, true); }
                yield return null;
            }
            pos.y = groundY + 0.4f; sheet.transform.position = pos;
            Sfx.At("sheet_land", pos, .9f);
            Fx.Debris(pos, debris, 5, .25f);
            Fx.Burst(pos, new Color(.6f, .7f, .9f), 10);
            CameraFollow.Instance?.Shake(.12f, .15f);
            if (shadow) shadow.color = new Color(0, 0, 0, 0);
            // queda en el suelo un momento y luego "reaparece" en el techo
            float f = 0; Color c0 = sheet.color;
            yield return new WaitForSeconds(1.2f);
            while (f < .5f) { f += Time.deltaTime; sheet.color = new Color(c0.r, c0.g, c0.b, 1f - f / .5f); yield return null; }
            yield return new WaitForSeconds(respawnTime);
            sheet.transform.position = basePos; sheet.color = c0;
            busy = false;
        }
    }
}

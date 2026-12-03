using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Compuerta del archivo: sólo se abre cuando todas las pilas de contratos están destruidas.</summary>
    public class ContractGate : MonoBehaviour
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
            if (lamp) lamp.color = gm.AllContractsDestroyed ? new Color(.3f, 1f, .5f) : new Color(1f, .25f, .3f, .6f + .4f * Mathf.Sin(Time.time * 6f));
            float d = Mathf.Abs(p.transform.position.x - transform.position.x);
            if (d < 2.4f && Mathf.Abs(p.transform.position.y - transform.position.y) < 3f)
            {
                if (gm.AllContractsDestroyed) StartCoroutine(Open());
                else if (Time.time > nextMsg)
                {
                    int left = gm.totalContracts - gm.contractsDestroyed;
                    Sfx.Play("denied", .6f, 0f);
                    HUD.Instance?.Flash($"Compuerta sellada · faltan {left} {gm.objectiveMissing}");
                    nextMsg = Time.time + 2.5f;
                }
            }
        }

        IEnumerator Open()
        {
            open = true;
            Sfx.Play("door", .9f, 0f);
            HUD.Instance?.Flash("Compuerta abierta");
            Vector3 start = sprite ? sprite.transform.localPosition : Vector3.zero;
            float t = 0;
            while (t < .7f)
            {
                t += Time.deltaTime;
                if (sprite) sprite.transform.localPosition = start + Vector3.up * (t / .7f) * 3f;
                yield return null;
            }
            if (solid) solid.enabled = false;
            if (sprite) sprite.enabled = false;
            if (lamp) lamp.enabled = false;
        }
    }
}

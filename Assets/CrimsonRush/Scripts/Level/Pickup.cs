using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Recolectables: Pluma Carmesí (+1 barra), Café (+1 corazón), Credencial, Constancia.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        public enum Kind { CrimsonFeather, Coffee, Credential, Constancia }
        public Kind kind;
        public float bobAmplitude = 0.15f;
        Vector3 basePos; float phase;

        void Start() { basePos = transform.position; phase = Random.value * 6f; GetComponent<Collider2D>().isTrigger = true; }

        void Update()
        {
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f + phase) * bobAmplitude;
            if (kind == Kind.CrimsonFeather) transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2f + phase) * 15f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!PlayerCheck.Is(other, out var p)) return;
            var gm = GameManager.Instance;
            switch (kind)
            {
                case Kind.CrimsonFeather:
                    Sfx.Play("pickup_feather", .7f, 0f); p.Meter.AddBar(); Fx.Text(transform.position, "+1 BARRA", new Color(1f, .35f, .4f)); break;
                case Kind.Coffee:
                    if (!p.Health.Heal(1)) { Fx.Text(transform.position, "Vida llena", Color.white); return; }
                    Sfx.Play("pickup_coffee", .8f, 0f); Fx.Text(transform.position, "+1 ♥", new Color(1f, .5f, .5f)); break;
                case Kind.Credential: Sfx.Play("pickup_key", .9f, 0f); gm?.GiveCredential(); break;
                case Kind.Constancia: Sfx.Play("pickup_secret", .9f, 0f); gm?.GiveConstancia(); break;
            }
            Fx.Burst(transform.position, kind == Kind.Coffee ? new Color(1f, .9f, .7f) : new Color(1f, .3f, .4f), 12);
            if (respawnTime > 0f) StartCoroutine(Respawn());
            else Destroy(gameObject);
        }

        [Tooltip("> 0: reaparece tras estos segundos (p. ej. plumas en la arena del jefe).")]
        public float respawnTime;

        IEnumerator Respawn()
        {
            var col = GetComponent<Collider2D>();
            var srs = GetComponentsInChildren<SpriteRenderer>();
            col.enabled = false;
            foreach (var s in srs) s.enabled = false;
            yield return new WaitForSeconds(respawnTime);
            foreach (var s in srs) s.enabled = true;
            col.enabled = true;
            Fx.Ring(transform.position, new Color(1f, .3f, .4f, .7f), 1.5f, .3f);
        }
    }
}

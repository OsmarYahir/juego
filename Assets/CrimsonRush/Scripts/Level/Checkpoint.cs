using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Punto de control: terminal que se enciende al pasar.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        public SpriteRenderer screen;
        bool active;

        void Start() { GetComponent<Collider2D>().isTrigger = true; if (screen) screen.color = new Color(.5f, .5f, .6f); }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (active || !PlayerCheck.Is(other, out _)) return;
            active = true;
            GameManager.Instance?.SetCheckpoint(transform.position);
            Sfx.Play("checkpoint", .7f, 0f);
            if (screen) screen.color = Color.white;
            Fx.Ring(transform.position + Vector3.up, new Color(.3f, 1f, 1f, .9f), 3f, .5f);
        }
    }
}

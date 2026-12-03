using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Cable con chispas: descarga eléctrica al contacto.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class SparkCable : MonoBehaviour
    {
        public SpriteRenderer sprite;
        float nextSpark;

        void Start() { GetComponent<Collider2D>().isTrigger = true; }

        void Update()
        {
            if (Time.time > nextSpark)
            {
                nextSpark = Time.time + Random.Range(0.15f, 0.6f);
                var b = GetComponent<Collider2D>().bounds;
                Fx.Burst(new Vector3(b.center.x, b.min.y + 0.2f), new Color(1f, .95f, .4f), 3, 3f);
                if (Random.value < .25f) Sfx.At("zap", transform.position, .18f);
                if (sprite) sprite.color = Random.value > .5f ? Color.white : new Color(1f, 1f, .7f);
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!PlayerCheck.Is(other, out var p)) return;
            if (p.Hurt(1, transform.position, true))
            {
                Sfx.Play("zap", .9f);
                Fx.Burst(p.transform.position + Vector3.up, new Color(1f, 1f, .4f), 14, 7f);
            }
        }
    }
}

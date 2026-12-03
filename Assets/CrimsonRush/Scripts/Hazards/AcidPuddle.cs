using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Charco corrosivo: daña y frena al pisarlo.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class AcidPuddle : MonoBehaviour
    {
        float bubble;
        void Start() { GetComponent<Collider2D>().isTrigger = true; }

        void Update()
        {
            bubble -= Time.deltaTime;
            if (bubble > 0f) return;
            bubble = Random.Range(.3f, .8f);
            var b = GetComponent<Collider2D>().bounds;
            Fx.Burst(new Vector3(Random.Range(b.min.x, b.max.x), b.max.y), new Color(.6f, 1f, .2f, .8f), 1, 1.5f);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!PlayerCheck.Is(other, out var p)) return;
            if (p.Hurt(1, transform.position + Vector3.down, true))
            {
                Sfx.Play("acid", .9f);
                Fx.Burst(p.transform.position, new Color(.6f, 1f, .2f), 12, 6f);
            }
            p.ApplySlow(1f);
        }
    }
}

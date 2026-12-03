using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Plataforma elevadora: sube y baja entre pisos con una pausa en cada extremo.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Elevator : MonoBehaviour
    {
        public float travel = 5f;
        public float speed = 2.2f;
        public float pause = 1f;

        Rigidbody2D rb;
        float minY, maxY, wait;
        int dir = 1;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            minY = transform.position.y; maxY = minY + travel;
        }

        void FixedUpdate()
        {
            if (wait > 0f) { wait -= Time.fixedDeltaTime; rb.linearVelocity = Vector2.zero; return; }
            float y = rb.position.y + dir * speed * Time.fixedDeltaTime;
            if (y >= maxY) { y = maxY; dir = -1; wait = pause; }
            else if (y <= minY) { y = minY; dir = 1; wait = pause; }
            rb.MovePosition(new Vector2(rb.position.x, y));
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * travel);
        }
    }
}

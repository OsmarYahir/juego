using System.Collections.Generic;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Silla ejecutiva (vehículo del Nivel 2). Pulsa E a su lado para montarla: se desliza a toda velocidad
    /// sobre el mármol embistiendo guardias y objetos; fuera del mármol se frena. E para bajar.
    /// </summary>
    public class ExecutiveChair : MonoBehaviour
    {
        public static readonly List<ExecutiveChair> All = new List<ExecutiveChair>();

        public SpriteRenderer sprite;
        public float speed = 15f;
        public float accel = 22f;
        public float brake = 30f;
        public float floorFriction = 7f;
        public float launchSpeed = 9f;
        public float seatHeight = 0.55f;

        public PlayerController Rider { get; private set; }
        int baseOrder;
        float dustTimer;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { if (sprite) baseOrder = sprite.sortingOrder; }

        public void Attach(PlayerController p)
        {
            Rider = p;
            transform.SetParent(p.transform, false);
            transform.localPosition = Vector3.zero;
            if (sprite) { sprite.sortingOrder = 11; sprite.color = Color.white; }
        }

        public void Detach(bool crashed)
        {
            var p = Rider;
            Rider = null;
            transform.SetParent(null, true);
            if (p) transform.position = new Vector3(p.transform.position.x, p.transform.position.y, 0f);
            transform.rotation = Quaternion.identity;
            if (sprite) sprite.sortingOrder = baseOrder;
            if (crashed) Fx.Burst(transform.position + Vector3.up * .6f, new Color(.8f, .8f, .9f), 10, 5f);
        }

        void Update()
        {
            if (!sprite) return;
            if (Rider)
            {
                sprite.flipX = Rider.Facing < 0;
                float vx = Mathf.Abs(Rider.Body.linearVelocity.x);
                dustTimer -= Time.deltaTime;
                if (vx > 6f && Rider.Grounded && dustTimer <= 0f)
                {
                    dustTimer = .06f;
                    Fx.Burst(transform.position + new Vector3(-Rider.Facing * .6f, .1f), new Color(.9f, .85f, .75f, .7f), 2, 2f);
                }
            }
            else
            {
                // brilla cuando Crimson está cerca para indicar que se puede montar
                var p = PlayerController.Instance;
                bool near = p && Vector2.Distance(p.transform.position, transform.position) < 1.8f;
                sprite.color = near ? Color.Lerp(Color.white, new Color(1f, .9f, .5f), .5f + .5f * Mathf.Sin(Time.time * 8f)) : Color.white;
                if (near && Time.frameCount % 90 == 0) Fx.Text(transform.position + Vector3.up * 2f, "E", new Color(1f, .9f, .4f));
            }
        }
    }
}

using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Tubo que gotea ácido: suelta gotas a intervalos que dañan al tocar a Crimson.</summary>
    public class AcidDrip : MonoBehaviour
    {
        public Sprite dropSprite;
        public float interval = 1.4f;
        public float offset;
        public Vector2 spawnLocal = new Vector2(0f, -0.9f);
        float timer;

        void Start() { timer = offset; }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval;
            var go = new GameObject("GotaAcido");
            go.transform.position = transform.position + (Vector3)spawnLocal;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dropSprite ? dropSprite : Fx.Dot; sr.sortingOrder = 14;
            if (!dropSprite) sr.color = new Color(.6f, 1f, .2f);
            go.transform.localScale = Vector3.one * .4f;
            go.AddComponent<AcidDrop>();
        }

        class AcidDrop : MonoBehaviour
        {
            float vy; float life = 4f;
            void Update()
            {
                life -= Time.deltaTime;
                vy -= 25f * Time.deltaTime;
                transform.position += Vector3.up * vy * Time.deltaTime;
                var p = PlayerController.Instance;
                if (p && p.Col.bounds.Contains(new Vector3(transform.position.x, transform.position.y, p.Col.bounds.center.z)))
                {
                    if (p.Hurt(1, transform.position, true)) Sfx.Play("acid", .8f);
                    Splash(); return;
                }
                var hit = Physics2D.OverlapPoint(transform.position, Layers.SolidMask);
                if ((hit && !hit.isTrigger) || life <= 0f) Splash();
            }
            void Splash()
            {
                Fx.Burst(transform.position, new Color(.6f, 1f, .2f), 5, 2.5f);
                Destroy(gameObject);
            }
        }
    }
}

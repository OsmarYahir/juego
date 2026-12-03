using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Trituradora: daña y frena al tocarla; tritura papeles sin parar.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Shredder : MonoBehaviour
    {
        public SpriteRenderer sprite;
        public Sprite idleSprite;
        public Sprite activeSprite;
        public Sprite paper;
        float frameTimer, paperTimer;
        bool frame;

        void Start() { GetComponent<Collider2D>().isTrigger = true; }

        void Update()
        {
            frameTimer -= Time.deltaTime;
            if (frameTimer <= 0f && sprite)
            {
                frameTimer = .12f; frame = !frame;
                sprite.sprite = frame && activeSprite ? activeSprite : (idleSprite ? idleSprite : sprite.sprite);
            }
            paperTimer -= Time.deltaTime;
            if (paperTimer <= 0f)
            {
                paperTimer = Random.Range(.5f, 1.2f);
                Fx.Debris(transform.position + Vector3.up * .3f, paper, 1, .18f);
                if (Random.value < .3f) Sfx.At("shredder", transform.position, .25f);
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!PlayerCheck.Is(other, out var p)) return;
            if (p.Hurt(1, transform.position, true))
            {
                Sfx.Play("shredder", .9f);
                Fx.Burst(p.transform.position + Vector3.up, new Color(1f, 1f, 1f), 10, 5f);
            }
            p.ApplySlow(1f);
        }
    }
}

using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Pila de contratos de venta del campus (objetivo del Nivel 2). Cualquier ataque la daña.</summary>
    public class ContractPile : MonoBehaviour, IHittable
    {
        public int hp = 3;
        public SpriteRenderer sprite;
        public Sprite paper;
        bool done;
        Vector3 basePos;
        float shake;

        void Start() { if (sprite) basePos = sprite.transform.localPosition; }

        public bool TakeHit(HitInfo hit)
        {
            if (done) return false;
            hp -= hit.kind == HitKind.Dash ? 3 : hit.damage;
            shake = .25f;
            Fx.Debris(transform.position + Vector3.up, paper, 3, .35f);
            Sfx.Play("paper", .7f);
            if (hp <= 0) Destroyed();
            return true;
        }

        void Destroyed()
        {
            done = true;
            Fx.Debris(transform.position + Vector3.up, paper, 12, .4f);
            Fx.Burst(transform.position + Vector3.up, new Color(1f, .9f, .6f), 16, 7f);
            Fx.Text(transform.position + Vector3.up * 2.5f, "¡CONTRATO ANULADO!", new Color(1f, .85f, .3f));
            Sfx.Play("contract_destroy", 1f, 0f);
            CameraFollow.Instance?.Shake(.15f, .2f);
            GameManager.Instance?.DestroyContract();
            Destroy(gameObject);
        }

        void Update()
        {
            if (!sprite || shake <= 0f) return;
            shake -= Time.deltaTime;
            sprite.transform.localPosition = basePos + (Vector3)(Random.insideUnitCircle * .06f * (shake / .25f));
            if (shake <= 0f) sprite.transform.localPosition = basePos;
        }
    }
}

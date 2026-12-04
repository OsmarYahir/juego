using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Derrumbe de la torre (fase 3 de Vipera): un frente de escombros avanza por la azotea detrás de Crimson.
    /// Nunca se queda muy lejos (te alcanza si te quedas atrás) y si te toca, caes.
    /// </summary>
    public class TowerCollapse : MonoBehaviour
    {
        public float floorY, ceilY;
        [Tooltip("Velocidad normal mientras Vipera huye.")]
        public float baseSpeed = 2.2f;
        [Tooltip("Velocidad mientras peleas con Vipera acorralada al final.")]
        public float cornerSpeed = 0f;
        [Tooltip("Velocidad al escapar tras vencer a Vipera.")]
        public float escapeSpeed = 3.5f;
        [Tooltip("Distancia máxima detrás de Crimson (si está más lejos, acelera para alcanzarla).")]
        public float maxGap = 16f;
        [Tooltip("Mientras peleas con Vipera, el derrumbe no pasa de esta x (te deja espacio para pelear).")]
        public float holdX = float.MaxValue;
        public Sprite[] rubble = new Sprite[0];
        public SpriteRenderer wall;

        public enum Mode { Off, Chase, Corner, Escape }
        public Mode mode = Mode.Off;

        float startX, rumble, debris;
        Transform front;
        SpriteRenderer[] chunks = new SpriteRenderer[0];

        void Start()
        {
            startX = transform.position.x;
            front = new GameObject("frente").transform; front.SetParent(transform, false);
            int n = Mathf.Max(1, Mathf.CeilToInt((ceilY - floorY + 2f) / 1.6f));
            chunks = new SpriteRenderer[n];
            for (int i = 0; i < n; i++)
            {
                var sr = new GameObject("escombro").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(front, false);
                sr.sprite = rubble.Length > 0 ? rubble[i % rubble.Length] : Fx.Dot;
                sr.sortingOrder = 30;
                if (sr.sprite) { float k = 2.2f / Mathf.Max(.1f, sr.sprite.bounds.size.x); sr.transform.localScale = new Vector3(k, k, 1); }
                sr.transform.localPosition = new Vector3(-.4f, i * 1.6f - 1f, 0);
                chunks[i] = sr;
            }
            SetVisible(false);
        }

        void SetVisible(bool on)
        {
            if (wall) wall.enabled = on;
            foreach (var c in chunks) if (c) c.enabled = on;
        }

        public void Begin()
        {
            mode = Mode.Chase;
            SetVisible(true);
            Sfx.Play("collapse", 1f, 0f);
            CameraFollow.Instance?.Shake(.25f, .06f);
        }

        public void ResetCollapse()
        {
            mode = Mode.Off;
            transform.position = new Vector3(startX, transform.position.y, 0);
            SetVisible(false);
        }

        void Update()
        {
            if (mode == Mode.Off) return;
            var p = PlayerController.Instance;
            float x = transform.position.x;
            float speed = mode == Mode.Chase ? baseSpeed : mode == Mode.Corner ? cornerSpeed : escapeSpeed;
            if (p && p.transform.position.x - x > maxGap && mode == Mode.Chase) speed = Mathf.Max(speed, 5f);   // no se queda muy atrás
            x += speed * Time.deltaTime;
            if (mode != Mode.Escape) x = Mathf.Min(x, holdX);
            transform.position = new Vector3(x, transform.position.y, 0);

            // temblor, ruido y escombros que caen delante del frente
            rumble -= Time.deltaTime; debris -= Time.deltaTime;
            if (rumble <= 0f) { rumble = 1.4f; Sfx.Play("rumble", .5f, .1f); }
            if (debris <= 0f)
            {
                debris = .08f;
                Fx.Burst(new Vector3(x + Random.Range(-.5f, 2.5f), ceilY - .3f, 0), new Color(.5f, .3f, .35f), 2, 4f);
                if (rubble.Length > 0 && Random.value < .25f) Fx.Debris(new Vector3(x + Random.Range(0f, 3f), ceilY - .5f, 0), rubble[Random.Range(0, rubble.Length)], 1, .25f);
            }
            for (int i = 0; i < chunks.Length; i++)
                if (chunks[i]) chunks[i].transform.localPosition = new Vector3(-.4f + Mathf.Sin(Time.time * 9f + i) * .12f, i * 1.6f - 1f, 0);

            // ¿alcanzó a Crimson?
            if (p && p.State != PlayerState.Dead)
            {
                float py = p.transform.position.y;
                if (py > floorY - 2.5f && py < ceilY + 1f && p.transform.position.x < x + .4f)
                {
                    Fx.Text(p.transform.position + Vector3.up * 2f, "¡TE ALCANZÓ EL DERRUMBE!", new Color(1f, .5f, .4f));
                    GameManager.Instance?.ForceDeath();
                }
            }
        }
    }
}

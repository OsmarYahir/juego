using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Efectos visuales baratos creados por código (sin prefabs).</summary>
    public static class Fx
    {
        static Sprite dot, ring;
        static Runner runner;

        class Runner : MonoBehaviour { }

        static Runner R
        {
            get
            {
                if (!runner) { var go = new GameObject("[Fx]"); runner = go.AddComponent<Runner>(); }
                return runner;
            }
        }

        public static Sprite Dot
        {
            get
            {
                if (!dot)
                {
                    var t = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                    for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(8, 8));
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(8f - d)));
                    }
                    t.Apply();
                    dot = Sprite.Create(t, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f), 32);
                }
                return dot;
            }
        }

        static Sprite Ring_
        {
            get
            {
                if (!ring)
                {
                    const int N = 64;
                    var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(N / 2, N / 2));
                        float a = Mathf.Clamp01(1f - Mathf.Abs(d - 28f) / 3f);
                        t.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                    t.Apply();
                    ring = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 64);
                }
                return ring;
            }
        }

        static SpriteRenderer Make(string name, Sprite s, Vector3 pos, Color c, int order = 50)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.color = c; sr.sortingOrder = order;
            return sr;
        }

        public static void Ring(Vector3 pos, Color c, float size = 2.2f, float time = 0.3f)
        {
            var sr = Make("fx_ring", Ring_, pos, c);
            R.StartCoroutine(Animate(sr, time, size * 0.3f, size, Vector2.zero, 0f));
        }

        public static void Burst(Vector3 pos, Color c, int count = 10, float speed = 6f)
        {
            for (int i = 0; i < count; i++)
            {
                var sr = Make("fx_spark", Dot, pos, c);
                float a = Random.Range(0f, Mathf.PI * 2f);
                var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(speed * .4f, speed);
                R.StartCoroutine(Animate(sr, Random.Range(.25f, .5f), .35f, .05f, vel, 12f));
            }
        }

        /// <summary>Trozos de un sprite (escombros) que salen volando.</summary>
        public static void Debris(Vector3 pos, Sprite s, int count = 6, float scale = 0.35f)
        {
            if (!s) { Burst(pos, new Color(.3f, .35f, .5f), count * 2); return; }
            for (int i = 0; i < count; i++)
            {
                var sr = Make("fx_debris", s, pos + (Vector3)Random.insideUnitCircle * .4f, Color.white);
                var vel = new Vector2(Random.Range(-6f, 6f), Random.Range(3f, 9f));
                sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
                R.StartCoroutine(Animate(sr, Random.Range(.5f, .9f), scale, scale * .6f, vel, 25f, Random.Range(-540f, 540f)));
            }
        }

        public static void Ghost(SpriteRenderer src, Color c)
        {
            var sr = Make("fx_ghost", src.sprite, src.transform.position, c, src.sortingOrder - 1);
            sr.transform.localScale = src.transform.lossyScale;
            sr.transform.rotation = src.transform.rotation;
            sr.flipX = src.flipX;
            R.StartCoroutine(FadeOut(sr, 0.22f));
        }

        public static void Flash(SpriteRenderer sr, Color c, float t)
        {
            if (sr) R.StartCoroutine(FlashCo(sr, c, t));
        }

        public static void Text(Vector3 pos, string text, Color c)
        {
            HUD.Instance?.WorldPopup(pos, text, c);
        }

        static IEnumerator Animate(SpriteRenderer sr, float life, float s0, float s1, Vector2 vel, float gravity, float spin = 0f)
        {
            float t = 0f; Color c0 = sr.color;
            while (t < life && sr)
            {
                t += Time.deltaTime; float k = t / life;
                vel.y -= gravity * Time.deltaTime;
                sr.transform.position += (Vector3)(vel * Time.deltaTime);
                sr.transform.Rotate(0, 0, spin * Time.deltaTime);
                float s = Mathf.Lerp(s0, s1, k);
                sr.transform.localScale = new Vector3(s, s, 1);
                var c = c0; c.a = c0.a * (1f - k); sr.color = c;
                yield return null;
            }
            if (sr) Object.Destroy(sr.gameObject);
        }

        static IEnumerator FadeOut(SpriteRenderer sr, float life)
        {
            float t = 0f; Color c0 = sr.color;
            while (t < life && sr)
            {
                t += Time.deltaTime;
                var c = c0; c.a = c0.a * (1f - t / life); sr.color = c;
                yield return null;
            }
            if (sr) Object.Destroy(sr.gameObject);
        }

        static IEnumerator FlashCo(SpriteRenderer sr, Color c, float t)
        {
            Color orig = sr.color;
            sr.color = c;
            yield return new WaitForSeconds(t);
            if (sr) sr.color = orig;
        }
    }
}

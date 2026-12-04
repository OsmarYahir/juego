using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CrimsonRush
{
    /// <summary>Destello blanco a pantalla completa (flash del dron de prensa) y destellos de color (fases del jefe).</summary>
    public class ScreenFlash : MonoBehaviour
    {
        static ScreenFlash inst;
        Image img;
        Coroutine co;

        static ScreenFlash I
        {
            get
            {
                if (inst) return inst;
                var go = new GameObject("[ScreenFlash]", typeof(Canvas), typeof(CanvasScaler));
                var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 500;
                var imgGo = new GameObject("flash", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(go.transform, false);
                var rt = (RectTransform)imgGo.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                inst = go.AddComponent<ScreenFlash>();
                inst.img = imgGo.GetComponent<Image>();
                inst.img.raycastTarget = false;
                inst.img.color = new Color(1, 1, 1, 0);
                return inst;
            }
        }

        /// <summary>Nubla la pantalla (blanco casi opaco) durante 'seconds' y se desvanece.</summary>
        public static void Blind(float seconds) => I.Play(new Color(1f, 1f, .95f), .92f, seconds);

        public static void Pulse(Color c, float alpha = .5f, float seconds = .3f) => I.Play(c, alpha, seconds);

        void Play(Color c, float alpha, float seconds)
        {
            if (co != null) StopCoroutine(co);
            co = StartCoroutine(Run(c, alpha, seconds));
        }

        IEnumerator Run(Color c, float alpha, float seconds)
        {
            float hold = seconds * .55f, t = 0;
            img.color = new Color(c.r, c.g, c.b, alpha);
            yield return new WaitForSeconds(hold);
            float fade = Mathf.Max(.05f, seconds - hold);
            while (t < fade) { t += Time.deltaTime; img.color = new Color(c.r, c.g, c.b, alpha * (1f - t / fade)); yield return null; }
            img.color = new Color(c.r, c.g, c.b, 0f);
        }
    }
}

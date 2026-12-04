using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CrimsonRush
{
    /// <summary>HUD construido por código (uGUI): corazones, Medidor Carmesí, objetos del nivel, mensajes y barra del jefe.</summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        [Header("Iconos (los asigna el constructor del nivel)")]
        public Sprite heart;
        public Sprite heartEmpty;
        public Sprite credential;
        public Sprite cage;
        public Sprite constancia;
        public Sprite feather;

        static readonly Color Crimson = new Color(0.86f, 0.1f, 0.2f);
        static readonly Color Cyan = new Color(0.25f, 0.92f, 1f);
        static readonly Color Panel = new Color(0.04f, 0.06f, 0.14f, 0.75f);

        Font font;
        RectTransform root;
        readonly List<Image> hearts = new List<Image>();
        readonly Image[] barFill = new Image[3];
        Image progress, rushFill, credIcon, constIcon, fade, bossFill;
        Text studentsText, flashText, bannerTitle, bannerSub, hintText, rushText, bossName, resultsTitle, resultsBody;
        GameObject hintBox, bossBox, resultsBox, rushBox, contractsBox;
        Text contractsText;
        CanvasGroup flashGroup, bannerGroup;
        float flashUntil, bannerUntil;

        void Awake()
        {
            Instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        void Start()
        {
            var pl = PlayerController.Instance;
            if (pl)
            {
                pl.Meter.Changed += Refresh;
                pl.Health.Changed += Refresh;
                pl.Meter.RushStarted += () => Flash("¡MODO RUSH!  Daño x2 · inmune al frenado");
            }
            Refresh();
        }

        // ------------------------------------------------------------ construcción
        void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo.GetComponent<RectTransform>();

            // --- panel superior izquierdo
            var left = Box("Estado", root, new Vector2(0, 1), new Vector2(24, -24), new Vector2(430, 150), Panel);
            for (int i = 0; i < 3; i++)
            {
                var h = Img("Corazon" + i, left, heart, Color.white);
                Place(h.rectTransform, new Vector2(0, 1), new Vector2(18 + i * 62, -14), new Vector2(54, 50));
                hearts.Add(h);
            }
            var lbl = Label("lblMedidor", left, "MEDIDOR CARMESÍ", 20, TextAnchor.UpperLeft, Cyan);
            Place(lbl.rectTransform, new Vector2(0, 1), new Vector2(18, -72), new Vector2(300, 26));
            for (int i = 0; i < 3; i++)
            {
                var bg = Img("Barra" + i, left, null, new Color(0.12f, 0.14f, 0.25f));
                Place(bg.rectTransform, new Vector2(0, 1), new Vector2(18 + i * 132, -100), new Vector2(124, 26));
                var outline = bg.gameObject.AddComponent<Outline>(); outline.effectColor = Color.black; outline.effectDistance = new Vector2(3, -3);
                var f = Img("Relleno", bg.rectTransform, null, Crimson);
                Stretch(f.rectTransform, 3);
                f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 0;
                if (!f.sprite) f.sprite = WhiteSprite();
                barFill[i] = f;
            }
            var pbg = Img("Progreso", left, null, new Color(0.1f, 0.1f, 0.18f));
            Place(pbg.rectTransform, new Vector2(0, 1), new Vector2(18, -132), new Vector2(388, 8));
            progress = Img("Relleno", pbg.rectTransform, WhiteSprite(), new Color(1f, .55f, .6f));
            Stretch(progress.rectTransform, 0);
            progress.type = Image.Type.Filled; progress.fillMethod = Image.FillMethod.Horizontal;

            // --- Rush
            var rb = Box("Rush", root, new Vector2(0, 1), new Vector2(24, -184), new Vector2(430, 44), new Color(0.5f, 0.02f, 0.08f, 0.85f));
            rushBox = rb.gameObject;
            rushFill = Img("Tiempo", rb, WhiteSprite(), new Color(1f, .3f, .35f, .8f));
            Stretch(rushFill.rectTransform, 4); rushFill.type = Image.Type.Filled; rushFill.fillMethod = Image.FillMethod.Horizontal;
            rushText = Label("txt", rb, "MODO RUSH", 26, TextAnchor.MiddleCenter, Color.white);
            Stretch(rushText.rectTransform, 0);
            rushBox.SetActive(false);

            // --- panel superior derecho
            var right = Box("Objetos", root, new Vector2(1, 1), new Vector2(-24, -24), new Vector2(330, 84), Panel);
            credIcon = Img("Credencial", right, credential, Color.white);
            Place(credIcon.rectTransform, new Vector2(0, 1), new Vector2(14, -12), new Vector2(76, 58));
            var cageIcon = Img("Jaula", right, cage, Color.white);
            Place(cageIcon.rectTransform, new Vector2(0, 1), new Vector2(110, -8), new Vector2(54, 66));
            studentsText = Label("Estudiantes", right, "0/3", 30, TextAnchor.MiddleLeft, Color.white);
            Place(studentsText.rectTransform, new Vector2(0, 1), new Vector2(168, -12), new Vector2(80, 58));
            constIcon = Img("Constancia", right, constancia, Color.white);
            Place(constIcon.rectTransform, new Vector2(0, 1), new Vector2(246, -12), new Vector2(68, 58));

            // --- objetivo de contratos (Nivel 2)
            var cb = Box("Contratos", root, new Vector2(1, 1), new Vector2(-24, -118), new Vector2(330, 48), Panel);
            contractsBox = cb.gameObject;
            contractsText = Label("txt", cb, "CONTRATOS 0/0", 26, TextAnchor.MiddleCenter, new Color(1f, .85f, .4f));
            Stretch(contractsText.rectTransform, 4);
            contractsBox.SetActive(false);

            // --- mensajes
            flashText = Label("Flash", root, "", 36, TextAnchor.MiddleCenter, Color.white);
            Place(flashText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(1400, 60));
            flashGroup = flashText.gameObject.AddComponent<CanvasGroup>(); flashGroup.alpha = 0;
            AddShadow(flashText);

            var banner = Box("Banner", root, new Vector2(.5f, .5f), new Vector2(0, 140), new Vector2(1300, 170), new Color(0.03f, 0.05f, 0.12f, 0.88f));
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>(); bannerGroup.alpha = 0;
            bannerTitle = Label("Titulo", banner, "", 54, TextAnchor.UpperCenter, Cyan);
            Place(bannerTitle.rectTransform, new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(1260, 70));
            bannerSub = Label("Sub", banner, "", 28, TextAnchor.UpperCenter, Color.white);
            Place(bannerSub.rectTransform, new Vector2(.5f, 1), new Vector2(0, -92), new Vector2(1240, 74));

            var hb = Box("Pista", root, new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(1200, 90), Panel);
            hintBox = hb.gameObject;
            hintText = Label("txt", hb, "", 30, TextAnchor.MiddleCenter, Color.white);
            Stretch(hintText.rectTransform, 12);
            hintBox.SetActive(false);

            // --- jefe
            var bb = Box("Jefe", root, new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(820, 70), Panel);
            bossBox = bb.gameObject;
            bossName = Label("Nombre", bb, "KENJI · EL ZORRO NINJA", 24, TextAnchor.UpperCenter, new Color(1f, .6f, .25f));
            Place(bossName.rectTransform, new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(800, 28));
            var bbg = Img("Fondo", bb, WhiteSprite(), new Color(.1f, .1f, .2f));
            Place(bbg.rectTransform, new Vector2(.5f, 1), new Vector2(0, -38), new Vector2(780, 22));
            bossFill = Img("Vida", bbg.rectTransform, WhiteSprite(), new Color(1f, .5f, .15f));
            Stretch(bossFill.rectTransform, 2); bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal;
            bossBox.SetActive(false);

            // --- resultados
            var res = Box("Resultados", root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 640), new Color(0.03f, 0.05f, 0.12f, 0.95f));
            resultsBox = res.gameObject;
            resultsTitle = Label("Titulo", res, "", 52, TextAnchor.UpperCenter, Cyan);
            Place(resultsTitle.rectTransform, new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(960, 80));
            resultsBody = Label("Cuerpo", res, "", 34, TextAnchor.UpperCenter, Color.white);
            Place(resultsBody.rectTransform, new Vector2(.5f, 1), new Vector2(0, -140), new Vector2(900, 480));
            resultsBox.SetActive(false);

            fade = Img("Fundido", root, WhiteSprite(), new Color(0, 0, 0, 0));
            Stretch(fade.rectTransform, 0); fade.raycastTarget = false;
        }

        // ------------------------------------------------------------ API
        public void Refresh()
        {
            var pl = PlayerController.Instance;
            var gm = GameManager.Instance;
            if (pl)
            {
                for (int i = 0; i < hearts.Count; i++)
                {
                    bool full = i < pl.Health.Hearts;
                    hearts[i].sprite = full ? heart : (heartEmpty ? heartEmpty : heart);
                    hearts[i].color = full || heartEmpty ? Color.white : new Color(.25f, .25f, .3f);
                }
                for (int i = 0; i < 3; i++) barFill[i].fillAmount = pl.Meter.RushActive || i < pl.Meter.Bars ? 1f : 0f;
                progress.fillAmount = pl.Meter.Progress;
            }
            if (gm)
            {
                credIcon.color = gm.hasCredential ? Color.white : new Color(1, 1, 1, .18f);
                constIcon.color = gm.hasConstancia ? Color.white : new Color(1, 1, 1, .18f);
                studentsText.text = $"{gm.rescuedStudents}/{gm.totalStudents}";
                contractsBox.SetActive(gm.totalContracts > 0);
                contractsText.text = gm.AllContractsDestroyed ? gm.objectiveDone : $"{gm.objectiveLabel} {gm.contractsDestroyed}/{gm.totalContracts}";
            }
        }

        public void Flash(string msg, float time = 2.2f)
        {
            if (!flashText) return;
            flashText.text = msg; flashUntil = Time.time + time;
        }

        public void Banner(string title, string sub, float time = 3.5f)
        {
            if (!bannerTitle) return;
            bannerTitle.text = title; bannerSub.text = sub; bannerUntil = Time.time + time;
        }

        public void ShowHint(string text) { hintText.text = text; hintBox.SetActive(true); }
        public void HideHint() { hintBox.SetActive(false); }

        public void BossBar(bool show, float value01 = 1f, string name = null)
        {
            bossBox.SetActive(show);
            bossFill.fillAmount = value01;
            if (name != null) bossName.text = name;
        }

        public void ShowResults(string title, string body)
        {
            resultsTitle.text = title; resultsBody.text = body; resultsBox.SetActive(true);
            // textos largos (final del juego) se encogen para caber en el recuadro
            resultsBody.resizeTextForBestFit = true; resultsBody.resizeTextMinSize = 16; resultsBody.resizeTextMaxSize = 34;
            resultsTitle.resizeTextForBestFit = true; resultsTitle.resizeTextMinSize = 24; resultsTitle.resizeTextMaxSize = 52;
            BossBar(false);
        }

        public Coroutine Fade(float to, float time) => StartCoroutine(FadeCo(to, time));

        IEnumerator FadeCo(float to, float time)
        {
            float from = fade.color.a, t = 0;
            while (t < time) { t += Time.unscaledDeltaTime; fade.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / time)); yield return null; }
            fade.color = new Color(0, 0, 0, to);
        }

        public void WorldPopup(Vector3 world, string text, Color c) { StartCoroutine(PopupCo(world, text, c)); }

        IEnumerator PopupCo(Vector3 world, string text, Color c)
        {
            var t = Label("popup", root, text, 30, TextAnchor.MiddleCenter, c);
            AddShadow(t);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.sizeDelta = new Vector2(400, 50);
            float life = 0.9f, k = 0;
            while (k < life)
            {
                k += Time.deltaTime;
                var cam = Camera.main;
                if (cam)
                {
                    Vector2 sp = cam.WorldToScreenPoint(world + Vector3.up * (k * 1.2f));
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var lp);
                    t.rectTransform.anchoredPosition = lp + root.sizeDelta * 0.5f;
                }
                var cc = c; cc.a = 1f - k / life; t.color = cc;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        void Update()
        {
            if (flashGroup) flashGroup.alpha = Mathf.MoveTowards(flashGroup.alpha, Time.time < flashUntil ? 1f : 0f, Time.deltaTime * 4f);
            if (bannerGroup) bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, Time.time < bannerUntil ? 1f : 0f, Time.deltaTime * 3f);
            var pl = PlayerController.Instance;
            if (pl)
            {
                progress.fillAmount = pl.Meter.Progress;
                bool rush = pl.Meter.RushActive;
                if (rushBox.activeSelf != rush) rushBox.SetActive(rush);
                if (rush)
                {
                    rushFill.fillAmount = pl.Meter.RushRemaining01;
                    float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f);
                    for (int i = 0; i < 3; i++) barFill[i].color = Color.Lerp(Crimson, new Color(1f, .75f, .3f), p);
                }
                else for (int i = 0; i < 3; i++) barFill[i].color = Crimson;
            }
        }

        // ------------------------------------------------------------ helpers uGUI
        static Sprite white;
        static Sprite WhiteSprite()
        {
            if (!white)
            {
                var t = new Texture2D(4, 4); var px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = Color.white; t.SetPixels(px); t.Apply();
                white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f));
            }
            return white;
        }

        RectTransform Box(string n, RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var img = Img(n, parent, WhiteSprite(), c);
            Place(img.rectTransform, anchor, pos, size);
            var o = img.gameObject.AddComponent<Outline>(); o.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, .5f); o.effectDistance = new Vector2(2, -2);
            return img.rectTransform;
        }

        Image Img(string n, Transform parent, Sprite s, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var i = go.GetComponent<Image>(); i.sprite = s; i.color = c; i.preserveAspect = s != null && s != white; i.raycastTarget = false;
            return i;
        }

        Text Label(string n, Transform parent, string text, int size, TextAnchor a, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.alignment = a; t.color = c; t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        static void AddShadow(Text t) { var s = t.gameObject.AddComponent<Outline>(); s.effectColor = Color.black; s.effectDistance = new Vector2(2, -2); }

        static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
        }

        static void Stretch(RectTransform r, float pad)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f);
            r.offsetMin = new Vector2(pad, pad); r.offsetMax = new Vector2(-pad, -pad);
        }
    }
}

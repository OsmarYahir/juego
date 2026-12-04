using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrimsonRush
{
    /// <summary>
    /// Estado del nivel: checkpoints, credencial, estudiantes rescatados, Constancia, contratos, respawn,
    /// final del nivel (rango C–S) y paso al siguiente nivel.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Nivel")]
        public string levelName = "Nivel 1 · Edificio de TICs";
        public string objective = "Restablece la red del campus";
        public string victoryTitle = "¡RED DEL CAMPUS RESTABLECIDA!";
        [TextArea] public string constanciaText = "\"Expediente R-01: la Rectora Vipera ordenó cortar la red del campus la noche del apagón...\"";
        [Tooltip("Escena que se carga al terminar (vacío = no hay siguiente nivel).")]
        public string nextScene = "";
        [Tooltip("Tiempo objetivo (s) para el rango S.")]
        public float parTime = 300f;
        public float killY = -6f;
        public int totalStudents = 3;
        public int totalContracts = 0;
        [Tooltip("Textos del objetivo del nivel (contratos en DN, válvulas en Química…).")]
        public string objectiveLabel = "CONTRATOS";
        public string objectiveDone = "¡CONTRATOS DESTRUIDOS!";
        public string objectiveOne = "Contrato destruido";
        public string objectiveAll = "¡Todos los contratos destruidos! La compuerta del archivo se abre";
        public string objectiveMissing = "pilas de contratos por destruir";
        [Header("Final del juego (Nivel 4)")]
        [Tooltip("Último nivel: la pantalla de resultados muestra el final del juego.")]
        public bool finalLevel;
        [TextArea] public string endingText = "";
        [Tooltip("Final extra: se añade si rescataste a todos los compañeros del nivel.")]
        [TextArea] public string endingAllRescued = "";

        [Header("Estado (sólo lectura)")]
        public Vector2 checkpoint;
        public bool hasCredential;
        public int rescuedStudents;
        public bool hasConstancia;
        public int contractsDestroyed;
        public bool levelComplete;

        public bool AllContractsDestroyed => contractsDestroyed >= totalContracts;

        float levelTime;
        bool respawning;
        int deaths;

        void Awake()
        {
            Instance = this;
            int p = Layers.Player, e = Layers.Enemy;
            if (p >= 0 && e >= 0) Physics2D.IgnoreLayerCollision(p, e, true);
            if (e >= 0) Physics2D.IgnoreLayerCollision(e, e, true);
        }

        void Start()
        {
            var pl = PlayerController.Instance;
            if (pl)
            {
                checkpoint = pl.transform.position;
                pl.Health.Died += OnPlayerDied;
            }
            if (!HUD.Instance) new GameObject("HUD").AddComponent<HUD>();
            HUD.Instance.Banner(levelName, objective);
            HUD.Instance.Refresh();
        }

        void Update()
        {
            if (!levelComplete) levelTime += Time.deltaTime;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var gp = UnityEngine.InputSystem.Gamepad.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && (levelComplete || kb.leftCtrlKey.isPressed))
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            if (levelComplete && !string.IsNullOrEmpty(nextScene))
            {
                bool go = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) ||
                          (gp != null && gp.startButton.wasPressedThisFrame);
                if (go) SceneManager.LoadScene(nextScene);
            }
        }

        public void SetCheckpoint(Vector2 pos)
        {
            checkpoint = pos;
            HUD.Instance?.Flash("Punto de control");
        }

        public void PlayerFellInPit()
        {
            if (respawning) return;
            var pl = PlayerController.Instance;
            if (!pl) return;
            pl.Health.Damage(1);
            if (pl.Health.Hearts > 0) StartCoroutine(RespawnRoutine(false));
        }

        void OnPlayerDied()
        {
            if (respawning) return;
            deaths++;
            StartCoroutine(RespawnRoutine(true));
        }

        IEnumerator RespawnRoutine(bool died)
        {
            respawning = true;
            var pl = PlayerController.Instance;
            pl.Kill();
            Sfx.Play(died ? "death" : "hurt", .9f, 0f);
            if (died) HUD.Instance?.Banner("¡Crimson cayó!", "Volviendo al punto de control…");
            yield return HUD.Instance ? HUD.Instance.Fade(1f, 0.35f) : null;
            pl.Respawn(checkpoint + Vector2.up * 0.1f);
            if (died) { pl.Health.Refill(); pl.Meter.ResetMeter(); }
            else pl.Health.SetInvulnerable(1.2f);
            CameraFollow.Instance?.Snap();
            foreach (var b in FindBosses()) b.ResetFight();
            yield return new WaitForSeconds(0.15f);
            yield return HUD.Instance ? HUD.Instance.Fade(0f, 0.35f) : null;
            respawning = false;
        }

        /// <summary>Muerte inmediata (p. ej. te alcanza el derrumbe de la torre): vuelves al punto de control.</summary>
        public void ForceDeath()
        {
            if (respawning || levelComplete) return;
            deaths++;
            StartCoroutine(RespawnRoutine(true));
        }

        static IBoss[] FindBosses() => Bosses.All.ToArray();

        public void GiveCredential()
        {
            hasCredential = true;
            HUD.Instance?.Flash("¡Credencial del nivel obtenida!");
            HUD.Instance?.Refresh();
        }

        public void RescueStudent()
        {
            rescuedStudents++;
            HUD.Instance?.Flash($"¡Compañero rescatado! ({rescuedStudents}/{totalStudents})");
            HUD.Instance?.Refresh();
        }

        public void GiveConstancia()
        {
            hasConstancia = true;
            HUD.Instance?.Banner("Constancia encontrada", constanciaText, 5f);
            HUD.Instance?.Refresh();
        }

        public void DestroyContract()
        {
            contractsDestroyed++;
            HUD.Instance?.Flash(AllContractsDestroyed
                ? objectiveAll
                : $"{objectiveOne} ({contractsDestroyed}/{totalContracts})");
            HUD.Instance?.Refresh();
        }

        string Rank()
        {
            int pts = 0;
            pts += rescuedStudents;                        // 0-3
            pts += hasConstancia ? 2 : 0;                  // 0-2
            pts += levelTime <= parTime ? 2 : levelTime <= parTime * 1.5f ? 1 : 0;
            pts += deaths == 0 ? 2 : deaths == 1 ? 1 : 0;
            return pts >= 9 ? "S" : pts >= 7 ? "A" : pts >= 5 ? "B" : "C";
        }

        public void CompleteLevel()
        {
            if (levelComplete) return;
            levelComplete = true;
            AudioManager.Instance?.Victory();
            int m = (int)(levelTime / 60f), s = (int)(levelTime % 60f);
            string extra = totalContracts > 0 ? $"{objectiveLabel}: {contractsDestroyed}/{totalContracts}\n" : "";
            string next = string.IsNullOrEmpty(nextScene) ? "Pulsa R para repetir"
                        : finalLevel ? "ENTER: jugar otra vez desde el Nivel 1   ·   R: repetir"
                        : "ENTER: siguiente nivel   ·   R: repetir";
            string ending = finalLevel && !string.IsNullOrEmpty(endingText) ? endingText + "\n\n" : "";
            if (finalLevel && totalStudents > 0 && rescuedStudents >= totalStudents && !string.IsNullOrEmpty(endingAllRescued))
                ending += endingAllRescued + "\n\n";
            HUD.Instance?.ShowResults(victoryTitle,
                ending + $"RANGO  {Rank()}\n\nTiempo: {m:00}:{s:00}\nCompañeros rescatados: {rescuedStudents}/{totalStudents}\n" +
                extra + $"Constancia: {(hasConstancia ? "Sí" : "No")}\n\n{next}");
            if (PlayerController.Instance) PlayerController.Instance.InputLocked = true;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Música y efectos. Uso: Sfx.Play("jump"). Los clips los asigna el constructor del nivel
    /// (Assets/CrimsonRush/Audio). M = silenciar música.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Música")]
        public AudioClip levelMusic;
        public AudioClip bossMusic;
        public AudioClip victoryMusic;
        [Range(0, 1)] public float musicVolume = 0.45f;

        [Header("Efectos")]
        public AudioClip[] sfx = new AudioClip[0];
        [Range(0, 1)] public float sfxVolume = 0.8f;

        readonly Dictionary<string, AudioClip> byName = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        AudioSource[] pool;
        int next;
        AudioSource musicA, musicB;
        bool usingA = true, muted;
        Coroutine fade;

        void Awake()
        {
            Instance = this;
            foreach (var c in sfx) if (c) byName[c.name] = c;
            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            musicA = MakeMusicSource(); musicB = MakeMusicSource();
        }

        AudioSource MakeMusicSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true; s.playOnAwake = false; s.volume = 0f;
            return s;
        }

        void Start()
        {
            PlayMusic(levelMusic);
            var p = PlayerController.Instance;
            if (p) p.Meter.RushStarted += () => Play("rush", 0.9f, 0f);
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                muted = !muted;
                HUD.Instance?.Flash(muted ? "Música: apagada (M)" : "Música: encendida (M)");
                var cur = usingA ? musicA : musicB;
                cur.volume = muted ? 0f : musicVolume;
            }
        }

        // ------------------------------------------------------------ efectos
        public void Play(string name, float volume = 1f, float pitchVariation = 0.06f, float minInterval = 0.04f)
        {
            if (!byName.TryGetValue(name, out var clip)) return;
            // evita que el mismo sonido se apile en el mismo frame
            if (lastPlayed.TryGetValue(name, out var t) && Time.unscaledTime - t < minInterval) return;
            lastPlayed[name] = Time.unscaledTime;
            var src = pool[next]; next = (next + 1) % pool.Length;
            src.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            src.PlayOneShot(clip, volume * sfxVolume);
        }

        /// <summary>Efecto atenuado según la distancia a la cámara (para cosas lejanas).</summary>
        public void PlayAt(string name, Vector3 pos, float volume = 1f, float range = 14f)
        {
            var cam = Camera.main;
            float d = cam ? Mathf.Abs(pos.x - cam.transform.position.x) : 0f;
            float k = Mathf.Clamp01(1f - d / range);
            if (k > 0.02f) Play(name, volume * k);
        }

        // ------------------------------------------------------------ música
        public void PlayMusic(AudioClip clip, float crossfade = 1f, bool loop = true)
        {
            if (!clip) return;
            var from = usingA ? musicA : musicB;
            var to = usingA ? musicB : musicA;
            if (from.clip == clip && from.isPlaying) return;
            usingA = !usingA;
            to.clip = clip; to.loop = loop; to.volume = 0f; to.Play();
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(from, to, crossfade));
        }

        public void LevelMusic() => PlayMusic(levelMusic);
        public void BossMusic() => PlayMusic(bossMusic, 0.6f);
        public void Victory() => PlayMusic(victoryMusic, 0.3f, false);

        IEnumerator Crossfade(AudioSource from, AudioSource to, float time)
        {
            float t = 0f, v0 = from.volume, target = muted ? 0f : musicVolume;
            while (t < time)
            {
                t += Time.unscaledDeltaTime; float k = t / time;
                from.volume = Mathf.Lerp(v0, 0f, k);
                to.volume = Mathf.Lerp(0f, target, k);
                yield return null;
            }
            from.Stop(); to.volume = target;
        }
    }

    /// <summary>Atajo estático para reproducir efectos sin comprobar nulos.</summary>
    public static class Sfx
    {
        public static void Play(string name, float volume = 1f, float pitchVariation = 0.06f) =>
            AudioManager.Instance?.Play(name, volume, pitchVariation);
        public static void At(string name, Vector3 pos, float volume = 1f) =>
            AudioManager.Instance?.PlayAt(name, pos, volume);
    }
}

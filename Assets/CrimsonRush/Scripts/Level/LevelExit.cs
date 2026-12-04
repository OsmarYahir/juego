using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Salida de la torre: al llegar (con Vipera derrotada) termina el juego.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        bool done;

        void Start() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (done || !PlayerCheck.Is(other, out var p)) return;
            if (ViperaBoss.Instance && !ViperaBoss.Instance.Defeated) return;
            done = true;
            ViperaBoss.Instance?.Escaped();
            Sfx.Play("rescue", 1f, 0f);
            Fx.Ring(p.transform.position + Vector3.up, new Color(1f, .85f, .3f, .9f), 6f, .6f);
            HUD.Instance?.Banner("¡ESCAPASTE!", "La torre de Rectoría se derrumba detrás de ti…", 3f);
            GameManager.Instance?.CompleteLevel();
        }
    }
}

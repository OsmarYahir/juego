using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Muestra un texto de tutorial mientras Crimson está dentro de la zona.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class TutorialHint : MonoBehaviour
    {
        [TextArea] public string text;
        void Start() { GetComponent<Collider2D>().isTrigger = true; }
        void OnTriggerEnter2D(Collider2D o) { if (PlayerCheck.Is(o, out _)) HUD.Instance?.ShowHint(text); }
        void OnTriggerExit2D(Collider2D o) { if (PlayerCheck.Is(o, out _)) HUD.Instance?.HideHint(); }
    }
}

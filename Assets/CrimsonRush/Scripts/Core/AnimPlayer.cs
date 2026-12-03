using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Envoltura del Animator: la máquina de estados en C# decide el estado y aquí se reproduce el clip
    /// con el mismo nombre (los controladores los genera el menú Crimson Rush &gt; Construir todo).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AnimPlayer : MonoBehaviour
    {
        Animator anim;
        int current;

        void Awake() { anim = GetComponent<Animator>(); }

        public void Play(string state, bool restart = false)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            int h = Animator.StringToHash(state);
            if (h == current && !restart) return;
            if (!anim.HasState(0, h)) return;
            current = h;
            anim.Play(h, 0, 0f);
        }

        public float Speed { get => anim ? anim.speed : 1f; set { if (anim) anim.speed = value; } }
    }
}

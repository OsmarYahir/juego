using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Zona que encierra a Crimson con el jefe.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BossArena : MonoBehaviour
    {
        [UnityEngine.Tooltip("Cualquier componente que implemente IBoss (KenjiBoss, HaenaBoss…).")]
        public MonoBehaviour boss;
        public GameObject[] gates;
        public Vector2 cameraCenter;
        bool started;

        void Start() { GetComponent<Collider2D>().isTrigger = true; SetGates(false); }

        void SetGates(bool on) { foreach (var g in gates) if (g) g.SetActive(on); }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (started || !PlayerCheck.Is(other, out _)) return;
            started = true;
            SetGates(true);
            CameraFollow.Instance?.LockTo(cameraCenter);
            Sfx.Play("door", .9f, 0f);
            AudioManager.Instance?.BossMusic();
            (boss as IBoss)?.StartFight(this);
        }

        public void Release()
        {
            SetGates(false);
            CameraFollow.Instance?.Unlock();
        }

        public void ResetArena()
        {
            started = false;
            SetGates(false);
            CameraFollow.Instance?.Unlock();
        }
    }
}

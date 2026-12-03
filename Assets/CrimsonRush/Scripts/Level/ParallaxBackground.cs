using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Parallax de 3 capas. Cada capa hija se desplaza una fracción del movimiento de la cámara
    /// (0 = pegada al mundo, 1 = pegada a la cámara).
    /// </summary>
    public class ParallaxBackground : MonoBehaviour
    {
        [System.Serializable]
        public class Layer
        {
            public Transform transform;
            [Range(0f, 1f)] public float factorX = 0.5f;
            [Range(0f, 1f)] public float factorY = 0.8f;
            [HideInInspector] public Vector3 origin;
        }

        public Camera cam;
        public Layer[] layers = new Layer[0];
        Vector3 camOrigin;

        void Start()
        {
            if (!cam) cam = Camera.main;
            camOrigin = cam ? cam.transform.position : Vector3.zero;
            foreach (var l in layers) if (l.transform) l.origin = l.transform.position;
        }

        void LateUpdate()
        {
            if (!cam) return;
            Vector3 d = cam.transform.position - camOrigin;
            foreach (var l in layers)
            {
                if (!l.transform) continue;
                l.transform.position = l.origin + new Vector3(d.x * l.factorX, d.y * l.factorY, 0f);
            }
        }
    }
}

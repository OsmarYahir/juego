using UnityEngine;

namespace CrimsonRush
{
    /// <summary>Cámara que sigue a Crimson con anticipación según su velocidad, límites y temblor.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.5f);
        public float lookAhead = 3f;
        public float smoothTime = 0.15f;
        public float verticalSmoothTime = 0.25f;
        [Header("Límites del nivel (x min/max, y min/max del centro)")]
        public Vector2 minBounds = new Vector2(-1000, -1000);
        public Vector2 maxBounds = new Vector2(1000, 1000);

        Vector3 vel;
        float ahead, aheadVel;
        float shakeTime, shakeAmp;
        bool locked; Vector2 lockCenter;

        void Awake() { Instance = this; }

        public void Shake(float time, float amp) { shakeTime = Mathf.Max(shakeTime, time); shakeAmp = Mathf.Max(shakeAmp, amp); }

        public void LockTo(Vector2 center) { locked = true; lockCenter = center; }
        public void Unlock() { locked = false; }

        public void Snap()
        {
            if (!target) return;
            var p = Desired(); transform.position = new Vector3(p.x, p.y, transform.position.z);
            vel = Vector3.zero;
        }

        Vector2 Desired()
        {
            if (locked) return lockCenter;
            Vector2 p = (Vector2)target.position + offset + Vector2.right * ahead;
            p.x = Mathf.Clamp(p.x, minBounds.x, maxBounds.x);
            p.y = Mathf.Clamp(p.y, minBounds.y, maxBounds.y);
            return p;
        }

        void LateUpdate()
        {
            if (!target) { if (PlayerController.Instance) target = PlayerController.Instance.transform; else return; }
            var pc = PlayerController.Instance;
            float vx = pc ? pc.Body.linearVelocity.x : 0f;
            float targetAhead = Mathf.Clamp(vx / 9f, -1f, 1f) * lookAhead;
            ahead = Mathf.SmoothDamp(ahead, targetAhead, ref aheadVel, 0.5f);

            Vector2 d = Desired();
            Vector3 cur = transform.position;
            float x = Mathf.SmoothDamp(cur.x, d.x, ref vel.x, locked ? 0.4f : smoothTime);
            float y = Mathf.SmoothDamp(cur.y, d.y, ref vel.y, locked ? 0.4f : verticalSmoothTime);
            Vector3 pos = new Vector3(x, y, cur.z);
            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                pos += (Vector3)(Random.insideUnitCircle * shakeAmp);
                if (shakeTime <= 0f) shakeAmp = 0f;
            }
            transform.position = pos;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace CrimsonRush
{
    /// <summary>
    /// Cable-tirolesa del techo: Crimson se engancha al tocarlo en el aire y se desliza sin perder velocidad
    /// (y sigue llenando el Medidor). Salta para soltarte.
    /// </summary>
    [ExecuteAlways]
    public class Zipline : MonoBehaviour
    {
        public static readonly List<Zipline> All = new List<Zipline>();

        public Transform start;
        public Transform end;
        public float minSpeed = 10f;
        public float maxSpeed = 16f;
        public float acceleration = 6f;
        public float sag = 0.0f;
        public Color cableColor = new Color(0.12f, 0.16f, 0.25f);
        public Color glowColor = new Color(0.2f, 0.9f, 1f);

        LineRenderer line, glow;

        public Vector2 A => start ? (Vector2)start.position : (Vector2)transform.position;
        public Vector2 B => end ? (Vector2)end.position : (Vector2)transform.position + Vector2.right * 8f;
        public Vector2 Direction => (B - A).normalized;
        public float Length => Vector2.Distance(A, B);

        void OnEnable() { if (!All.Contains(this)) All.Add(this); BuildLines(); }
        void OnDisable() { All.Remove(this); }

        public Vector2 PointAt(float t) => Vector2.Lerp(A, B, t);

        public float Distance(Vector2 p, out float t)
        {
            Vector2 ab = B - A;
            t = Mathf.Clamp01(Vector2.Dot(p - A, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, PointAt(t));
        }

        void BuildLines()
        {
            if (!line) line = MakeLine("cable", 0.12f, cableColor, 15);
            if (!glow) glow = MakeLine("glow", 0.04f, glowColor, 16);
        }

        LineRenderer MakeLine(string n, float w, Color c, int order)
        {
            var t = transform.Find(n);
            var go = t ? t.gameObject : new GameObject(n);
            go.transform.SetParent(transform, false);
            var lr = go.GetComponent<LineRenderer>(); if (!lr) lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = 2; lr.widthMultiplier = w;
            lr.numCapVertices = 4; lr.sortingOrder = order;
            if (!lr.sharedMaterial)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh) lr.sharedMaterial = new Material(sh);
            }
            lr.startColor = lr.endColor = c;
            return lr;
        }

        void LateUpdate()
        {
            if (!line || !glow) BuildLines();
            line.SetPosition(0, A); line.SetPosition(1, B);
            glow.SetPosition(0, A + Vector2.down * 0.02f); glow.SetPosition(1, B + Vector2.down * 0.02f);
            var g = glowColor; g.a = 0.6f + 0.4f * Mathf.Sin(Time.time * 4f);
            glow.startColor = glow.endColor = g;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(A, B);
        }
    }
}

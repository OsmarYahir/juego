using UnityEngine;

namespace CrimsonRush
{
    public enum HitKind { Feather, Dash, Kick }

    public struct HitInfo
    {
        public int damage;
        public HitKind kind;
        public Vector2 source;
        public HitInfo(int damage, HitKind kind, Vector2 source) { this.damage = damage; this.kind = kind; this.source = source; }
    }

    /// <summary>Todo lo que los ataques de Crimson pueden golpear (enemigos, jefe, paredes, jaulas...).</summary>
    public interface IHittable
    {
        /// <returns>true si el golpe "conectó" (para efectos / consumir el proyectil).</returns>
        bool TakeHit(HitInfo hit);
    }

    public static class Layers
    {
        public static int Player => LayerMask.NameToLayer("Player");
        public static int Enemy => LayerMask.NameToLayer("Enemy");
        public static int Ground => LayerMask.NameToLayer("Ground");

        /// <summary>Máscara de lo que cuenta como suelo sólido.</summary>
        public static int SolidMask
        {
            get
            {
                int m = ~0;
                if (Player >= 0) m &= ~(1 << Player);
                if (Enemy >= 0) m &= ~(1 << Enemy);
                m &= ~(1 << 2); // Ignore Raycast
                return m;
            }
        }
    }
}

using System.Collections.Generic;

namespace CrimsonRush
{
    /// <summary>Contrato común de los jefes (Kenji, Haena…) para la arena y el respawn.</summary>
    public interface IBoss
    {
        void StartFight(BossArena arena);
        void ResetFight();
    }

    public static class Bosses
    {
        public static readonly List<IBoss> All = new List<IBoss>();
    }
}

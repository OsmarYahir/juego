using System.Collections;
using UnityEngine;

namespace CrimsonRush
{
    public static class PlayerCheck
    {
        public static bool Is(Collider2D c, out PlayerController p)
        {
            p = null;
            if (!c || !c.attachedRigidbody) return false;
            p = c.attachedRigidbody.GetComponent<PlayerController>();
            return p != null;
        }
    }
}

using System;
using UnityEngine;

namespace Eclipse.Core
{
    /// <summary>
    /// Je svět kolem dané pozice načtený (buňka se streamuje)? Nastavuje ho streamování světa,
    /// čte ho pohyb hráče: dokud pod ním není načtená zem, postava visí na místě a nepadá.
    /// Bez streamování (null) je svět vždy připraven.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class WorldReadiness
    {
        public static Func<Vector3, bool> Provider;
        public static bool IsReadyAt(Vector3 position) => Provider == null || Provider(position);
    }
}

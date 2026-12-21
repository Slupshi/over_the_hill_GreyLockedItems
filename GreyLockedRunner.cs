using System;
using MelonLoader;
using UnityEngine;

namespace GreyLockedItems
{
    /// <summary>
    /// Added to the mechanic menu's GameObject. Unity only calls LateUpdate while that GameObject
    /// is active, so nothing runs at all while the menu is not displayed.
    /// LateUpdate runs after the game's Update (hover tweens included): our grey is the last
    /// color written before rendering, so there is no white flash.
    /// </summary>
    [RegisterTypeInIl2Cpp]
    public class GreyLockedRunner : MonoBehaviour
    {
        public GreyLockedRunner(IntPtr ptr) : base(ptr) { }

        private void LateUpdate() => Greyer.LateTick();
    }
}

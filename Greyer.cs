using System;
using System.Collections.Generic;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace GreyLockedItems
{
    /// <summary>
    /// Greying logic. Cost model:
    ///  - outside the mechanic menu: nothing runs (no polling, no per-frame callback);
    ///  - in the menu, per frame: one color read per locked card, plus a write only when the game changed it;
    ///  - in the menu, on content change (or every SafetyScanInterval): one scan of the cards.
    /// No managed allocation per frame.
    /// </summary>
    internal static class Greyer
    {
        const string LockSpriteName = "lock_ico";   // fallback if the game's lockSprite reference does not match
        const float  Factor = 0.55f;                // 1 = unchanged; lower = greyer
        const float  SafetyScanInterval = 0.5f;     // rescan while the menu is shown, in case a hook was missed

        sealed class Entry
        {
            public Image Icon;
            public Color Orig;   // color the game wants for this icon; we display Grey(Orig)
        }

        static bool open;
        static bool dirty;
        static bool reported;
        static float nextScan;
        static GameObject menuRoot;
        static IntPtr lockSpritePtr;

        // Locked icons currently greyed, keyed by native object pointer.
        static readonly Dictionary<IntPtr, Entry> greyed = new();
        static readonly HashSet<IntPtr> seen = new();
        static readonly List<IntPtr> toRemove = new();

        // ---- Called from the Harmony hooks ----

        public static void OnMenuOpened(StateMerchantMenu state)
        {
            open = true;
            dirty = true;
            Bind(state);
        }

        public static void OnMenuClosed()
        {
            open = false;
            // Give the game its colors back so the next opening starts from a clean state.
            foreach (var e in greyed.Values) Restore(e);
            greyed.Clear();
        }

        public static void OnContentChanged(StateMerchantMenu state)
        {
            dirty = true;
            if (menuRoot == null) Bind(state);
        }

        // Attaches the runner to the menu's GameObject and grabs the game's padlock sprite.
        static void Bind(StateMerchantMenu state)
        {
            var ctx = state.merchantMenuUIContext;
            if (ctx == null) return;

            var go = ctx.gameObject;
            if (menuRoot == null || menuRoot.Pointer != go.Pointer)
            {
                menuRoot = go;
                if (go.GetComponent<GreyLockedRunner>() == null) go.AddComponent<GreyLockedRunner>();
            }

            var lockSprite = state.lockSprite;
            lockSpritePtr = lockSprite != null ? lockSprite.Pointer : IntPtr.Zero;
        }

        // ---- Called from GreyLockedRunner.LateUpdate, only while the menu GameObject is active ----

        public static void LateTick()
        {
            if (!open) return;

            try
            {
                if (dirty || Time.unscaledTime >= nextScan) Scan();   // unscaled: works while the game is paused

                foreach (var e in greyed.Values) Enforce(e);         // struct enumerator: no allocation
            }
            catch (Exception e)
            {
                dirty = true;   // rebuild the list next frame
                // Log once: after a game update this may fail every frame, and users must have something to report.
                if (!reported)
                {
                    reported = true;
                    Melon<Mod>.Logger.Warning($"Greying failed: {e}");
                }
            }
        }

        static void Enforce(Entry e)
        {
            var current = e.Icon.color;
            if (Same(current, Grey(e.Orig))) return;   // still our grey: nothing to do

            // The game wrote a new color (hover tween, recycled card...): follow it, greyed.
            e.Orig = current;
            e.Icon.color = Grey(current);
        }

        static void Scan()
        {
            dirty = false;
            nextScan = Time.unscaledTime + SafetyScanInterval;
            seen.Clear();

            if (menuRoot != null)
            {
                var cards = menuRoot.GetComponentsInChildren<ContextUIMerchantContentIcon>(true);
                for (int i = 0; i < cards.Length; i++)
                {
                    var card   = cards[i];
                    var status = card.StatusImage;
                    var icon   = card.MainImage;
                    if (status == null || icon == null || !IsLockVisible(status)) continue;

                    var key = icon.Pointer;
                    seen.Add(key);
                    if (!greyed.ContainsKey(key))
                        greyed[key] = new Entry { Icon = icon, Orig = icon.color };
                }
            }

            // Cards that are no longer locked (unlocked, recycled, hidden): give the color back.
            toRemove.Clear();
            foreach (var kv in greyed)
                if (!seen.Contains(kv.Key)) toRemove.Add(kv.Key);
            foreach (var key in toRemove)
            {
                Restore(greyed[key]);
                greyed.Remove(key);
            }
        }

        // Restore only if the icon still shows our grey. If the game has already applied
        // a new color (recycled card, e.g. another livery), keep the game's color.
        static void Restore(Entry e)
        {
            try
            {
                if (e.Icon != null && Same(e.Icon.color, Grey(e.Orig))) e.Icon.color = e.Orig;
            }
            catch (Exception) { /* icon destroyed: nothing to restore */ }
        }

        // The padlock counts only if it is actually visible: the game may hide the status icon
        // by disabling the Image or fading it out, while the sprite still is the padlock.
        static bool IsLockVisible(Image status)
        {
            if (!status.gameObject.activeInHierarchy || !status.enabled) return false;
            if (status.color.a * status.canvasRenderer.GetInheritedAlpha() <= 0.01f) return false;

            var sprite = status.sprite;
            if (sprite == null) return false;
            return sprite.Pointer == lockSpritePtr || sprite.name == LockSpriteName;
        }

        static Color Grey(Color c) => new Color(c.r * Factor, c.g * Factor, c.b * Factor, c.a);

        static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f &&
            Mathf.Abs(a.b - b.b) < 0.01f && Mathf.Abs(a.a - b.a) < 0.01f;
    }
}

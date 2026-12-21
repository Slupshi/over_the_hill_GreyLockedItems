using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using MelonLoader;

namespace GreyLockedItems
{
    /// <summary>
    /// Harmony hooks on the game's mechanic menu state. They only run when the game itself calls
    /// these methods, i.e. while the mechanic menu is in use: zero cost anywhere else.
    /// </summary>
    internal static class MenuHooks
    {
        // Methods that (re)build or update the cards: after them, the card list is rescanned.
        //
        // WARNING: never hook a method whose native body is shared with other methods. IL2CPP folds
        // identical machine code (e.g. every empty method points to the same 3-byte "ret" stub), so
        // hooking such a method hooks thousands of unrelated methods and crashes the game at startup.
        // "HideAllContents" is one of them (shared by ~6900 methods). Check the Length / RVA columns of a
        // Cpp2IL dump (attributeinjector + diffable-cs) before adding a method to this list.
        static readonly string[] ContentMethods =
        {
            "InitContent", "ShowContent",
            "InitializePerformanceUpgradesScreen", "InitializeCosmeticUpgradesScreen",
            "InitializeLiveriesScreen", "InitializeToolsScreen", "InitializeSelectVehicleScreen",
            "UpdateUpgradeIcon", "UpdateUpgradeIcons", "UpdateUpgradeCosmeticIcon",
            "SetupIcon", "SetupModLiveryIcon", "RefreshModLiveryIcons", "UpdateModLiveryIconStatus",
            "OnUpgradeButtonClickOrSubmit", "OnLiveryButtonClickOrSubmit", "OnModLiveryButtonClickOrSubmit",
            "RefreshToolsPanels", "RefreshCurrentCar", "OnDlcEntitlementsChanged",
        };

        public static void Install(HarmonyLib.Harmony harmony, MelonLogger.Instance log)
        {
            Patch(harmony, log, "Open", nameof(OnOpen));
            Patch(harmony, log, "Close", nameof(OnClose));
            foreach (var name in ContentMethods)
                Patch(harmony, log, name, nameof(OnContentChanged));
        }

        // One failing hook (e.g. a method renamed by a game update) must not break the others.
        static void Patch(HarmonyLib.Harmony harmony, MelonLogger.Instance log, string target, string postfix)
        {
            try
            {
                var original = AccessTools.Method(typeof(StateMerchantMenu), target);
                if (original == null) { log.Warning($"Hook skipped, method not found: {target}"); return; }
                harmony.Patch(original, postfix: new HarmonyMethod(typeof(MenuHooks), postfix));
            }
            catch (Exception e)
            {
                log.Warning($"Hook skipped, {target}: {e.Message}");
            }
        }

        static void OnOpen(StateMerchantMenu __instance)
        {
            if (IsMenu(__instance)) Greyer.OnMenuOpened(__instance);
        }

        static void OnClose() => Greyer.OnMenuClosed();

        static void OnContentChanged(StateMerchantMenu __instance)
        {
            if (IsMenu(__instance)) Greyer.OnContentChanged(__instance);
        }

        // If a game update folds a hooked method with others (see the warning above), the hook also runs
        // on objects that are not the menu: reading menu fields from them would crash the game.
        static bool IsMenu(StateMerchantMenu s) =>
            s != null && s.Pointer != IntPtr.Zero &&
            IL2CPP.il2cpp_object_get_class(s.Pointer) == Il2CppClassPointerStore<StateMerchantMenu>.NativeClassPtr;
    }
}

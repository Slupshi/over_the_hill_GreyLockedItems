using MelonLoader;

[assembly: MelonInfo(typeof(GreyLockedItems.Mod), "Grey Locked Items", "1.1.1", "Slupshi")]
[assembly: MelonGame("Funselektor", "over the hill")]

namespace GreyLockedItems
{
    /// <summary>
    /// Greys out the logo of locked upgrades (padlock icon) in the mechanic menu.
    /// No per-frame callback here: all the work happens in hooks on the mechanic menu
    /// and in a component living on the menu itself (see MenuHooks and GreyLockedRunner).
    /// </summary>
    public class Mod : MelonMod
    {
        public override void OnInitializeMelon()
        {
            MenuHooks.Install(HarmonyInstance, LoggerInstance);
            LoggerInstance.Msg("Grey Locked Items loaded");
        }
    }
}

using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.NET.Common;
using Cosmoteer.Mods;
using CosmoteerCoreLibrary;

[assembly: IgnoresAccessChecksTo("Cosmoteer")]

namespace BubbetsCosmoMods
{
    [BepInPlugin("dev.bubbet.bubbetscosmomods", "BubbetsCosmoMods", "1.0.0")]
    [BepInDependency(CosmoteerCoreLibrary.CosmoteerCoreLibrary.GUID)]
    public class BubbetsCosmoModsPlugin : BasePlugin, ICosmoteerMod
    {
        public static BubbetsCosmoModsPlugin Instance = null!;
        public ModInfo Info { get; set; } = null!;

        public override void Load()
        {
            Instance = this;
        }

        public void PrefixApplyPreloadMods()
        {
            Log.LogInfo("Applying Patches");
            HarmonyInstance.PatchAll();
        }
    }
}
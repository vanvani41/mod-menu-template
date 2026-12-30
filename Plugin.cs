using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace ModMenuTemplate
{
    [BepInPlugin(PluginInfo.GUID, PluginInfo.Name, PluginInfo.Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance { get; private set; }
        internal ConfigEntry<bool> RightHanded { get; private set; }
        internal ConfigEntry<bool> ToggleMenu { get; private set; }
        internal ConfigEntry<bool> Animate { get; private set; }
        private Harmony harmony;

        private void Awake()
        {
            harmony = new Harmony(PluginInfo.GUID);
            harmony.PatchAll();
            Instance = this;
            RightHanded = Config.Bind("menu settings", "right handed menu B", false,
                "hold the menu on the right hand and interact with the left hand.");
            ToggleMenu = Config.Bind("menu settings", "toggle menu opening", false,
                "Press to toggle the menu instead of holding the opening button.");
            Animate = Config.Bind("menu settings", "menu animation", true,
                "animate opening, closing and highlights.");
            MenuRegistry.Load(this);
            gameObject.AddComponent<ModMenu>();
            Logger.LogInfo("Mod Menu Template loaded.");
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
            Instance = null;
        }
    }

    public static class PluginInfo
    {
        public const string GUID = "modmenutemplate.gorillatag";
        public const string Name = "Mod Menu Template";
        public const string Version = "0.0.1";
    }
}

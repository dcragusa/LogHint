using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace LogHint
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "dcragusa.loghint";
        public const string PluginName = "LogHint";
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            _harmony = Harmony.CreateAndPatchAll(typeof(Plugin).Assembly, PluginGuid);
            Log.LogInfo($"{PluginName} v{PluginVersion} loaded.");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            LogHintTooltip.HideAll();
            LogHintIconBuilder.Dispose();
        }

        internal static AccessTools.FieldRef<T, TField> FieldRef<T, TField>(string fieldName)
        {
            try { return AccessTools.FieldRefAccess<T, TField>(fieldName); }
            catch { return null; }
        }
    }
}

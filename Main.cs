using System;
using System.Collections;
using System.Linq;
using GHPC.State;
using GHPC.Weaponry;
using MelonLoader;
using ModUtil;
using UnityEngine;

namespace GHPC_DPICM_Mod
{
    internal class Assets : Module
    {
        public static AmmoType ammo_m456;

        public override void LoadStaticAssets()
        {
            ammo_m456 = Resources.FindObjectsOfTypeAll<AmmoCodexScriptable>()
                .Where(ammo_codex => ammo_codex.name == "ammo_M456")
                .First()
                .AmmoType;
        }
    }

    public class DPICM_Mod : MelonMod
    {
        private ModuleManager module_manager;
        private int valid_scene_count = 0;

        public override void OnInitializeMelon()
        {
            DPICMBatteryLoadout.CreatePreferences();

            module_manager = new ModuleManager();
            module_manager.Add("Assets", new Assets());
            module_manager.Add("Ammo_DPICM", new Ammo_DPICM());
        }

        private IEnumerator OnPlayerReady(GameState _)
        {
            try
            {
                module_manager.LoadAllDynamicAssets();
            }
            catch (Exception)
            {
                MelonLogger.Error("Failed to load dynamic assets.");
            }
            yield break;
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            module_manager.UnloadAllDynamicAssets();
            DPICMBatteryLoadout.Reset();

            if (Util.menu_screens.Contains(sceneName))
            {
                module_manager.LoadAllStaticAssets();
            }

            if (Util.MenuScreensWithLoader.Contains(sceneName)) return;
            valid_scene_count++;
            if (valid_scene_count == 2)
            {
                StateController.RunOrDefer(GameState.PlayerReady, new GameStateEventHandler(OnPlayerReady), GameStatePriority.Medium);
                valid_scene_count = 0;
            }
        }
    }
}

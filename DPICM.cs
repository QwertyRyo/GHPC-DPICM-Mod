using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System;
using GHPC.Player;
using GHPC.Weaponry.Artillery;
using GHPC.Weaponry;
using GHPC.Weapons.Artillery;
using GHPC.Weapons;
using GHPC;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GHPC_DPICM_Mod
{
    public static class DPICMSubmunitions
    {
        public static float FuzeTimeSeconds = 0.08f;

        public static int M46Count = 24;
        public static int M42Count = 64;

        public static float SpreadHalfAngle = 16f;

        public static int CandidatesPerPoint = 10;

        public static int PatternCount = 30;

        public static bool RecordGrenadeImpactsInAar = true;

        private static Vector2[][] spread_patterns;

        public static void Release(LiveRound carrier)
        {
            Vector3 burst_position = carrier.transform.position;
            Transform carrier_transform = carrier.transform;
            Vector2[] disc_points = PickSpreadPattern();
            (bool, bool) mirror = (Random.value < 0.5f, Random.value < 0.5f);

            for (int i = 0; i < M46Count; i++)
            {
                Vector3 direction = DirectionFromDiscPoint(carrier_transform, disc_points[i], mirror, SpreadHalfAngle);
                SpawnGrenade(Ammo_DPICM.ammo_m46, carrier, direction, burst_position);
            }

            for (int i = 0; i < M42Count; i++)
            {
                Vector3 direction = DirectionFromDiscPoint(carrier_transform, disc_points[M46Count + i], mirror, SpreadHalfAngle);
                SpawnGrenade(Ammo_DPICM.ammo_m42, carrier, direction, burst_position);
            }
        }

        private static void SpawnGrenade(AmmoType grenade_ammo, LiveRound carrier, Vector3 direction, Vector3 burst_position)
        {
            EnsurePoolHasRound(grenade_ammo.VisualType);

            LiveRound grenade = LiveRoundUtility.GetNewLiveRound(grenade_ammo);
            grenade.Info = grenade_ammo;
            grenade.IsSpall = false;
            grenade._maxTravelTime = 90f;
            grenade.Guided = false;
            grenade.UseGravity = true;
            float speed_scale = Random.Range(0.35f, 1.0f);
            grenade.MaxSpeed = grenade_ammo.MuzzleVelocity * speed_scale;
            grenade.CurrentSpeed = grenade_ammo.MuzzleVelocity * speed_scale;
            grenade.Shooter = carrier.Shooter;
            grenade.transform.position = burst_position;
            grenade.transform.forward = direction;
            grenade.Init(carrier, null);

            if (RecordGrenadeImpactsInAar)
            {
                grenade.ShotInfo.ParentShot = null;
            }
        }

        private static void EnsurePoolHasRound(LiveRoundMarshaller.LiveRoundVisualType visual_type)
        {
            if (visual_type == LiveRoundMarshaller.LiveRoundVisualType.Custom) return;

            LiveRoundMarshaller marshaller = LiveRoundMarshaller.Instance;
            if (marshaller == null) return;

            Stack<LiveRound> pool;
            if (!marshaller.LiveRoundPools.TryGetValue(visual_type, out pool)) return;
            if (pool.Count > 0) return;

            LiveRound new_round = marshaller.newRoundOfType(visual_type);
            if (new_round != null)
            {
                pool.Push(new_round);
            }
        }

        public static void PrecomputePatterns()
        {
            int total_count = M46Count + M42Count;
            if (spread_patterns != null && spread_patterns.Length == PatternCount && spread_patterns[0].Length == total_count) return;

            spread_patterns = new Vector2[PatternCount][];
            for (int pattern_index = 0; pattern_index < PatternCount; pattern_index++)
            {
                spread_patterns[pattern_index] = PoissonDiscPoints(total_count, CandidatesPerPoint);
            }
        }

        private static Vector2[] PickSpreadPattern()
        {
            if (DPICMBatteryLoadout.use_true_random_spread.Value)
            {
                return TrueRandomPoints(M46Count + M42Count);
            }

            PrecomputePatterns();
            return spread_patterns[Random.Range(0, spread_patterns.Length)];
        }

        private static Vector2[] TrueRandomPoints(int point_count)
        {
            Vector2[] points = new Vector2[point_count];
            for (int point_index = 0; point_index < point_count; point_index++)
            {
                points[point_index] = Random.insideUnitCircle;
            }
            return points;
        }

        private static Vector2[] PoissonDiscPoints(int point_count, int candidates_per_point)
        {
            Vector2[] points = new Vector2[point_count];
            if (point_count == 0) return points;

            points[0] = Random.insideUnitCircle;

            for (int point_index = 1; point_index < point_count; point_index++)
            {
                Vector2 best_candidate = Vector2.zero;
                float best_distance_squared = -1f;

                for (int candidate_index = 0; candidate_index < candidates_per_point; candidate_index++)
                {
                    Vector2 candidate = Random.insideUnitCircle;
                    float nearest_distance_squared = float.MaxValue;
                    for (int placed_index = 0; placed_index < point_index; placed_index++)
                    {
                        float distance_squared = (candidate - points[placed_index]).sqrMagnitude;
                        if (distance_squared < nearest_distance_squared)
                        {
                            nearest_distance_squared = distance_squared;
                        }
                    }

                    if (nearest_distance_squared > best_distance_squared)
                    {
                        best_distance_squared = nearest_distance_squared;
                        best_candidate = candidate;
                    }
                }

                points[point_index] = best_candidate;
            }

            return points;
        }

        private static Vector3 DirectionFromDiscPoint(Transform carrier_transform, Vector2 disc_point, (bool, bool) mirror, float half_angle_degrees)
        {
            Vector2 disc_offset = disc_point * Mathf.Tan(half_angle_degrees * Mathf.Deg2Rad);
            if (mirror.Item1)
            {
                disc_offset.x = -disc_offset.x;
            }
            if (mirror.Item2)
            {
                disc_offset.y = -disc_offset.y;
            }

            Vector3 direction = carrier_transform.forward
                + carrier_transform.right * disc_offset.x
                + carrier_transform.up * disc_offset.y;
            return direction.normalized;
        }
    }

    [HarmonyPatch(typeof(LiveRound), nameof(LiveRound.Detonate))]
    public static class DPICMTimedFuzePatch
    {
        private static void Prefix(LiveRound __instance)
        {
            if (__instance.Info != Ammo_DPICM.ammo_m483a1) return;
            if (__instance._detonated) return;
            if (!__instance._rangedFuseActive) return;
            if (__instance._rangedFuseCountdown > 0f) return;

            DPICMSubmunitions.Release(__instance);
        }
    }

    public static class DPICMBatteryLoadout
    {
        public static MelonPreferences_Entry<bool> enable_friendly_scripted_fire_mission;
        public static MelonPreferences_Entry<bool> enable_enemy_scripted_fire_mission;
        public static MelonPreferences_Entry<bool> blue_artillery_only;
        public static MelonPreferences_Entry<bool> use_true_random_spread;
        public static MelonPreferences_Entry<bool> grenade_tracers;

        private static Faction? last_player_faction;

        private static readonly HashSet<ArtilleryBattery> dpicm_batteries = new HashSet<ArtilleryBattery>();

        public static void CreatePreferences()
        {
            MelonPreferences_Category config_category = MelonPreferences.CreateCategory("DPICM");

            enable_friendly_scripted_fire_mission = config_category.CreateEntry<bool>("Enable Friendly Scripted Fire Mission", false);
            enable_friendly_scripted_fire_mission.Comment = "HEAVILY recommended against unless you have a good PC. Setting to True will cause scripted artillery HE missions from the player's side to fire DPICM. .";

            enable_enemy_scripted_fire_mission = config_category.CreateEntry<bool>("Enable Enemy Scripted Fire Mission", false);
            enable_enemy_scripted_fire_mission.Comment = "Setting to true will cause scripted HE missions from the enemy side to also fire DPICM. This is also HEAVILY recommended against unless you have a very strong PC.";

            blue_artillery_only = config_category.CreateEntry<bool>("Blue Artillery Only", true);
            blue_artillery_only.Comment = "Set to false if you want Warsaw Pact artillery to fire DPICM as well. This will affect the prior two scripted fire configurations.";

            use_true_random_spread = config_category.CreateEntry<bool>("Use True Random Spread", false);
            use_true_random_spread.Comment = "Setting to true gives every grenade a truly random position. Set to false to get a Poisson distribution where grenades are mostly evenly spaced.";

            grenade_tracers = config_category.CreateEntry<bool>("Grenade Tracers", true);
            grenade_tracers.Comment = "Setting to true shows tracers. Looks cooler even though it's not historically accurate.";
            MelonPreferences.Save();
        }

        public static void Reset()
        {
            dpicm_batteries.Clear();
            last_player_faction = null;
        }

        public static void DecideForMission(ArtilleryBattery battery)
        {
            bool is_planned = PlannedMissionContext.TryGet(out Faction planned_faction);
            bool is_blue;
            if (is_planned)
            {
                is_blue = planned_faction == Faction.Blue;
            }
            else
            {
                is_blue = IsBlueOnCallBattery(battery);
            }

            bool use_dpicm = Ammo_DPICM.ammo_codex_m483a1 != null;
            if (is_planned)
            {
                bool scripted_enabled;
                if (IsEnemyOfPlayer(is_blue))
                {
                    scripted_enabled = enable_enemy_scripted_fire_mission.Value;
                }
                else
                {
                    scripted_enabled = enable_friendly_scripted_fire_mission.Value;
                }
                if (!scripted_enabled) use_dpicm = false;
            }
            if (blue_artillery_only.Value && !is_blue) use_dpicm = false;

            if (use_dpicm)
            {
                dpicm_batteries.Add(battery);
            }
            else
            {
                dpicm_batteries.Remove(battery);
            }
        }

        private static bool IsEnemyOfPlayer(bool battery_is_blue)
        {
            Unit player_unit = null;
            if (PlayerInput.Instance != null)
            {
                player_unit = PlayerInput.Instance.CurrentPlayerUnit;
            }
            if (player_unit != null)
            {
                last_player_faction = player_unit.Allegiance;
            }

            if (!last_player_faction.HasValue) return false;

            bool player_is_blue = last_player_faction.Value == Faction.Blue;
            return battery_is_blue != player_is_blue;
        }

        private static bool IsBlueOnCallBattery(ArtilleryBattery battery)
        {
            FireMissionManager fire_mission_manager = FireMissionManager.Instance;
            if (fire_mission_manager == null) return false;
            return fire_mission_manager.BlueArtilleryBatteries.Contains(battery);
        }

        public static AmmoCodexScriptable[] SwapInDPICM(ArtilleryBattery battery)
        {
            if (!dpicm_batteries.Contains(battery)) return null;
            if (battery.MunitionsChoices == null) return null;

            AmmoCodexScriptable[] original_ammo = new AmmoCodexScriptable[battery.MunitionsChoices.Length];
            for (int choice_index = 0; choice_index < battery.MunitionsChoices.Length; choice_index++)
            {
                BatteryMunitionsChoice choice = battery.MunitionsChoices[choice_index];
                original_ammo[choice_index] = choice.Ammo;

                bool is_high_explosive = choice.Type == IndirectFireMunitionType.AntiPersonnel
                    || choice.Type == IndirectFireMunitionType.AntiArmor;
                if (is_high_explosive)
                {
                    choice.Ammo = Ammo_DPICM.ammo_codex_m483a1;
                }
            }
            return original_ammo;
        }

        public static void Restore(ArtilleryBattery battery, AmmoCodexScriptable[] original_ammo)
        {
            if (original_ammo == null) return;
            for (int choice_index = 0; choice_index < original_ammo.Length; choice_index++)
            {
                battery.MunitionsChoices[choice_index].Ammo = original_ammo[choice_index];
            }
        }
    }

    public static class PlannedMissionContext
    {
        private static Faction current_faction;
        private static bool is_set;

        public static void Set(Faction faction)
        {
            current_faction = faction;
            is_set = true;
        }

        public static void Clear()
        {
            current_faction = default(Faction);
            is_set = false;
        }

        public static bool TryGet(out Faction faction)
        {
            faction = current_faction;
            return is_set;
        }
    }

    [HarmonyPatch]
    public static class DPICMPlannedMissionPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(FireMissionManager), "SendFireMissionPlanned",
                new[] {
                    typeof(Faction), typeof(Vector3), typeof(float),
                    typeof(IndirectFireMunitionType),
                    typeof(int), typeof(float), typeof(float)
                });
        }

        private static void Prefix(Faction team)
        {
            PlannedMissionContext.Set(team);
        }

        private static void Finalizer()
        {
            PlannedMissionContext.Clear();
        }
    }

    // Runs inside SendFireMissionPlanned for planned missions, so PlannedMissionContext is set there
    [HarmonyPatch(typeof(ArtilleryBattery), "SendFireMission")]
    public static class DPICMSendFireMissionPatch
    {
        private static void Prefix(ArtilleryBattery __instance)
        {
            DPICMBatteryLoadout.DecideForMission(__instance);
        }
    }

    // Swap in DPICM only for the duration of each shot
    [HarmonyPatch(typeof(ArtilleryBattery), "DoSingleShot")]
    public static class DPICMSingleShotPatch
    {
        private static void Prefix(ArtilleryBattery __instance, out AmmoCodexScriptable[] __state)
        {
            __state = DPICMBatteryLoadout.SwapInDPICM(__instance);
        }

        private static void Finalizer(ArtilleryBattery __instance, AmmoCodexScriptable[] __state)
        {
            DPICMBatteryLoadout.Restore(__instance, __state);
        }
    }
}

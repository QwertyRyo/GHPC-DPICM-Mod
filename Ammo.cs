using GHPC.Audio;
using GHPC.Effects;
using GHPC.Weapons;
using GHPC.Weaponry;
using ModUtil;

namespace GHPC_DPICM_Mod
{
    public class Ammo_DPICM : ModUtil.Module
    {
        public static AmmoType ammo_m483a1;
        public static AmmoCodexScriptable ammo_codex_m483a1;
        public static AmmoType ammo_m46;
        public static AmmoType ammo_m42;

        public bool ammo_cached = false;

        private static int m483a1_cached_index;
        private static int m46_cached_index;
        private static int m42_cached_index;

        public override void UnloadDynamicAssets()
        {
        }

        public override void LoadDynamicAssets()
        {
            // M483A1 dpicm carrier shell
            ammo_m483a1 = new AmmoType
            {
                Name = "M483A1 DPICM",
                Coeff = 0.20f,
                Caliber = 155f,
                RhaPenetration = 500f,
                TntEquivalentKg = 1.814f,
                MuzzleVelocity = 1400f,
                Mass = 11.4f,
                CertainRicochetAngle = 5.0f,
                ShatterOnRicochet = false,
                AlwaysProduceBlast = true,
                DetonateSpallCount = 60,
                MaxSpallRha = 35f,
                SectionalArea = 0.0055f,
                RangedFuseTime = DPICMSubmunitions.FuzeTimeSeconds
            };

            Util.Coalesce(ref ammo_codex_m483a1);
            ammo_codex_m483a1.AmmoType = ammo_m483a1;
            ammo_codex_m483a1.name = "ammo_m483a1";

            LiveRoundMarshaller.LiveRoundVisualType grenade_visual_type = LiveRoundMarshaller.LiveRoundVisualType.Invisible;
            if (DPICMBatteryLoadout.grenade_tracers.Value)
            {
                grenade_visual_type = LiveRoundMarshaller.LiveRoundVisualType.Bullet;
            }

            ammo_m46 = new AmmoType
            {
                Name = "M46",
                Category = AmmoType.AmmoCategory.ShapedCharge,
                ShortName = AmmoType.AmmoShortName.He,
                RhaPenetration = 5f,
                TntEquivalentKg = 0.030f,
                ArmorOptimizations = new AmmoType.ArmorOptimization[0],
                MuzzleVelocity = 100f,
                Mass = 0.385f,
                Coeff = 0.16f,
                SectionalArea = 0.0007f,
                EdgeSetback = 0.07f,
                _radius = 0.015f,
                Caliber = 39f,
                MaximumRange = 2500f,
                CertainRicochetAngle = 0f,
                NutationPenaltyDistance = 0f,
                VisualType = grenade_visual_type,
                UseTracer = DPICMBatteryLoadout.grenade_tracers.Value,
                ImpactAudio = ImpactAudioType.AutocannonExplosive,
                ImpactEffectDescriptor = new ParticleEffectsManager.ImpactEffectDescriptor
                {
                    HasImpactEffect = true,
                    ImpactCategory = ParticleEffectsManager.Category.HighExplosive,
                    EffectSize = ParticleEffectsManager.EffectSize.Autocannon,
                    RicochetType = ParticleEffectsManager.RicochetType.Autocannon,
                    Flags = ParticleEffectsManager.ImpactModifierFlags.Large,
                    MinFilterStrictness = ParticleEffectsManager.FilterStrictness.Medium
                },
                ImpactDecalDescriptor = new ImpactDecalsManager.ImpactDecalDescriptor
                {
                    HasImpactDecal = false,
                    DecalCategory = ImpactDecalsManager.DecalCategory.Explosion,
                    DecalType = ImpactDecalsManager.DecalType.Dent,
                    DecalImpactAngle = ImpactDecalsManager.DecalImpactAngle.High,
                    Flags = ImpactDecalsManager.DecalModifierFlags.VerySmall,
                    MinFilterStrictness = ImpactDecalsManager.DecalFilterStrictness.Low
                },

                ArmingDistance = 0.1f,
                ImpactFuseTime = 0f,
                RangedFuseTime = 14.5f, 
                DetonateSpallCount = 20, 
                SpallMultiplier = 0.1f,
                MinSpallRha = 1f,
                MaxSpallRha = 12f,
                ShatterOnRicochet = false,
                AlwaysProduceBlast = true
            };

            // M42 DPICM shaped charge grenade
            ammo_m42 = new AmmoType();
            Util.ShallowCopy(ammo_m42, ammo_m46);
            ammo_m42.Name = "M42";
            ammo_m42.RhaPenetration = 76f;

            if (!ammo_cached)
            {
                ammo_m483a1.CachedIndex = -1;
                ammo_m46.CachedIndex = -1;
                ammo_m42.CachedIndex = -1;

                Util.CacheAmmo(ammo_m483a1);
                Util.CacheAmmo(ammo_m46);
                Util.CacheAmmo(ammo_m42);

                m483a1_cached_index = ammo_m483a1.CachedIndex;
                m46_cached_index = ammo_m46.CachedIndex;
                m42_cached_index = ammo_m42.CachedIndex;

                ammo_cached = true;
            }
            else
            {
                ammo_m483a1.CachedIndex = m483a1_cached_index;
                ammo_m46.CachedIndex = m46_cached_index;
                ammo_m42.CachedIndex = m42_cached_index;
            }
        }
    }
}

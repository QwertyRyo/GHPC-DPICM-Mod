using System.Linq;
using System.Reflection;
using GHPC.Effects;
using UnityEngine;

namespace ModUtil
{
    public sealed class Util
    {
        public static ImpactEffectsDatabaseScriptable impact_fx_db;

        public static string[] menu_screens = new string[] {
            "MainMenu2_Scene",
            "MainMenu2-1_Scene",
            "t64_menu",
            "leo2_menu"
        };

        public static string[] MenuScreensWithLoader  = new string[] {
            "MainMenu2_Scene",
            "MainMenu2-1_Scene",
            "t64_menu",
            "leo2_menu",
            "LOADER_MENU",
            "LOADER_INITIAL"
        };

        public static void CacheAmmo(AmmoType ammo)
        {
            if (impact_fx_db == null)
            {
                impact_fx_db = Resources.FindObjectsOfTypeAll<ImpactEffectsDatabaseScriptable>()[0];
            }

            int cached_id;
            ImpactDecalsManager.Instance._ImpactDecalsScriptable.CacheNewData(ammo, out cached_id);
            impact_fx_db.CacheNewData(ammo, out cached_id);
            ammo.CachedIndex = cached_id;
        }

        public static void Coalesce<T>(ref T obj) where T : new()
        {
            if (obj != null) return;
            obj = new T();
        }

        public static void ShallowCopy(System.Object dest, System.Object src)
        {
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo[] dest_fields = dest.GetType().GetFields(flags);
            FieldInfo[] src_fields = src.GetType().GetFields(flags);

            foreach (FieldInfo src_field in src_fields)
            {
                FieldInfo dest_field = dest_fields.FirstOrDefault(field => field.Name == src_field.Name);

                if (dest_field != null && !dest_field.IsLiteral)
                {
                    if (src_field.FieldType == dest_field.FieldType)
                    {
                        dest_field.SetValue(dest, src_field.GetValue(src));
                    }
                }
            }
        }
    }
}

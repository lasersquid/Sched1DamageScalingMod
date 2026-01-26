using HarmonyLib;
using MelonLoader;
using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using UnityEngine.Events;






#if MONO_BUILD
using FishNet;
using ScheduleOne.AvatarFramework.Equipping;
using ScheduleOne.Combat;
using ScheduleOne.DevUtilities;
using ScheduleOne.Equipping;
using ScheduleOne.ItemFramework;
using ScheduleOne.NPCs;
using ScheduleOne.NPCs.Behaviour;
using ScheduleOne.PlayerScripts;
using ScheduleOne.PlayerScripts.Health;
using StringArray = string[];
#else
using Il2CppFishNet;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime;
using Il2CppScheduleOne.AvatarFramework.Equipping;
using Il2CppScheduleOne.Combat;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Equipping;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.NPCs.Behaviour;
using Il2CppScheduleOne.NPCs;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.PlayerScripts.Health;
using StringArray = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray;
#endif

namespace DamageScaling
{
    public class Utils
    {
        public static DamageScalingMod Mod;
        private static Assembly S1Assembly;
        private static HashSet<UnityEngine.Object> modifiedWeapons;
        private static Dictionary<string, WeaponForce> originalWeaponForces;
        private static bool initialized = false;

        public static void Initialize(DamageScalingMod mod)
        {
            Mod = mod;
#if !MONO_BUILD
            S1Assembly = AppDomain.CurrentDomain.GetAssemblies().First((Assembly a) => a.GetName().Name == "Assembly-CSharp");
#endif
            modifiedWeapons = new HashSet<UnityEngine.Object>(new UnityObjectComparer());
            originalWeaponForces = new Dictionary<string, WeaponForce>();
            initialized = true;
        }

        public static void Reset()
        {
            if (initialized)
            {
                modifiedWeapons.Clear();
            }
        }

        // Reflection convenience methods.
        // Needed to access private members in mono.
        // Also handles the property-fying of fields in IL2CPP.
        // Treturn cannot be an interface type in IL2CPP; use ToInterface for that.

        public static Treturn GetField<Ttarget, Treturn>(string fieldName, object target) where Treturn : class
        {
            return (Treturn)GetField<Ttarget>(fieldName, target);
        }

        public static object GetField<Ttarget>(string fieldName, object target)
        {
#if MONO_BUILD
            return AccessTools.Field(typeof(Ttarget), fieldName).GetValue(target);
#else
            return AccessTools.Property(typeof(Ttarget), fieldName).GetValue(target);
#endif
        }

        public static void SetField<Ttarget>(string fieldName, object target, object value)
        {
#if MONO_BUILD
            AccessTools.Field(typeof(Ttarget), fieldName).SetValue(target, value);
#else
            AccessTools.Property(typeof(Ttarget), fieldName).SetValue(target, value);
#endif
        }

        public static Treturn GetProperty<Ttarget, Treturn>(string fieldName, object target)
        {
            return (Treturn)GetProperty<Ttarget>(fieldName, target);
        }

        public static object GetProperty<Ttarget>(string fieldName, object target)
        {
            return AccessTools.Property(typeof(Ttarget), fieldName).GetValue(target);
        }

        public static void SetProperty<Ttarget>(string fieldName, object target, object value)
        {
            AccessTools.Property(typeof(Ttarget), fieldName).SetValue(target, value);
        }

        public static Treturn CallMethod<Ttarget, Treturn>(string methodName, object target)
        {
            return (Treturn)CallMethod<Ttarget>(methodName, target, []);
        }

        public static Treturn CallMethod<Ttarget, Treturn>(string methodName, object target, object[] args)
        {
            return (Treturn)CallMethod<Ttarget>(methodName, target, args);
        }

        public static Treturn CallMethod<Ttarget, Treturn>(string methodName, Type[] argTypes, object target, object[] args)
        {
            return (Treturn)CallMethod<Ttarget>(methodName, argTypes, target, args);
        }

        public static object CallMethod<Ttarget>(string methodName, object target)
        {
            return AccessTools.Method(typeof(Ttarget), methodName).Invoke(target, []);
        }

        public static object CallMethod<Ttarget>(string methodName, object target, object[] args)
        {
            return AccessTools.Method(typeof(Ttarget), methodName).Invoke(target, args);
        }

        public static object CallMethod<Ttarget>(string methodName, Type[] argTypes, object target, object[] args)
        {
            return AccessTools.Method(typeof(Ttarget), methodName, argTypes).Invoke(target, args);
        }


        // Type checking and conversion methods

        // In IL2CPP, do a type check before performing a forced cast, returning default (usually null) on failure.
        // In Mono, do a type check before a regular cast, returning default on type check failure.
        // You can't use CastTo with T as an Il2Cpp interface; use ToInterface for that.
#if MONO_BUILD
        public static T CastTo<T>(object o)
        {
            if (o is T)
            {
                return (T)o;
            }
            else
            {
                return default(T);
            }
        }
#else
        public static T CastTo<T>(Il2CppObjectBase o) where T : Il2CppObjectBase
        {
            if (typeof(T).IsAssignableFrom(GetType(o)))
            {
                return (T)System.Activator.CreateInstance(typeof(T), [o.Pointer]);
            }
            return default(T);
        }
#endif

        // Under Il2Cpp, "is" operator only looks at local scope for type info,
        // instead of checking object identity. 
        // Check against actual object type obtained via GetType.
        // In Mono, use standard "is" operator.
        // Will always return false for Il2Cpp interfaces.
#if MONO_BUILD
        public static bool Is<T>(object o)
        {
            return o is T;
        }
#else
        public static bool Is<T>(Il2CppObjectBase o) where T : Il2CppObjectBase
        {
            return typeof(T).IsAssignableFrom(GetType(o));
        }
#endif

        // You can't cast to an interface type in IL2CPP, since interface info is stripped.
        // Use this method to perform a blind cast without type checking.
        // In Mono, just do a regular cast.
#if MONO_BUILD
        public static T ToInterface<T>(object o)
        {
            return (T)o;
        }
#else
        public static T ToInterface<T>(Il2CppObjectBase o) where T : Il2CppObjectBase
        {
            return (T)System.Activator.CreateInstance(typeof(T), [o.Pointer]);
        }
#endif

        // Get actual identity of Il2Cpp objects based on their ObjectClass, and
        // convert between Il2CppScheduleOne and ScheduleOne namespaces.
        // In Mono, return object.GetType or null.
#if MONO_BUILD
        public static Type GetType(object o)
        {
            if (o == null)
            {
                return null;
            }
            return o.GetType();
        }
#else
        public static Type GetType(Il2CppObjectBase o)
        {
            if (o == null)
            {
                return null;
            }

            string typeName = Il2CppType.TypeFromPointer(o.ObjectClass).FullName;
            return S1Assembly.GetType($"Il2Cpp{typeName}");
        }
#endif

        // Convert a System.Action to a unity action.
        public static UnityAction ToUnityAction(Action action)
        {
#if MONO_BUILD
            return new UnityAction(action);
#else
            return DelegateSupport.ConvertDelegate<UnityAction>(action);
#endif
        }

        public static UnityAction<T> ToUnityAction<T>(Action<T> action)
        {
#if MONO_BUILD
            return new UnityAction<T>(action);
#else
            return DelegateSupport.ConvertDelegate<UnityAction<T>>(action);
#endif
        }

        // Convert a delegate to a predicate that IL2CPP ienumerable functions can actually use.
#if MONO_BUILD
        public static Predicate<T> ToPredicate<T>(Func<T, bool> func)
        {
            return new Predicate<T>(func);
        }
#else
        public static Il2CppSystem.Predicate<T> ToPredicate<T>(Func<T, bool> func)
        {
            return DelegateSupport.ConvertDelegate<Il2CppSystem.Predicate<T>>(func);
        }
#endif

        public static void Log(string message)
        {
            Mod.LoggerInstance.Msg(message);
        }

        public static void Warn(string message)
        {
            Mod.LoggerInstance.Warning(message);
        }

        public static void Debug(string message)
        {
            if (GetMelonPref<bool>("DebugLog"))
            {
                Mod.LoggerInstance.Msg(message);
            }
        }

        public static void PrintException(Exception e)
        {
            Warn($"Exception: {e.GetType().Name} - {e.Message}");
            Warn($"Source: {e.Source}");
            Warn($"{e.StackTrace}");
            if (e.InnerException != null)
            {
                Warn($"Inner exception: {e.InnerException.GetType().Name} - {e.InnerException.Message}");
                Warn($"Source: {e.InnerException.Source}");
                Warn($"{e.InnerException.StackTrace}");
                if (e.InnerException.InnerException != null)
                {
                    Warn($"Inner inner exception: {e.InnerException.InnerException.GetType().Name} - {e.InnerException.InnerException.Message}");
                    Warn($"Source: {e.InnerException.InnerException.Source}");
                    Warn($"{e.InnerException.InnerException.StackTrace}");
                }
            }
        }

        // Check if a particular MelonMod is loaded.
        public static bool OtherModIsLoaded(string modName)
        {
            List<MelonBase> registeredMelons = new List<MelonBase>(MelonBase.RegisteredMelons);
            MelonBase melon = registeredMelons.Find(new Predicate<MelonBase>(m => m.Info.Name == modName));
            return (melon != null);
        }

        // Compare unity objects by their instance ID
        public class UnityObjectComparer : IEqualityComparer<UnityEngine.Object>
        {
            public bool Equals(UnityEngine.Object a, UnityEngine.Object b)
            {
                return a.GetInstanceID() == b.GetInstanceID();
            }

            public int GetHashCode(UnityEngine.Object item)
            {
                return item.GetInstanceID();
            }
        }

        public static T GetMelonPref<T>(string pref)
        {
            return Mod.melonPrefs.GetEntry<T>(pref).Value;
        }


        // Mod-specific helper functions

        public static bool HasWeaponBeenAdded(UnityEngine.Object weapon)
        {
            return modifiedWeapons.Contains(weapon);
        }

        public static void AddWeapon(UnityEngine.Object weapon)
        {
            modifiedWeapons.Add(weapon);
        }

        public static WeaponForce GetOriginalWeaponForce(string id)
        {
            return originalWeaponForces.GetValueOrDefault(id);
        }

        public static void AddOriginalWeaponForce(string id, WeaponForce weaponForce)
        {
            if (!originalWeaponForces.ContainsKey(id))
            {
                Debug($"Added weapon {id} with damage {weaponForce.minDamage}-{weaponForce.maxDamage} and force {weaponForce.minForce}-{weaponForce.maxForce}.");
                originalWeaponForces.Add(id, weaponForce);
            }
        }
    }

    public class WeaponForce 
    {
        public float minDamage;
        public float maxDamage;
        public float minForce;
        public float maxForce;
        public WeaponForce(float minDamage, float maxDamage, float minForce, float maxForce)
        {
            this.minDamage = minDamage;
            this.maxDamage = maxDamage;
            this.minForce = minForce;
            this.maxForce = maxForce;
        }
    }

    [HarmonyPatch]
    public class DamageScalingPatches
    {
        [HarmonyPatch(typeof(PunchController), "Punch")]
        [HarmonyPrefix]
        public static void PunchPrefix(PunchController __instance)
        {
            string id = "playerpunch";
            WeaponForce origForce = Utils.GetOriginalWeaponForce(id);
            if (origForce == null)
            {
                origForce = new WeaponForce(__instance.MinPunchDamage, __instance.MaxPunchDamage, __instance.MinPunchForce, __instance.MaxPunchForce);
                Utils.AddOriginalWeaponForce(id, origForce);
            }
        
            float damageMultiplier = Utils.GetMelonPref<float>("PunchDamageMultiplier");
            float forceMultiplier = Utils.GetMelonPref<float>("PunchForceMultiplier");

            __instance.MinPunchDamage = origForce.minDamage * damageMultiplier;
            __instance.MaxPunchDamage = origForce.maxDamage * damageMultiplier;
            __instance.MinPunchForce = origForce.minForce * forceMultiplier;
            __instance.MaxPunchForce = origForce.maxForce * forceMultiplier;
        }

        // Modified NPC weapons. Maybe in the future this can be a full feature?
        // [HarmonyPatch(typeof(AvatarWeapon), "Equip")]
        // [HarmonyPrefix]
        public static void EquipPrefix(AvatarWeapon __instance)
        {
            if (Utils.GetField<AvatarWeapon, Avatar>("avatar", __instance) == Player.Local.Avatar)
            {
                if (!Utils.HasWeaponBeenAdded(__instance))
                {
                    if (Utils.Is<AvatarMeleeWeapon>(__instance))
                    {
                        AvatarMeleeWeapon weapon = Utils.CastTo<AvatarMeleeWeapon>(__instance);
                        weapon.Damage *= Utils.GetMelonPref<float>("MeleeDamageMultiplier");
                        weapon.ImpactForce *= Utils.GetMelonPref<float>("MeleeForceMultiplier");
                    }
                    else if (Utils.Is<AvatarRangedWeapon>(__instance))
                    {
                        AvatarRangedWeapon weapon = Utils.CastTo<AvatarRangedWeapon>(__instance);
                        weapon.Damage *= Utils.GetMelonPref<float>("RangedDamageMultiplier");
                        weapon.ImpactForce *= Utils.GetMelonPref<float>("RangedForceMultiplier");
                    }
                    else
                    {
                        Utils.Warn($"Weapon {__instance.name} ({Utils.GetType(__instance)}) isn't melee or ranged?");
                    }
                    Utils.AddWeapon(__instance);
                }
            }
        }
        
        [HarmonyPatch(typeof(Equippable_MeleeWeapon), "Equip")]
        [HarmonyPostfix]
        public static void EquippableMeleeWeaponEquipPostfix(Equippable_MeleeWeapon __instance)
        {
            string id = Utils.GetField<Equippable_MeleeWeapon, ItemInstance>("itemInstance", __instance).Definition.ID;
            WeaponForce origForce = Utils.GetOriginalWeaponForce(id);
            if (origForce == null)
            {
                origForce = new WeaponForce(__instance.MinDamage, __instance.MaxDamage, __instance.MinForce, __instance.MaxForce);
                Utils.AddOriginalWeaponForce(id, origForce);
            }

            float damageMultiplier = Utils.GetMelonPref<float>("MeleeDamageMultiplier");
            float forceMultiplier = Utils.GetMelonPref<float>("MeleeForceMultiplier");
            __instance.MinDamage = origForce.minDamage * damageMultiplier;
            __instance.MaxDamage = origForce.maxDamage * damageMultiplier;
            __instance.MinForce  = origForce.minForce * forceMultiplier;
            __instance.MaxForce  = origForce.maxForce * forceMultiplier;
        }

        [HarmonyPatch(typeof(Equippable_RangedWeapon), "Equip")]
        [HarmonyPostfix]
        public static void EquippableRangedWeaponEquipPostfix(Equippable_RangedWeapon __instance)
        {
            string id = Utils.GetField<Equippable_MeleeWeapon, ItemInstance>("itemInstance", __instance).Definition.ID;
            WeaponForce origForce = Utils.GetOriginalWeaponForce(id);
            if (origForce == null)
            {
                origForce = new WeaponForce(__instance.Damage, __instance.Damage, __instance.ImpactForce, __instance.ImpactForce);
                Utils.AddOriginalWeaponForce(id, origForce);
            }

            float damageMultiplier = Utils.GetMelonPref<float>("RangedDamageMultiplier");
            float forceMultiplier = Utils.GetMelonPref<float>("RangedForceMultiplier");
            __instance.Damage      = origForce.minDamage * damageMultiplier;
            __instance.ImpactForce = origForce.minForce * forceMultiplier;
        }

        [HarmonyPatch(typeof(PlayerHealth), "TakeDamage")]
        [HarmonyPrefix]
        public static void TakeDamagePrefix(PlayerHealth __instance, ref float damage)
        {
            damage *= Utils.GetMelonPref<float>("DamageTakenMultiplier");
        }

        [HarmonyPatch(typeof(PursuitBehaviour), "UpdateArrest")]
        [HarmonyPrefix]
        public static void UpdateArrestPrefix(ref float tick)
        {
            float arrestSpeedMultiplier = Mathf.Max(float.Epsilon, Utils.GetMelonPref<float>("ArrestSpeedMultiplier"));
            tick *= arrestSpeedMultiplier;
        }
    }
}
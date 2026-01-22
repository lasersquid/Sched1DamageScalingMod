using HarmonyLib;
using MelonLoader;
using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using UnityEngine.Events;

#if MONO_BUILD
using FishNet;
using StringArray = string[];
using ScheduleOne.NPCs;
using ScheduleOne.PlayerScripts;
#else
using Il2CppFishNet;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime;
using Il2CppScheduleOne.Combat;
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

        public static void Initialize(DamageScalingMod mod)
        {
            Mod = mod;
#if !MONO_BUILD
            S1Assembly = AppDomain.CurrentDomain.GetAssemblies().First((Assembly a) => a.GetName().Name == "Assembly-CSharp");
#endif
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
    }


    [HarmonyPatch]
    public class DamageScalingPatches
    {
        [HarmonyPatch(typeof(PlayerHealth), "TakeDamage")]
        [HarmonyPrefix]
        public static void TakeDamagePrefix(PlayerHealth __instance, ref float damage)
        {
            damage = damage * Utils.GetMelonPref<float>("DamageTakenMultiplier");
        }

        [HarmonyPatch(typeof(NPC), "ReceiveImpact")]
        [HarmonyPrefix]
        public static void NPCReceiveImpactPrefix(NPC __instance, ref Impact impact)
        {
            Player player;
            if (impact.IsPlayerImpact(out player))
            {
                impact.ImpactDamage = impact.ImpactDamage * Utils.GetMelonPref<float>("DamageDealtMultiplier");
            }
        }
    }
}


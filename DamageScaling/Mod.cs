using MelonLoader;
using HarmonyLib;

[assembly: MelonInfo(typeof(DamageScaling.DamageScalingMod), "DamageScaling", "1.0.0", "lasersquid", null)]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace DamageScaling
{
    public class DamageScalingMod : MelonMod
    {
        public MelonPreferences_Category melonPrefs;
        public HarmonyLib.Harmony harmony = new HarmonyLib.Harmony("com.lasersquid.damagescaling");

        public override void OnInitializeMelon()
        {
            InitializeMelonPreferences();
            Utils.Initialize(this);
            LoggerInstance.Msg("Initialized.");
        }

        public override void OnPreferencesSaved()
        {
            Utils.Reset();
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            base.OnSceneWasUnloaded(buildIndex, sceneName);
            if (sceneName.ToLower().Contains("main") || sceneName.ToLower().Contains("tutorial"))
            {
                Utils.Reset();
            }
        }

        private void InitializeMelonPreferences()
        {
            melonPrefs = MelonPreferences.CreateCategory("DamageScaling", "Damage Scaling");
            melonPrefs.SetFilePath("UserData/DamageScaling.cfg", true, false);

            melonPrefs.CreateEntry<float>("DamageTakenMultiplier", 1f, "Modify damage taken (0.5=half, 2=double)", false);
            melonPrefs.CreateEntry<float>("PunchDamageMultiplier", 1f, "Modify punch damage", false);
            melonPrefs.CreateEntry<float>("PunchForceMultiplier", 1f, "Modify punch force", false);
            melonPrefs.CreateEntry<float>("MeleeDamageMultiplier", 1f, "Modify melee weapon damage", false);
            melonPrefs.CreateEntry<float>("MeleeForceMultiplier", 1f, "Modify melee weapon force", false);
            melonPrefs.CreateEntry<float>("RangedDamageMultiplier", 1f, "Modify ranged weapon damage", false);
            melonPrefs.CreateEntry<float>("RangedForceMultiplier", 1f, "Modify ranged weapon force", false);
            melonPrefs.CreateEntry<float>("ArrestSpeedMultiplier", 1f, "Modify arrest speed", false);
            melonPrefs.CreateEntry<bool>("DebugLog", false, "Print debug logs", false);

            melonPrefs.SaveToFile(false);
        }
    }
}

// To do list:
// - Modify damage taken by player - done
// - Modify punch, melee, ranged damage - done
// - Modify punch, melee, ranged force - done
// - Modify NPC weapon damage & force - maybe
// - Slow down arrest meter - done


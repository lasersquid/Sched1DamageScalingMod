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

        private void InitializeMelonPreferences()
        {
            melonPrefs = MelonPreferences.CreateCategory("DamageScaling", "Damage Scaling");
            melonPrefs.SetFilePath("UserData/DamageScaling.cfg", true, false);

            melonPrefs.CreateEntry<float>("DamageTakenMultiplier", 1f, "Modify damage taken (0.5=half, 2=double)", false);
            melonPrefs.CreateEntry<float>("DamageDealtMultiplier", 1f, "Modify damage dealt by player (0.5=half, 2=double)", false);

            melonPrefs.SaveToFile(false);
        }
    }
}

// To do list:
// - Modify damage taken by player
// - Modify damage dealt by player to NPCs


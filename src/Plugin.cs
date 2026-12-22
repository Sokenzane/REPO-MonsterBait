using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace MonsterBait
{
    [BepInPlugin(Guid, "MonsterBait", Version)]
    [BepInDependency("REPOLib", BepInDependency.DependencyFlags.HardDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "Sokenzane.MonsterBait";
        public const string Version = "1.0.4";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);
            var go = new GameObject("MonsterBait.Runtime") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Lure>();
            go.AddComponent<DevMenu>();
            go.AddComponent<LangRefresh>();
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo("Monster Bait " + Version + " loaded.");
        }
    }

    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled, ShowCymbals, ShowDisco, ShowFanfare, ShowBreakdance, CallNearest, Distract, DevMenuEnabled;
        internal static ConfigEntry<int> PriceK, MaxInShop, MaxOwned;
        internal static ConfigEntry<float> Volume, FuseSeconds, ShowSeconds, LureRadius, DistractRadius, DistractedGrace;
        internal static ConfigEntry<string> DevMenuKey;

        public static void Bind(ConfigFile f)
        {
            ConfigEntry<int> I(string s, string n, int v, int min, int max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<int>(min, max)));
            ConfigEntry<float> F(string s, string n, float v, float min, float max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<float>(min, max)));

            Enabled = f.Bind("1. General", "Enabled", true, "Sell the bait robot in the shop. Every player needs the mod. Takes effect after a game restart.");
            Volume = F("1. General", "Volume", 1f, 0f, 2f, "Volume of the bait's music and sounds on this computer.");

            PriceK = I("2. Shop", "PriceK", 3, 1, 20, "Price in the shop, in thousands ($3K by default). Takes effect after a game restart.");
            MaxInShop = I("2. Shop", "MaxInShop", 2, 1, 6, "Most baits for sale in one shop visit. Takes effect after a game restart.");
            MaxOwned = I("2. Shop", "MaxOwned", 4, 1, 10, "Most baits the team can own at once. Takes effect after a game restart.");

            FuseSeconds = F("3. Bait", "FuseSeconds", 1.5f, 0f, 6f, "Seconds between switching it on and the start of the show (it winds itself up).");
            ShowSeconds = F("3. Bait", "ShowSeconds", 25f, 5f, 120f, "Length of the show. Picking it up pauses it. When it's over the robot breaks.");
            ShowCymbals = f.Bind("3. Bait", "Cymbals", true, "Allow the cymbals show.");
            ShowDisco = f.Bind("3. Bait", "Disco", true, "Allow the disco show.");
            ShowFanfare = f.Bind("3. Bait", "Fanfare", true, "Allow the trumpet show.");
            ShowBreakdance = f.Bind("3. Bait", "Breakdance", true, "Allow the breakdance show.");

            LureRadius = F("4. Lure", "Radius", 30f, 5f, 100f, "Monsters within this many metres walk to the bait while it plays.");
            CallNearest = f.Bind("4. Lure", "CallNearest", true, "If no monster is in range, the nearest one in the level comes instead.");
            Distract = f.Bind("4. Lure", "Distract", true, "Monsters standing at the bait only have eyes for the show: they don't notice players (they still fight back if hurt).");
            DistractRadius = F("4. Lure", "DistractRadius", 5f, 1f, 15f, "How close to the bait a monster must be to be distracted.");
            DistractedGrace = F("4. Lure", "DistractedGrace", 6f, 0f, 30f, "A monster still counts as lured this many seconds after the show stops pulling it (for Taxman Contracts' Bait & Kill).");

            DevMenuEnabled = f.Bind("5. Dev", "DevMenuEnabled", false, "Host test menu.");
            DevMenuKey = f.Bind("5. Dev", "DevMenuKey", "End", KeyChoices.Describe("Opens the test menu (also reachable from the Sokenzane Dev Hub, F9)."));
        }
    }
}

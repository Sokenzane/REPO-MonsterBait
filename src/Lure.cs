using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace MonsterBait
{
    /// <summary>
    /// Host side: while a bait plays, monsters in range are sent to investigate it (re-sent every 1.5 s so they
    /// stay), and the ones standing at the bait are "distracted": their vision is switched off, so they don't
    /// notice players. Monsters already chasing someone are left alone. Also counts monsters killed while
    /// lured, for other mods (Taxman Contracts' Bait &amp; Kill contract).
    /// </summary>
    internal sealed class Lure : MonoBehaviour
    {
        internal static Lure Instance { get; private set; }
        const float Period = 1.5f, DistractPeriod = .25f;

        /// <summary>Last time each monster was pulled by a bait (host clock).</summary>
        static readonly Dictionary<Enemy, float> LastLured = new Dictionary<Enemy, float>();
        static object level;
        internal static int Kills { get; private set; }
        internal static int LuredNow => LastLured.Count(kv => kv.Key && Time.time - kv.Value < Period * 1.5f);

        float nextLure, nextDistract;

        void Awake() => Instance = this;

        static bool Host => GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();
        internal static bool InLevel => GameManager.instance && RunManager.instance && LevelGenerator.Instance && SemiFunc.RunIsLevel();

        void Update()
        {
            CheckLevel();
            if (!Host || !InLevel) return;
            float now = Time.time;
            if (now >= nextLure)
            {
                nextLure = now + Period;
                foreach (var b in BaitItem.All) if (b && b.Luring) Pull(b, false);
            }
            if (now >= nextDistract && ModConfig.Distract.Value)
            {
                nextDistract = now + DistractPeriod;
                foreach (var b in BaitItem.All) if (b && b.Luring) Distract(b);
            }
        }

        static void CheckLevel()
        {
            object current = LevelGenerator.Instance;
            if (ReferenceEquals(current, level)) return;
            level = current;
            LastLured.Clear();
            Kills = 0;
        }

        /// <summary>First call of a show: a loud start, and every monster in range comes at once.</summary>
        internal static void ShowStarted(BaitItem b)
        {
            if (!Host || !InLevel || !b) return;
            Pull(b, true);
            if (Instance) Instance.nextLure = Time.time + Period;
        }

        static IEnumerable<Enemy> Monsters()
        {
            var director = EnemyDirector.instance;
            if (!director || director.enemiesSpawned == null) yield break;
            foreach (var p in director.enemiesSpawned)
            {
                if (!p || !p.Spawned || !p.Enemy) continue;
                var e = p.Enemy;
                if (!e.HasStateInvestigate || !e.StateInvestigate) continue;
                if (e.HasHealth && e.Health && (e.Health.dead || e.Health.deadImpulse)) continue;
                yield return e;
            }
        }

        static void Pull(BaitItem b, bool first)
        {
            var pos = b.Position;
            float radius = ModConfig.LureRadius.Value;
            int pulled = 0;
            Enemy nearest = null;
            float nearestD = float.MaxValue;
            foreach (var e in Monsters())
            {
                float d = Vector3.Distance(e.transform.position, pos);
                if (d < nearestD && !e.CheckChase()) { nearest = e; nearestD = d; }
                if (d > radius) continue;
                if (Send(e, pos)) pulled++;
            }
            if (pulled == 0 && nearest && ModConfig.CallNearest.Value && Send(nearest, pos))
            {
                pulled++;
                if (first) Plugin.Log.LogInfo($"No monster within {radius:0} m: calling {nearest.EnemyParent?.enemyName} from {nearestD:0} m.");
            }
            if (first) Plugin.Log.LogInfo($"Bait show started, {pulled} monster(s) lured.");
        }

        static bool Send(Enemy e, Vector3 pos)
        {
            if (e.CheckChase()) return false; // busy with a player: leave it to the game
            LastLured[e] = Time.time;
            // Close enough already: don't make it walk back and forth, just keep it here.
            if (Vector3.Distance(e.transform.position, pos) < 1.2f) return true;
            e.StateInvestigate.Set(pos, false);
            return true;
        }

        static void Distract(BaitItem b)
        {
            var pos = b.Position;
            float r = ModConfig.DistractRadius.Value;
            foreach (var e in Monsters())
            {
                if (!LastLured.ContainsKey(e) || e.CheckChase()) continue;
                if (Vector3.Distance(e.transform.position, pos) > r) continue;
                LastLured[e] = Time.time;
                if (e.Vision) e.Vision.DisableVision(DistractPeriod * 2.2f);
                e.DisableChaseTimer = Mathf.Max(e.DisableChaseTimer, DistractPeriod * 2.2f);
            }
        }

        /// <summary>True if the monster is being pulled by a bait, or was within the grace time.</summary>
        internal static bool IsLured(Enemy e)
        {
            if (!e || !LastLured.TryGetValue(e, out float t)) return false;
            return Time.time - t <= Period * 1.5f + ModConfig.DistractedGrace.Value;
        }

        [HarmonyPatch(typeof(EnemyHealth), "Death")]
        static class EnemyDeath
        {
            [HarmonyPrefix]
            static void Prefix(EnemyHealth __instance)
            {
                try
                {
                    if (!Host || !InLevel || !__instance) return;
                    var e = __instance.enemy;
                    if (!IsLured(e)) return;
                    Kills++;
                    LastLured.Remove(e);
                    Plugin.Log.LogInfo($"{e.EnemyParent?.enemyName} killed while lured by a bait ({Kills} this level).");
                }
                catch (System.Exception ex) { Plugin.Log.LogWarning("Bait kill check failed: " + ex.Message); }
            }
        }

        /// <summary>Dev: count a kill as if a lured monster died.</summary>
        internal static void DebugKill() => Kills++;
    }
}

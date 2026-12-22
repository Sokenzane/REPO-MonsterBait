using System;
using System.Linq;
using System.Text;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace MonsterBait
{
    /// <summary>
    /// Builds the shop item at startup. The mod ships no Unity asset bundle: it copies a vanilla grenade
    /// (its physics, grabbing, inventory slot, on/off toggle and networking are exactly what a throwable
    /// gadget needs), strips the grenade's own behaviour and looks, puts the robot model and a fitting
    /// collider in, and registers the copy with REPOLib as a new item, "Monster Bait".
    /// </summary>
    internal static class BaitPrefab
    {
        internal const string PrefabName = "Item Monster Bait";
        internal static Item Item { get; private set; }
        internal static GameObject Prefab { get; private set; }
        static bool tried;

        // Robot box (item root space, metres): the model's feet are at -HalfHeight.
        internal static readonly Vector3 BoxSize = new Vector3(.20f, .30f, .15f);
        internal static float HalfHeight => BoxSize.y * .5f;

        static readonly string[] Templates = { "Item Grenade Stun", "Item Grenade Explosive", "Item Grenade Shockwave", "Item Grenade Duct Taped" };

        // The game fills StatsManager.itemDictionary in LoadItemsFromFolder (inside RunStartStats); REPOLib adds
        // registered items in its RunStartStats postfix, right after. So we build from the game's own list here.
        [HarmonyPatch(typeof(StatsManager), "LoadItemsFromFolder")]
        static class StatsManagerLoadItems
        {
            [HarmonyPostfix]
            static void Postfix(StatsManager __instance) => Build(__instance);
        }

        internal static void Build(StatsManager stats)
        {
            if (tried) return;
            if (!ModConfig.Enabled.Value) { tried = true; Plugin.Log.LogInfo("Monster Bait is turned off: not added to the shop."); return; }
            try
            {
                var items = stats && stats.itemDictionary != null && stats.itemDictionary.Count > 0
                    ? stats.itemDictionary.Values.ToArray()
                    : Resources.LoadAll<Item>(stats ? stats.folderPath : "ScriptableObjects");
                if (items.Length == 0) { Plugin.Log.LogWarning("The game's item list is empty for now; trying again at the next load."); return; }
                tried = true;
                Item template = null;
                foreach (var name in Templates)
                {
                    template = items.FirstOrDefault(i => i && i.name == name);
                    if (template) break;
                }
                if (!template) template = items.FirstOrDefault(i => i && i.itemType == SemiFunc.itemType.grenade && i.prefab != null && i.prefab.IsValid());
                if (!template)
                {
                    Plugin.Log.LogError($"No grenade found among the game's {items.Length} items to build the bait from: the bait is not in the shop. Items: "
                        + string.Join(", ", items.Where(i => i).Select(i => i.name + " (" + i.itemType + ")")));
                    return;
                }
                GameObject source = null;
                try { source = template.prefab.Prefab; } catch (Exception e) { Plugin.Log.LogWarning("PrefabRef load failed: " + e.Message); }
                if (!source) source = Resources.Load<GameObject>(template.prefab.ResourcePath);
                if (!source) { Plugin.Log.LogError("Could not load " + template.prefab.ResourcePath + ": the bait is not in the shop."); return; }

                var holder = new GameObject("MonsterBait.Prefabs");
                holder.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(holder);
                holder.hideFlags = HideFlags.HideAndDontSave;

                var go = UnityEngine.Object.Instantiate(source, holder.transform);
                go.name = PrefabName;
                Plugin.Log.LogInfo("Building the bait from \"" + template.name + "\":\n" + Describe(go.transform, 0));
                Strip(go);
                FitCollider(go);
                var visual = new GameObject("BaitVisual");
                visual.transform.SetParent(go.transform, false);
                visual.transform.localPosition = new Vector3(0, -HalfHeight, 0);
                BaitModel.Build(visual.transform);
                AddSounds(go);
                go.AddComponent<BaitItem>();

                var item = ScriptableObject.Instantiate(template);
                item.name = PrefabName;
                item.itemName = Lang.T("Monster Bait", "Appât à monstres");
                item.itemNameLocalized = null;
                item.description = Lang.T("A wind-up robot that puts on a show. Monsters can't resist it.", "Un robot à remonter qui fait son show. Les monstres ne peuvent pas résister.");
                item.disabled = false;
                item.status = Item.Status.Finalized;
                item.itemType = SemiFunc.itemType.grenade;
                item.itemSecretShopType = SemiFunc.itemSecretShopType.none;
                item.maxAmount = ModConfig.MaxOwned.Value;
                item.maxAmountInShop = ModConfig.MaxInShop.Value;
                item.maxPurchase = false;
                item.minPlayerCount = 1;
                item.physicalItem = true;
                var value = ScriptableObject.CreateInstance<Value>();
                value.name = "Value - Monster Bait";
                // The shop pays out value * 4 rounded up to the next thousand.
                float raw = ModConfig.PriceK.Value * 1000f / 4f;
                value.valueMin = raw - 40f;
                value.valueMax = raw;
                item.value = value;
                item.prefab = new PrefabRef();

                var attributes = go.GetComponent<ItemAttributes>();
                attributes.item = item;
                var registered = REPOLib.Modules.Items.RegisterItem(attributes);
                if (registered == null) { Plugin.Log.LogError("REPOLib refused the bait item."); return; }
                Item = item;
                Prefab = go;
                Plugin.Log.LogInfo($"Monster Bait is in the shop (${ModConfig.PriceK.Value}K, up to {item.maxAmountInShop} per visit).");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Could not build the bait item: " + e);
            }
        }

        /// <summary>Removes the grenade's behaviour, effects and looks; keeps physics, grab, inventory, toggle, networking.</summary>
        static void Strip(GameObject go)
        {
            // Behaviour scripts first (some reference the others).
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            {
                if (!c) continue;
                string n = c.GetType().Name;
                if (n.StartsWith("ItemGrenade") || n == "ParticleScriptExplosion" || n == "StunExplosion" || n == "HurtCollider" || n == "ItemBattery")
                    UnityEngine.Object.DestroyImmediate(c);
            }
            // Looks: every renderer, light and particle system the grenade had.
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true)) { var e = p.emission; e.enabled = false; p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }

            var toggle = go.GetComponent<ItemToggle>();
            if (toggle) toggle.autoTurnOffWhenEquipped = true;

            var view = go.GetComponent<PhotonView>();
            if (view && view.ObservedComponents != null) view.ObservedComponents.RemoveAll(c => !c);
        }

        /// <summary>
        /// The robot's two sound sources (music, one-shots), after the grenade's own. They are made here, while the
        /// prefab is inactive: a source added to a live object starts at once without a clip, and because the grenade
        /// also has a low-pass filter Unity then logs "Only custom filters can be played" for each one.
        /// </summary>
        static void AddSounds(GameObject go)
        {
            foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) if (!a.clip) a.playOnAwake = false;
            // REPOLib checks every source's mixer group when the item is registered: use the grenade's.
            var group = go.GetComponentsInChildren<AudioSource>(true).Select(a => a.outputAudioMixerGroup).FirstOrDefault(g => g);
            for (int i = 0; i < 2; i++)
            {
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = group;
            }
        }

        /// <summary>Replaces the grenade's solid colliders with one box the size of the robot.</summary>
        static void FitCollider(GameObject go)
        {
            var solids = go.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger).ToList();
            var first = solids.FirstOrDefault();
            var holder = new GameObject("BaitCollider");
            holder.transform.SetParent(go.transform, false);
            if (first)
            {
                holder.layer = first.gameObject.layer;
                holder.tag = first.gameObject.tag;
            }
            var box = holder.AddComponent<BoxCollider>();
            box.size = BoxSize;
            if (first) box.sharedMaterial = first.sharedMaterial;
            holder.AddComponent<PhysGrabObjectCollider>();
            foreach (var c in solids)
            {
                var grab = c.GetComponent<PhysGrabObjectCollider>();
                if (grab) UnityEngine.Object.DestroyImmediate(grab);
                UnityEngine.Object.DestroyImmediate(c);
            }
        }

        static string Describe(Transform t, int depth)
        {
            var sb = new StringBuilder();
            sb.Append(new string(' ', depth * 2)).Append(t.name).Append("  [")
              .Append(string.Join(", ", t.GetComponents<Component>().Where(c => c).Select(c => c.GetType().Name)))
              .Append("]\n");
            if (depth < 4) foreach (Transform child in t) sb.Append(Describe(child, depth + 1));
            return sb.ToString();
        }
    }
}

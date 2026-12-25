using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterBait
{
    /// <summary>Host test menu (default key End, also listed in the Sokenzane Dev Hub on F9).</summary>
    internal sealed partial class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance { get; private set; }
        public bool IsOpen { get; set; }
        int index, show;
        string status = "";
        void Awake() => Instance = this;

        static string[] ShowNames => Lang.French ? new[] { "Cymbales", "Disco", "Fanfare", "Breakdance" } : new[] { "Cymbals", "Disco", "Fanfare", "Breakdance" };

        string[] Rows => Lang.French ? new[]
        {
            "Faire apparaître un appât devant moi",
            "Lancer l'appât le plus proche",
            "Compter un monstre appâté tué (test)",
            "Éloigner le monstre le plus proche à 20 m",
            "État",
        } : new[]
        {
            "Spawn a bait in front of me",
            "Play the nearest bait now",
            "Count a lured kill (contract test)",
            "Teleport the nearest monster 20 m away",
            "Status",
        };

        void Update()
        {
            var kb = Keyboard.current;
            bool host = GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();
            if (kb == null || !ModConfig.DevMenuEnabled.Value || !host) { IsOpen = false; return; }
            if (kb[KeyChoices.Parse(ModConfig.DevMenuKey.Value, Key.End)].wasPressedThisFrame) IsOpen = !IsOpen;
            if (!IsOpen) return;
            int n = Rows.Length;
            if (kb.upArrowKey.wasPressedThisFrame) index = (index + n - 1) % n;
            if (kb.downArrowKey.wasPressedThisFrame) index = (index + 1) % n;
            if (index == 1 && kb.leftArrowKey.wasPressedThisFrame) show = (show + 3) % 4;
            if (index == 1 && kb.rightArrowKey.wasPressedThisFrame) show = (show + 1) % 4;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                DevPanel.Remember("Monster Bait", Rows[index] + (index == 1 ? "  " + ShowNames[show] : ""));
                try { status = Run(index); }
                catch (System.Exception e) { status = Lang.T("Failed, see the log.", "Échec, voir le log."); Plugin.Log.LogError(e); }
            }
        }

        /// <summary>Dev: where the player is. Once dead, the floor under the ghost or spectator camera, because the avatar stays where it died.</summary>
        internal static Vector3 Viewer(PlayerAvatar me)
        {
            if (!me.isDisabled && !me.deadSet || !Camera.main) return me.transform.position;
            var eye = Camera.main.transform.position;
            return Physics.Raycast(eye, Vector3.down, out var floor, 5f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore) ? floor.point : eye;
        }

        string Run(int i)
        {
            var me = PlayerAvatar.instance;
            if (!me) return Lang.T("No player.", "Pas de joueur.");
            var cam = Camera.main ? Camera.main.transform : me.transform;
            var from = Viewer(me);
            switch (i)
            {
                case 0:
                    if (BaitPrefab.Item == null) return Lang.T("The bait item isn't registered (see the log).", "L'objet appât n'est pas enregistré (voir le log).");
                    var at = cam.position + cam.forward * 1.2f;
                    var go = REPOLib.Modules.Items.SpawnItem(BaitPrefab.Item, at, Quaternion.Euler(0, cam.eulerAngles.y + 180f, 0));
                    return go ? Lang.T("Bait spawned. Grab it and press E to switch it on.", "Appât posé. Prends-le et appuie sur E pour l'allumer.") : Lang.T("Spawn failed, see the log.", "Échec, voir le log.");
                case 1:
                    var b = BaitItem.All.Where(x => x).OrderBy(x => Vector3.Distance(x.Position, from)).FirstOrDefault();
                    if (!b) return Lang.T("No bait in this level.", "Aucun appât dans ce niveau.");
                    b.ForceShow((ShowKind)show);
                    return Lang.T(ShowNames[show] + " show started.", "Show " + ShowNames[show] + " lancé.");
                case 2:
                    Lure.DebugKill();
                    return Lang.T("Lured kills this level: ", "Monstres appâtés tués ce niveau : ") + Lure.Kills;
                case 3:
                    var e = EnemyDirector.instance ? EnemyDirector.instance.enemiesSpawned.Where(p => p && p.Spawned && p.Enemy)
                        .Select(p => p.Enemy).OrderBy(x => Vector3.Distance(x.transform.position, from)).FirstOrDefault() : null;
                    if (!e) return Lang.T("No monster spawned.", "Aucun monstre présent.");
                    var points = SemiFunc.LevelPointsGetPlayerDistance(from, 18f, 26f);
                    if (points == null || points.Count == 0) return Lang.T("No level point 18-26 m away.", "Aucun point du niveau à 18-26 m.");
                    e.EnemyTeleported(points[Random.Range(0, points.Count)].transform.position);
                    return Lang.T("Moved " + e.EnemyParent.enemyName + " away.", e.EnemyParent.enemyName + " éloigné.");
                case 4:
                    return Lang.T($"Baits {BaitItem.All.Count(x => x)}, playing {MonsterBaitApi.ActiveBaits()}, monsters lured {Lure.LuredNow}, lured kills {Lure.Kills}", $"Appâts {BaitItem.All.Count(x => x)}, en show {MonsterBaitApi.ActiveBaits()}, monstres attirés {Lure.LuredNow}, tués {Lure.Kills}");
            }
            return "";
        }

        internal static readonly Color Accent = new Color(1f, .55f, .15f);
        void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            var labels = Rows;
            var rows = new DevPanel.Row[labels.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = i == 1 ? DevPanel.Row.Choice(labels[i], ShowNames[show]) : labels[i];
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Monster Bait", Accent, null, rows, index, null, status, null,
                Lang.T($"Up/Down: choose   Left/Right: show   Enter: run   {key}: close", $"Haut/Bas : choisir   Gauche/Droite : show   Entrée : lancer   {key} : fermer"));
        }
    }
}

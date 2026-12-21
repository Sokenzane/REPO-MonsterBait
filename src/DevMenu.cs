using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterBait
{
    /// <summary>Host test menu (default key End, also listed in the Sokenzane Dev Hub on F9).</summary>
    internal sealed class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance { get; private set; }
        public bool IsOpen { get; set; }
        int index, show;
        string status = "";
        void Awake() => Instance = this;

        static string[] ShowNames => Lang.French ? new[] { "Cymbales", "Disco", "Fanfare", "Breakdance" } : new[] { "Cymbals", "Disco", "Fanfare", "Breakdance" };
        static readonly Color Accent = new Color(1f, .55f, .15f);

        string[] Rows => Lang.French ? new[]
        {
            "Faire apparaître un appât devant moi",
            "Lancer l'appât le plus proche   <  " + ShowNames[show] + "  >",
            "Compter un monstre appâté tué (test)",
            "Éloigner le monstre le plus proche à 20 m",
            "État",
        } : new[]
        {
            "Spawn a bait in front of me",
            "Play the nearest bait now   <  " + ShowNames[show] + "  >",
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
                try { status = Run(index); }
                catch (System.Exception e) { status = "Failed, see the log."; Plugin.Log.LogError(e); }
            }
        }

        string Run(int i)
        {
            var me = PlayerAvatar.instance;
            if (!me) return Lang.T("No player.", "Pas de joueur.");
            var cam = Camera.main ? Camera.main.transform : me.transform;
            switch (i)
            {
                case 0:
                    if (BaitPrefab.Item == null) return Lang.T("The bait item isn't registered (see the log).", "L'objet appât n'est pas enregistré (voir le log).");
                    var at = cam.position + cam.forward * 1.2f;
                    var go = REPOLib.Modules.Items.SpawnItem(BaitPrefab.Item, at, Quaternion.Euler(0, cam.eulerAngles.y + 180f, 0));
                    return go ? Lang.T("Bait spawned. Grab it and press E to switch it on.", "Appât posé. Prends-le et appuie sur E pour l'allumer.") : Lang.T("Spawn failed, see the log.", "Échec, voir le log.");
                case 1:
                    var b = BaitItem.All.Where(x => x).OrderBy(x => Vector3.Distance(x.Position, me.transform.position)).FirstOrDefault();
                    if (!b) return Lang.T("No bait in this level.", "Aucun appât dans ce niveau.");
                    b.ForceShow((ShowKind)show);
                    return Lang.T(ShowNames[show] + " show started.", "Show " + ShowNames[show] + " lancé.");
                case 2:
                    Lure.DebugKill();
                    return Lang.T("Lured kills this level: ", "Monstres appâtés tués ce niveau : ") + Lure.Kills;
                case 3:
                    var e = EnemyDirector.instance ? EnemyDirector.instance.enemiesSpawned.Where(p => p && p.Spawned && p.Enemy)
                        .Select(p => p.Enemy).OrderBy(x => Vector3.Distance(x.transform.position, me.transform.position)).FirstOrDefault() : null;
                    if (!e) return Lang.T("No monster spawned.", "Aucun monstre présent.");
                    var points = SemiFunc.LevelPointsGetPlayerDistance(me.transform.position, 18f, 26f);
                    if (points == null || points.Count == 0) return Lang.T("No level point 18-26 m away.", "Aucun point du niveau à 18-26 m.");
                    e.EnemyTeleported(points[Random.Range(0, points.Count)].transform.position);
                    return Lang.T("Moved " + e.EnemyParent.enemyName + " away.", e.EnemyParent.enemyName + " éloigné.");
                case 4:
                    return Lang.T($"Baits {BaitItem.All.Count(x => x)}, playing {MonsterBaitApi.ActiveBaits()}, monsters lured {Lure.LuredNow}, lured kills {Lure.Kills}", $"Appâts {BaitItem.All.Count(x => x)}, en show {MonsterBaitApi.ActiveBaits()}, monstres attirés {Lure.LuredNow}, tués {Lure.Kills}");
            }
            return "";
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            var rows = Rows;
            float x = Screen.width - 404, h = 120 + rows.Length * 27;
            var c = GUI.color;
            GUI.color = new Color(.04f, .045f, .05f, .82f);
            GUI.DrawTexture(new Rect(x, 68, 385, h), Texture2D.whiteTexture);
            GUI.color = Accent;
            GUI.DrawTexture(new Rect(x, 68, 385, 2), Texture2D.whiteTexture);
            GUI.color = c;
            Label(x + 14, 76, 356, 26, Lang.T("MONSTER BAIT    /    HOST", "MONSTER BAIT    /    HÔTE"), 15, Accent);
            for (int i = 0; i < rows.Length; i++)
                Label(x + 14, 110 + i * 27, 356, 25, (i == index ? ">  " : "    ") + rows[i], 14, i == index ? Accent : Color.white);
            Label(x + 14, 68 + h - 58, 356, 24, Lang.T("Arrows to select, Enter to run", "Flèches pour choisir, Entrée pour lancer"), 13, Color.gray);
            Label(x + 14, 68 + h - 32, 356, 24, status, 13, Color.cyan);
        }

        static void Label(float x, float y, float w, float h, string text, int size, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, alignment = TextAnchor.MiddleLeft, richText = false, wordWrap = false,
                clipping = TextClipping.Clip, fontStyle = FontStyle.Bold
            };
            style.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, h), text, style);
        }
    }
}

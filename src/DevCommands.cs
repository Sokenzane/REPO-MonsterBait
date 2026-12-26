using System;
using System.Collections.Generic;
using static MonsterBait.DevCommand;

namespace MonsterBait
{
    // The same commands, for the Dev Menu's F9 window. The "Status" line is shown all the time there.
    internal sealed partial class DevMenu
    {
        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Blocked() => !GameManager.instance || !PlayerAvatar.instance ? Lang.T("Start a run first.", "Lance d'abord une partie.")
                : !SemiFunc.IsMasterClientOrSingleplayer() ? Lang.T("Host only.", "Hôte seulement.") : null;
            string Level() => Blocked() ?? (Lure.InLevel ? null : Lang.T("Only inside a level.", "Seulement dans un niveau."));
            Dictionary<string, object> Line(string id, string category, int row, Func<string> blocked, Func<string> value = null, Action<int> change = null) =>
                Make(id, category, () => Rows[row], () => status = Run(row), value, change, null, blocked);

            yield return Line("away", Monsters, 3, Level);
            yield return Line("spawn", Items, 0, Blocked);
            yield return Line("play", Actions, 1, Blocked, () => ShowNames[show], step => show = (show + step + 4) % 4);
            yield return Line("kill", Actions, 2, Blocked);
        }

        internal IEnumerable<string> Info()
        {
            if (PlayerAvatar.instance && Lure.InLevel) yield return Run(4);
        }
    }
}

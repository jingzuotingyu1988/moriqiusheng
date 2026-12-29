// ============================================================
// 【域】Core   【锁】新建区，未锁定（v1.2.7 I5 自动攻击）
// 职责：战斗操作开关——自动攻击是否开启，存在本机 PlayerPrefs。
// 规矩：纯开关，不碰任何玩法数值；PlayerMelee 读取，设置弹层写入。
// ============================================================
using UnityEngine;

namespace Game.Core.Settings
{
    public static class CombatSettingsKit
    {
        const string PrefAutoAttack = "dg.combat.auto";

        public static bool AutoAttack
        {
            get { return PlayerPrefs.GetInt(PrefAutoAttack, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(PrefAutoAttack, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
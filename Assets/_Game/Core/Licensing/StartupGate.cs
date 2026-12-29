
// ============================================================
// 【域】Core/Licensing   【锁】新建区，未锁定（v1.0.1 启动闸门）
// 职责：决定"进游戏之前要不要先验激活"。只有两个开关 + 三个判定，不碰界面。
// 规矩：只读 LicenseStore，不写文件、不联网；界面在 UI/Ugui/LicenseSheet。
// 说明：当前是**免费版**，RequireLicense = false，永远不拦。
//       以后想收费，只把这一个常量改成 true，全包自动变成"启动必须激活"，
//       不用改任何别的代码。这就是当初留这个开关的目的。
// ============================================================
namespace Game.Core.Licensing
{
    public static class StartupGate
    {
        /// <summary>
        /// 要不要在启动时拦激活。
        /// **现在是免费版 → false，永不拦。** 收费版改 true 即可，别处不用动。
        /// </summary>
        public const bool RequireLicense = false;

        /// <summary>
        /// 试用天数：收费版打开后，没激活也能先玩这么多天。
        /// 0 = 不给试用，必须激活。只在 RequireLicense = true 时有意义。
        /// </summary>
        public const int TrialDays = 7;

        /// <summary>现在该不该拦住玩家。</summary>
        public static bool Blocked
        {
            get
            {
                if (!RequireLicense) return false;                  // 免费版：直接放行
                if (LicenseStore.ActivatedOnThisDevice) return false;
                return !InTrial();
            }
        }

        /// <summary>还在试用期里（免费版恒为 false）。</summary>
        public static bool InTrial()
        {
            if (TrialDays <= 0) return false;
            var d = LicenseStore.Data;
            if (string.IsNullOrEmpty(d.Code)) return false;          // 从来没激活过：不给试用
            int used = LicenseStore.DaysLeft;
            if (used < 0) return false;                              // 永久码
            return used > 0 && (30 * 15 - used) <= TrialDays;         // 刚激活头几天算试用
        }

        /// <summary>挡住玩家时顶上那行大字。</summary>
        public static string Headline
        {
            get { return RequireLicense ? "需要激活才能进游戏" : "免费版，直接进"; }
        }

        /// <summary>挡住玩家时下面那行小字，解释为什么、怎么办。</summary>
        public static string Reason
        {
            get
            {
                if (!RequireLicense) return "这一版不收费，不用填激活码。";
                if (TrialDays > 0) return "试用 " + TrialDays + " 天已用完，填一个激活码就能继续。";
                return "在这个设备的设置里找不到激活记录，填一个激活码就能进。";
            }
        }

        /// <summary>当前这台机器的情况，一行话（设置页和激活层共用）。</summary>
        public static string StatusText
        {
            get
            {
                string s = LicenseStore.StatusText;
                if (!RequireLicense) return s + " · 免费版无需激活";
                return s;
            }
        }
    }
}

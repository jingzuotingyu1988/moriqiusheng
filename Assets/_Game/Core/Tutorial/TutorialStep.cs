// ============================================================
// 【域】Core/Tutorial   【锁】新建区，未锁定（v0.80）
// 职责：新手五步的名字和目标句子。纯文字，不碰界面。
// 规矩：句子要短——手机上横幅只有两行，写长了看不见。
// 说明：顺序就是玩家的自然顺序：走 → 捡 → 造 → 盖 → 睡。
// ============================================================
namespace Game.Core.Tutorial
{
    /// <summary>新手的五步。Done 是终点，不是一步。</summary>
    public enum TutorialStep
    {
        Walk = 0,
        Pickup = 1,
        Craft = 2,
        Build = 3,
        Sleep = 4,
        Done = 5
    }

    public static class TutorialText
    {
        public const int StepCount = 5;

        /// <summary>第几步（1 起，给玩家看的）。Done 时返回总步数。</summary>
        public static int Number(TutorialStep s)
        {
            int n = (int)s + 1;
            if (n < 1) n = 1;
            if (n > StepCount) n = StepCount;
            return n;
        }

        public static string Title(TutorialStep s)
        {
            switch (s)
            {
                case TutorialStep.Walk: return "先学会走";
                case TutorialStep.Pickup: return "弯下去捡";
                case TutorialStep.Craft: return "动手做一件";
                case TutorialStep.Build: return "给自己搭个窝";
                case TutorialStep.Sleep: return "熬过第一夜";
                default: return "新手引导完成";
            }
        }

        public static string Goal(TutorialStep s)
        {
            switch (s)
            {
                case TutorialStep.Walk: return "推左下摇杆，往外面走 20 米";
                case TutorialStep.Pickup: return "走到地上的东西旁边，按拾取";
                case TutorialStep.Craft: return "打开「合成」，造一样东西（木棍也行）";
                case TutorialStep.Build: return "在据点里盖一处（工作台最便宜）";
                case TutorialStep.Sleep: return "天黑后回据点，躺床上睡到天快亮";
                default: return "";
            }
        }
    }
}

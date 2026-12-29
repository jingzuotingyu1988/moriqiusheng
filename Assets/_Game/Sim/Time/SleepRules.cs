// ============================================================
// 【域】Sim/Time   【锁】新建区，未锁定（v0.76）
// 职责：睡觉到底能不能睡——三条硬条件，纯判断，不碰玩家和时钟。
// 规矩：条件不满足必须给出人话原因，别让按钮点了没反应。
// 说明：现实里回自己屋、有床、屋里没东西才敢睡；野外睡是拿命赌。
// ============================================================
namespace Game.Sim.Time
{
    public static class SleepRules
    {
        /// <summary>怪离得比这近就不让睡（米）。</summary>
        public const float EnemyRadius = 12f;

        /// <summary>能睡返回 null；不能睡返回原因。</summary>
        public static string Block(bool inBase, bool hasBed, bool enemyNear)
        {
            if (!inBase) return "得先回据点才能睡（野外睡是找死）";
            if (!hasBed) return "还没有床，先在建造页造一张";
            if (enemyNear) return "附近还有东西，清干净再睡";
            return null;
        }

        public static bool Can(bool inBase, bool hasBed, bool enemyNear)
        {
            return Block(inBase, hasBed, enemyNear) == null;
        }
    }
}

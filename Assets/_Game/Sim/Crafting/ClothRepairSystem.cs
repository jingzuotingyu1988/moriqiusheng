// ============================================================
// 【域】Sim/Crafting   【锁】新建区，未锁定（v1.2.1 缝补衣服倒计时）
// 职责：记录缝补衣服剩下的现实秒数；到点把玩家外观切到「完好干净」。
// 规矩：不引用 View/UI；只由 CraftingSystem 启动，Tick 由总装每心跳调。
// ============================================================
using Game.Core.Appearance;

namespace Game.Sim.Crafting
{
    public class ClothRepairSystem
    {
        /// <summary>合成台里「缝补衣服」配方的 id</summary>
        public const string RecipeId = "r_cloth_repair";

        /// <summary>默认现实 60 秒（游戏内约 48 分钟：一天 1800 秒 = 24 小时）</summary>
        public const float DefaultSeconds = 60f;

        readonly float _seconds;
        float _remaining;

        public ClothRepairSystem(float seconds = DefaultSeconds)
        {
            _seconds = seconds > 0f ? seconds : DefaultSeconds;
        }

        public float Seconds { get { return _seconds; } }
        public bool InProgress { get { return _remaining > 0f; } }
        public float Remaining { get { return _remaining > 0f ? _remaining : 0f; } }

        /// <summary>现在能不能开始缝补：没在缝，而且衣服还没到「完好干净」</summary>
        public bool CanStart(PlayerLookState state)
        {
            return _remaining <= 0f && state != PlayerLookState.Clean;
        }

        public void Begin()
        {
            _remaining = _seconds;
        }

        /// <summary>走现实时间；到点把外观切到「完好干净」，返回 true（只返回一次）</summary>
        public bool Tick(float dt)
        {
            if (_remaining <= 0f) return false;
            if (dt > 0f) _remaining -= dt;
            if (_remaining > 0f) return false;
            _remaining = 0f;
            PlayerLook.Set(PlayerLookState.Clean);
            return true;
        }

        public void Reset()
        {
            _remaining = 0f;
        }
    }
}
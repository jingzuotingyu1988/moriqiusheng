// ============================================================
// 【域】Core/Appearance   【锁】新建区，未锁定（v1.2.0 玩家三态立绘）
// 职责：玩家外观三态状态（脏破 → 洗净·仍破 → 完好干净）。
//       只存状态并广播变化；换图由 View 层 BillboardSprite 订阅。
// 规矩：不引用 View/UI；默认脏破（出生）；状态由 C 组（清洁与缝补）调用 Set 驱动。
// ============================================================
using System;

namespace Game.Core.Appearance
{
    /// <summary>玩家外观三态：脏破（出生）→ 洗净·仍破（水洗后）→ 完好干净（衣服修好）</summary>
    public enum PlayerLookState
    {
        Dirty = 0,
        Washed = 1,
        Clean = 2,
    }

    public static class PlayerLook
    {
        static PlayerLookState _state = PlayerLookState.Dirty;

        /// <summary>当前外观状态（默认脏破 = 出生）</summary>
        public static PlayerLookState State { get { return _state; } }

        /// <summary>状态变化时触发（参数为新状态）</summary>
        public static event Action<PlayerLookState> Changed;

        /// <summary>立绘资源路径（Resources 下，不带扩展名）</summary>
        public static string PathOf(PlayerLookState s)
        {
            switch (s)
            {
                case PlayerLookState.Washed: return "Art/Sprites/player_washed";
                case PlayerLookState.Clean: return "Art/Sprites/player_clean";
                default: return "Art/Sprites/player_dirty";
            }
        }

        /// <summary>当前状态对应的立绘资源路径</summary>
        public static string CurrentPath { get { return PathOf(_state); } }

        /// <summary>切状态；状态没变不重复广播</summary>
        public static void Set(PlayerLookState s)
        {
            if (_state == s) return;
            _state = s;
            var h = Changed;
            if (h != null) h(s);
        }

        /// <summary>开新档 / 重开时回到出生脏破</summary>
        public static void Reset() { Set(PlayerLookState.Dirty); }
    }
}

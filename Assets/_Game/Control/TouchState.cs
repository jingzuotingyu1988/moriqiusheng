// ============================================================
// 【域】Control   【锁】新建区，未锁定（v0.67 触摸输入）
// 职责：触摸/鼠标输入的共享状态。摇杆位置、按钮按下标记。
// 规矩：只放"状态"，判定逻辑在 TouchMath，采集在 TouchPadInput，绘制在 UI/TouchPadView。
// ============================================================
using UnityEngine;

namespace Game.Control
{
    public static class TouchState
    {
        /// <summary>摇杆输出，长度 0~1。键盘与它相加后才是最终移动。</summary>
        public static Vector2 Move;

        /// <summary>摇杆是否被按住。</summary>
        public static bool StickActive;

        /// <summary>摇杆圆心与当前触点（屏幕坐标，原点左下，与 Input.touch.position 一致）。</summary>
        public static Vector2 StickOrigin;
        public static Vector2 StickPos;

        /// <summary>摇杆半径（像素），每帧由 TouchPadInput 按屏高算。</summary>
        public static float StickRadius = 90f;

        /// <summary>
        /// 按钮按下的帧戳。v0.68：UGUI 的 onClick 可能发生在 Update 阶段任意时刻，
        /// 简单 bool 会被同一帧的清理逻辑吃掉，所以记住"第几帧按的"，读的时候容忍 1 帧。
        /// </summary>
        static readonly int[] _stamp = new int[8] { -9999, -9999, -9999, -9999, -9999, -9999, -9999, -9999 };
        public static int Frame;

        /// <summary>每帧开头调一次（TouchPadInput 负责）。</summary>
        public static void Tick() { Frame++; }

        /// <summary>屏幕按钮定义（由 UI 层每帧填，Control 层判命中）。</summary>
        public struct TouchButton
        {
            public string Id;
            public Vector2 Center;
            public float Radius;
        }

        public static TouchButton[] Buttons = new TouchButton[0];
        public static int ButtonCount;

        public static void SetButton(int i, string id, Vector2 center, float radius)
        {
            if (Buttons == null || Buttons.Length < 8) Buttons = new TouchButton[8];
            var b = new TouchButton();
            b.Id = id; b.Center = center; b.Radius = radius;
            Buttons[i] = b;
            if (i + 1 > ButtonCount) ButtonCount = i + 1;
        }

        /// <summary>命中屏幕按钮则按下并返回 true（只给 TouchPadInput 用）。</summary>
        public static bool TryPressButton(Vector2 pos)
        {
            for (int i = 0; i < ButtonCount; i++)
            {
                var b = Buttons[i];
                if (TouchMath.HitCircle(pos, b.Center, b.Radius)) { Press(b.Id); return true; }
            }
            return false;
        }

        /// <summary>是否显示触摸操作层。移动平台或编辑器里打开。</summary>
        public static bool Show = Application.isMobilePlatform;

        static int Idx(string what)
        {
            switch (what)
            {
                case "interact": return 0;
                case "attack": return 1;
                case "bag": return 2;
                case "cancel": return 3;
                case "car": return 4;
                case "flash": return 5;
                default: return -1;
            }
        }

        public static void Press(string what)
        {
            int i = Idx(what);
            if (i >= 0) _stamp[i] = Frame + 1;   // 记成"下一帧"，让所有 Update 都有机会看到，且只看到一次
        }

        /// <summary>是不是这一帧按下的（按下后恰好一帧为真，读完自然过期）。</summary>
        public static bool Down(string what)
        {
            int i = Idx(what);
            if (i < 0) return false;
            return Frame == _stamp[i];
        }

        public static bool InteractDown { get { return Down("interact"); } }
        public static bool AttackDown { get { return Down("attack"); } }
        public static bool ShootDown { get { return Down("shoot"); } }   // v1.0.2 开枪
        public static bool BagDown { get { return Down("bag"); } }
        public static bool CancelDown { get { return Down("cancel"); } }
        public static bool CarDown { get { return Down("car"); } }
        public static bool FlashDown { get { return Down("flash"); } }

        /// <summary>清掉所有按钮帧戳。</summary>
        public static void ClearButtons()
        {
            for (int i = 0; i < _stamp.Length; i++) _stamp[i] = -9999;
        }

        public static void ResetStick()
        {
            Move = Vector2.zero;
            StickActive = false;
            StickOrigin = Vector2.zero;
            StickPos = Vector2.zero;
        }
    }
}

// ============================================================
// 【域】Control   【锁】L1 未锁定
// 职责：输入抽象层。所有按键只从这里取。
// 规矩：以后接手柄 / 改键 / 换输入系统，只改这个文件，别处不许出现 Input。
// 注意：命名空间不能叫 Game.Input，会跟 UnityEngine.Input 撞名。
// ============================================================
using UnityEngine;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Game.Control
{
    public static class InputReader
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER

        static Keyboard Kb { get { return Keyboard.current; } }

        static Vector2 KeyMove
        {
            get
            {
                var kb = Kb;
                if (kb == null) return Vector2.zero;
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                return new Vector2(x, y);
            }
        }

        static bool KeySprint { get { var kb = Kb; return kb != null && kb.leftShiftKey.isPressed; } }
        static bool KeyInteract { get { var kb = Kb; return kb != null && kb.eKey.wasPressedThisFrame; } }
        static bool KeyBag { get { var kb = Kb; return kb != null && kb.tabKey.wasPressedThisFrame; } }
        static bool KeyCancel { get { var kb = Kb; return kb != null && kb.escapeKey.wasPressedThisFrame; } }
        static bool KeyFlash { get { var kb = Kb; return kb != null && kb.tKey.wasPressedThisFrame; } }
        static bool KeyBattery { get { var kb = Kb; return kb != null && kb.rKey.wasPressedThisFrame; } }
        static bool KeyHelp { get { var kb = Kb; return kb != null && kb.f1Key.wasPressedThisFrame; } }
        static bool KeyCar { get { var kb = Kb; return kb != null && kb.vKey.wasPressedThisFrame; } }
        static bool KeyShoot { get { var kb = Kb; return kb != null && kb.qKey.wasPressedThisFrame; } }   // v1.0.2 开枪
        static bool KeyAttack
        {
            get
            {
                var kb = Kb;
                var mouse = Mouse.current;
                bool key = kb != null && kb.fKey.wasPressedThisFrame;
                bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
                return key || click;
            }
        }

#else

        static Vector2 KeyMove
        {
            get { return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); }
        }

        static bool KeySprint { get { return Input.GetKey(KeyCode.LeftShift); } }
        static bool KeyInteract { get { return Input.GetKeyDown(KeyCode.E); } }
        static bool KeyBag { get { return Input.GetKeyDown(KeyCode.Tab); } }
        static bool KeyCancel { get { return Input.GetKeyDown(KeyCode.Escape); } }
        static bool KeyFlash { get { return Input.GetKeyDown(KeyCode.T); } }
        static bool KeyBattery { get { return Input.GetKeyDown(KeyCode.R); } }
        static bool KeyHelp { get { return Input.GetKeyDown(KeyCode.F1); } }
        static bool KeyCar { get { return Input.GetKeyDown(KeyCode.V); } }
        static bool KeyShoot { get { return Input.GetKeyDown(KeyCode.Q); } }   // v1.0.2 开枪
        static bool KeyAttack { get { return Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0); } }

#endif

        // ---- v0.67 触摸层合并：键盘 + 摇杆相加，按钮任一来源按下即为真 ----

        public static Vector2 Move
        {
            get
            {
                Vector2 v = KeyMove + TouchState.Move;
                if (v.sqrMagnitude > 1f) v = v.normalized;
                return v;
            }
        }

        public static bool Sprint { get { return KeySprint || TouchMath.IsSprint(TouchState.Move); } }
        public static bool InteractDown { get { return KeyInteract || TouchState.InteractDown; } }
        public static bool BagDown { get { return KeyBag || TouchState.BagDown; } }
        public static bool CancelDown { get { return KeyCancel || TouchState.CancelDown; } }
        public static bool FlashlightDown { get { return KeyFlash || TouchState.FlashDown; } }
        public static bool BatteryDown { get { return KeyBattery; } }
        public static bool HelpDown { get { return KeyHelp; } }
        public static bool CarDown { get { return KeyCar || TouchState.CarDown; } }
        public static bool AttackDown { get { return KeyAttack || TouchState.AttackDown; } }
        public static bool ShootDown { get { return KeyShoot || TouchState.ShootDown; } }
    }
}

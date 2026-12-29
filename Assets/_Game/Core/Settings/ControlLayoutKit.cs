// ============================================================
// 【域】Core   【锁】新建区，未锁定（v1.2.7 I3 自定义按键）
// 职责：手机操作键的 3 套自定义方案——位置（屏幕比例）、大小倍率、不透明度。
// 规矩：纯数据 + PlayerPrefs 落盘，不碰存档；只给 MobileShell / ControlLayoutSheet 读写。
// 说明：摇杆不在自定义范围（摇杆大小继续走设置里的「摇杆大小」）。
// ============================================================
using UnityEngine;

namespace Game.Core.Settings
{
    public static class ControlLayoutKit
    {
        public const int SlotCount = 3;
        public const int KeyCount = 7;

        // v1.2.7 I4：传统 / 精简两档操作模式
        public const int ModeTraditional = 0;
        public const int ModeCompact = 1;
        public const int ModeCount = 2;

        public const float MinScale = 0.8f;
        public const float MaxScale = 1.5f;
        public const float ScaleStep = 0.1f;
        public const float MinAlpha = 0.3f;
        public const float MaxAlpha = 1.0f;
        public const float AlphaStep = 0.1f;

        /// <summary>按钮 id 顺序与 MobileShell / 方案一致：打 / 枪 / 拿 / 退 / 背包 / 车 / 手电。</summary>
        public static readonly string[] Ids = { "attack", "shoot", "interact", "cancel", "bag", "car", "flash" };
        public static readonly string[] Names = { "攻击", "枪", "拿", "退", "背包", "车", "手电" };

        // v1.2.7 I2 定下的默认键位（屏幕比例，左下为原点）
        static readonly float[] DefaultX = { 0.885f, 0.765f, 0.775f, 0.840f, 0.950f, 0.950f, 0.950f };
        static readonly float[] DefaultY = { 0.215f, 0.295f, 0.130f, 0.410f, 0.761f, 0.626f, 0.490f };

        // 默认直径 = 基准触摸尺寸的倍数（v1.2.7 I2）
        static readonly float[] BaseDiam = { 1.55f, 1.10f, 1.10f, 0.95f, 1.10f, 0.92f, 0.92f };

        // 精简模式隐藏的低频键：退 / 车 / 手电（包是开面板的必需入口，保留）
        static readonly bool[] CompactHidden = { false, false, false, true, false, true, true };

        public struct KeyLayout
        {
            public float X;      // 0~1，屏幕宽比例，左下原点
            public float Y;      // 0~1，屏幕高比例，左下原点
            public float Scale;  // 0.8~1.5，相对默认直径的倍率
            public float Alpha;  // 0.3~1.0，不透明度倍率
        }

        static KeyLayout[][] _slots;
        static int _activeSlot;
        static int _mode;

        const string PrefActive = "dg.ctl.active";
        const string PrefMode = "dg.ctl.mode";
        const string PrefPrefix = "dg.ctl.";

        public static int IndexOf(string id)
        {
            for (int i = 0; i < Ids.Length; i++)
                if (Ids[i] == id) return i;
            return -1;
        }

        public static string IdOf(int index) { return Ids[ClampIndex(index)]; }
        public static string NameOf(int index) { return Names[ClampIndex(index)]; }
        public static float BaseDiameter(int index) { return BaseDiam[ClampIndex(index)]; }

        public static KeyLayout DefaultOf(int index)
        {
            int i = ClampIndex(index);
            return new KeyLayout { X = DefaultX[i], Y = DefaultY[i], Scale = 1f, Alpha = 1f };
        }

        public static float ClampScale(float v) { return Mathf.Clamp(v, MinScale, MaxScale); }
        public static float ClampAlpha(float v) { return Mathf.Clamp(v, MinAlpha, MaxAlpha); }

        public static int ActiveSlot
        {
            get { EnsureLoaded(); return _activeSlot; }
        }

        public static int Mode
        {
            get { EnsureLoaded(); return _mode; }
        }

        public static int ClampMode(int mode)
        {
            return mode <= ModeTraditional ? ModeTraditional : ModeCompact;
        }

        public static string ModeName(int mode)
        {
            return ClampMode(mode) == ModeCompact ? "精简" : "传统";
        }

        public static void SetMode(int mode)
        {
            EnsureLoaded();
            _mode = ClampMode(mode);
            PlayerPrefs.SetInt(PrefMode, _mode);
            PlayerPrefs.Save();
        }

        /// <summary>这个键在精简模式下是否隐藏（退 / 车 / 手电）。</summary>
        public static bool IsHiddenInCompact(int index)
        {
            return CompactHidden[ClampIndex(index)];
        }

        /// <summary>当前操作模式下这个键是否显示。</summary>
        public static bool Visible(int index)
        {
            EnsureLoaded();
            return _mode == ModeTraditional || !CompactHidden[ClampIndex(index)];
        }

        public static void SetActiveSlot(int slot)
        {
            EnsureLoaded();
            _activeSlot = ClampSlot(slot);
            PlayerPrefs.SetInt(PrefActive, _activeSlot);
            PlayerPrefs.Save();
        }

        public static KeyLayout Get(int slot, int index)
        {
            EnsureLoaded();
            return _slots[ClampSlot(slot)][ClampIndex(index)];
        }

        public static KeyLayout GetActive(int index)
        {
            EnsureLoaded();
            return _slots[_activeSlot][ClampIndex(index)];
        }

        /// <summary>写入一套方案里的一个键；位置按按钮大小夹在屏幕内，立即记到 PlayerPrefs（不立刻落盘，调 Save）。</summary>
        public static void Set(int slot, int index, KeyLayout v)
        {
            EnsureLoaded();
            int s = ClampSlot(slot);
            int i = ClampIndex(index);
            v.Scale = ClampScale(v.Scale);
            v.Alpha = ClampAlpha(v.Alpha);
            ClampPosition(i, ref v);
            _slots[s][i] = v;
            WritePrefs(s, i, v);
        }

        public static void SetPosition(int slot, int index, float x, float y)
        {
            KeyLayout v = Get(slot, index);
            v.X = x;
            v.Y = y;
            Set(slot, index, v);
        }

        public static void AdjustScale(int slot, int index, float delta)
        {
            KeyLayout v = Get(slot, index);
            v.Scale = ClampScale(v.Scale + delta);
            Set(slot, index, v);
        }

        public static void AdjustAlpha(int slot, int index, float delta)
        {
            KeyLayout v = Get(slot, index);
            v.Alpha = ClampAlpha(v.Alpha + delta);
            Set(slot, index, v);
        }

        public static void ResetSlot(int slot)
        {
            EnsureLoaded();
            int s = ClampSlot(slot);
            for (int i = 0; i < KeyCount; i++)
            {
                KeyLayout v = DefaultOf(i);
                _slots[s][i] = v;
                WritePrefs(s, i, v);
            }
            PlayerPrefs.Save();
        }

        public static void Save() { PlayerPrefs.Save(); }

        /// <summary>测试/重新读盘用：丢掉内存缓存，下次读取重新从 PlayerPrefs 加载。</summary>
        public static void Reload()
        {
            _slots = null;
            EnsureLoaded();
        }

        static void EnsureLoaded()
        {
            if (_slots != null) return;
            _activeSlot = ClampSlot(PlayerPrefs.GetInt(PrefActive, 0));
            _mode = ClampMode(PlayerPrefs.GetInt(PrefMode, ModeTraditional));
            _slots = new KeyLayout[SlotCount][];
            for (int s = 0; s < SlotCount; s++)
            {
                _slots[s] = new KeyLayout[KeyCount];
                for (int i = 0; i < KeyCount; i++)
                {
                    KeyLayout d = DefaultOf(i);
                    string p = PrefPrefix + s + "." + Ids[i] + ".";
                    d.X = PlayerPrefs.GetFloat(p + "x", d.X);
                    d.Y = PlayerPrefs.GetFloat(p + "y", d.Y);
                    d.Scale = ClampScale(PlayerPrefs.GetFloat(p + "s", d.Scale));
                    d.Alpha = ClampAlpha(PlayerPrefs.GetFloat(p + "a", d.Alpha));
                    ClampPosition(i, ref d);
                    _slots[s][i] = d;
                }
            }
        }

        static void WritePrefs(int slot, int index, KeyLayout v)
        {
            string p = PrefPrefix + slot + "." + Ids[ClampIndex(index)] + ".";
            PlayerPrefs.SetFloat(p + "x", v.X);
            PlayerPrefs.SetFloat(p + "y", v.Y);
            PlayerPrefs.SetFloat(p + "s", v.Scale);
            PlayerPrefs.SetFloat(p + "a", v.Alpha);
        }

        static void ClampPosition(int index, ref KeyLayout v)
        {
            int i = ClampIndex(index);
            // 按 16:9 基准（1920×1080，触摸基准 144）估算半个按键占屏幕的比例，保证整个键留在屏内
            float halfW = BaseDiam[i] * v.Scale * (144f / 1920f) * 0.5f;
            float halfH = BaseDiam[i] * v.Scale * (144f / 1080f) * 0.5f;
            float minX = Mathf.Min(halfW, 0.5f), maxX = 1f - minX;
            float minY = Mathf.Min(halfH, 0.5f), maxY = 1f - minY;
            v.X = Mathf.Clamp(v.X, minX, maxX);
            v.Y = Mathf.Clamp(v.Y, minY, maxY);
        }

        static int ClampSlot(int slot) { return slot < 0 ? 0 : (slot >= SlotCount ? SlotCount - 1 : slot); }
        static int ClampIndex(int index) { return index < 0 ? 0 : (index >= KeyCount ? KeyCount - 1 : index); }
    }
}
// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：统一视觉参数 + 绘制小工具（色块、边框、进度条、文字）。
// 规矩：所有颜色/字号只在这里定义，别的界面文件不许自己写 new Color。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    public static class UiTheme
    {
        // ---- 颜色（v1.1.5：全部接 Palette，界面和场景同一套色） ----
        public static readonly Color DimBg = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color Panel = Game.View.Art.Palette.UiPanel;
        public static readonly Color Slot = Game.View.Art.Palette.UiSlot;
        public static readonly Color Line = Game.View.Art.Palette.UiLine;
        public static readonly Color Text = Game.View.Art.Palette.UiText;
        public static readonly Color Dim = Game.View.Art.Palette.UiDim;
        public static readonly Color Good = Game.View.Art.Palette.UiGood;
        public static readonly Color Bad = Game.View.Art.Palette.UiBad;
        public static readonly Color Accent = Game.View.Art.Palette.UiAccent;

        // 生存条配色
        public static readonly Color BarHealth = new Color(0.86f, 0.32f, 0.36f, 1f);
        public static readonly Color BarHunger = new Color(0.88f, 0.62f, 0.26f, 1f);
        public static readonly Color BarThirst = new Color(0.35f, 0.62f, 0.88f, 1f);
        public static readonly Color BarWarmth = new Color(0.85f, 0.42f, 0.35f, 1f);
        public static readonly Color BarStamina = new Color(0.45f, 0.80f, 0.55f, 1f);

        static Texture2D _solid;
        static readonly Dictionary<int, GUIStyle> _styles = new Dictionary<int, GUIStyle>();

        /// 全透明的按钮样式：只用来接收点击，不画任何东西
        public static readonly GUIStyle Blank = new GUIStyle();

        static Texture2D Solid
        {
            get
            {
                if (_solid == null)
                {
                    _solid = new Texture2D(1, 1);
                    _solid.SetPixel(0, 0, Color.white);
                    _solid.Apply();
                }
                return _solid;
            }
        }

        public static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Solid);
            GUI.color = old;
        }

        public static void Frame(Rect r, Color c, float thickness = 1f)
        {
            Fill(new Rect(r.x, r.y, r.width, thickness), c);
            Fill(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
            Fill(new Rect(r.x, r.y, thickness, r.height), c);
            Fill(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
        }

        static GUIStyle _input;
        static GUIStyle _area;
        static Texture2D _boxTex;

        /// 输入框底：不是纯白（纯白底配浅字会看不见），是一块深灰
        static Texture2D BoxTex
        {
            get
            {
                if (_boxTex == null)
                {
                    _boxTex = new Texture2D(1, 1);
                    _boxTex.SetPixel(0, 0, new Color(0.14f, 0.15f, 0.18f, 1f));
                    _boxTex.Apply();
                }
                return _boxTex;
            }
        }

        /// 输入框样式（深底浅字，跟面板一致）
        public static GUIStyle InputStyle
        {
            get
            {
                if (_input == null)
                {
                    _input = new GUIStyle(GUI.skin.textField);
                    _input.normal.background = BoxTex;
                    _input.normal.textColor = Text;
                    _input.focused.background = BoxTex;
                    _input.focused.textColor = Text;
                    _input.hover.background = BoxTex;
                    _input.hover.textColor = Text;
                    _input.fontSize = 13;
                    _input.padding = new RectOffset(8, 8, 6, 6);
                }
                return _input;
            }
        }

        public static GUIStyle AreaStyle
        {
            get
            {
                if (_area == null)
                {
                    _area = new GUIStyle(GUI.skin.textArea);
                    _area.normal.background = BoxTex;
                    _area.normal.textColor = Text;
                    _area.focused.background = BoxTex;
                    _area.focused.textColor = Text;
                    _area.hover.background = BoxTex;
                    _area.hover.textColor = Text;
                    _area.fontSize = 13;
                    _area.wordWrap = true;
                    _area.padding = new RectOffset(8, 8, 6, 6);
                }
                return _area;
            }
        }

        public static string InputBox(Rect r, string text)
        {
            Fill(r, Slot);
            Frame(r, Line);
            return GUI.TextField(r, text ?? "", InputStyle);
        }

        public static string InputArea(Rect r, string text)
        {
            Fill(r, Slot);
            Frame(r, Line);
            return GUI.TextArea(r, text ?? "", AreaStyle);
        }

        public static GUIStyle Style(int size, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            int key = size * 10 + (int)anchor;
            if (_styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle(GUI.skin.label);
            s.fontSize = size;
            s.alignment = anchor;
            s.wordWrap = false;
            s.richText = false;
            s.clipping = TextClipping.Clip;
            _styles[key] = s;
            return s;
        }

        public static void Label(Rect r, string text, int size = 14, Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GUIStyle s = Style(size, anchor);
            s.normal.textColor = color ?? Text;
            GUI.Label(r, text, s);
        }

        public static bool Button(Rect r, string text, Color tint, int size = 14)
        {
            Fill(r, tint);
            Frame(r, Line);
            GUIStyle s = Style(size, TextAnchor.MiddleCenter);
            s.normal.textColor = Text;
            return GUI.Button(r, text, s);
        }

        public static void Bar(Rect r, float value01, Color fill)
        {
            Fill(r, new Color(0.08f, 0.09f, 0.10f, 1f));
            float v = value01 < 0f ? 0f : (value01 > 1f ? 1f : value01);
            if (v > 0.001f) Fill(new Rect(r.x, r.y, r.width * v, r.height), fill);
            Frame(r, Line);
        }

        /// 按物品类别给色块配色，图标就是这么"画"出来的
        public static Color CategoryColor(string category)
        {
            switch (category)
            {
                case "material": return new Color(0.62f, 0.50f, 0.34f, 1f);
                case "part": return new Color(0.30f, 0.56f, 0.58f, 1f);
                case "seed": return new Color(0.50f, 0.56f, 0.28f, 1f);
                case "consume": return new Color(0.36f, 0.62f, 0.40f, 1f);
                case "tool": return new Color(0.38f, 0.48f, 0.60f, 1f);
                case "book": return new Color(0.55f, 0.42f, 0.68f, 1f);
                default: return new Color(0.35f, 0.36f, 0.38f, 1f);
            }
        }
    }
}

// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.68 手机外壳）
// 职责：UGUI 控件工厂。建 Canvas / EventSystem，做面板、文字、按钮、滚动区。
// 规矩：所有尺寸从 UiLayout 来，不许在这里写魔法数；按钮的可点区域不小于 TouchSize。
// ============================================================
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

namespace Game.UI.Ugui
{
    public static class UiKit
    {
        public static Canvas Canvas;
        public static RectTransform Root;

        // ---- v1.1.5：界面配色统一走 Palette（改色只改 View/Art/Palette.cs） ----
        public static readonly Color ColPanel = Game.View.Art.Palette.UiPanel;
        public static readonly Color ColSlot = Game.View.Art.Palette.UiSlot;
        public static readonly Color ColLine = Game.View.Art.Palette.UiLine;
        public static readonly Color ColText = Game.View.Art.Palette.UiText;
        public static readonly Color ColDim = Game.View.Art.Palette.UiDim;
        public static readonly Color ColAccent = Game.View.Art.Palette.UiAccent;
        public static readonly Color ColGood = Game.View.Art.Palette.UiGood;
        public static readonly Color ColBad = Game.View.Art.Palette.UiBad;
        public static readonly Color ColTabIdle = Game.View.Art.Palette.UiTabIdle;
        public static readonly Color ColTabActive = Game.View.Art.Palette.UiTabActive;
        public static readonly Color ColBarBack = Game.View.Art.Palette.UiBarBack;

        // 按钮三态（v1.1.5）：普通 = 白（原色），按下压暗，禁用更灰且半透
        public static readonly Color BtnPressed = new Color(0.72f, 0.72f, 0.72f, 1f);
        public static readonly Color BtnHighlight = new Color(1.12f, 1.12f, 1.12f, 1f);
        public static readonly Color BtnDisabled = new Color(0.55f, 0.55f, 0.55f, 0.70f);

        // 数值条外描边粗细、页签图标尺寸（v1.1.5）
        public const float BarBorder = 2f;
        public const float TabIconSize = 22f;
        public const float TabIconTop = 10f;

        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _font;
            }
        }

        /// <summary>建（或取）唯一的 Canvas + EventSystem。重复调用安全。</summary>
        public static void Ensure()
        {
            if (Canvas != null) return;

            var go = new GameObject("MobileCanvas");
            Object.DontDestroyOnLoad(go);
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UiLayout.BaseW, UiLayout.BaseH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            Root = go.GetComponent<RectTransform>();
            Stretch(Root);

            EnsureEventSystem();
        }

        public static void EnsureEventSystem()
        {
            var es = Object.FindObjectOfType<EventSystem>();
            if (es != null) return;
            var go = new GameObject("MobileEventSystem");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        // ---------------- 基础搭建 ----------------

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            if (parent != null) rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>铺一块纯色（可当底板/按钮底）。</summary>
        public static Image Box(Transform parent, string name, Color color)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Canvas 的像素缩放（真实屏幕像素 → canvas 单位）。CanvasScaler 算好的，别自己推。</summary>
        public static float Sf()
        {
            float s = Canvas != null ? Canvas.scaleFactor : 1f;
            return s > 0.0001f ? s : 1f;
        }

        /// <summary>用屏幕像素矩形摆放（左上原点，和 IMGUI 一致）。</summary>
        public static void Place(RectTransform rt, Rect pxRect, int screenW, int screenH)
        {
            if (rt == null) return;
            float s = Sf();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(pxRect.width / s, pxRect.height / s);
            rt.anchoredPosition = new Vector2(pxRect.x / s, -pxRect.y / s);
        }

        /// <summary>按父子锚点铺一块区域：四边偏移都是 canvas 单位（正值 = 往里缩）。</summary>
        /// <summary>按父容器左上角绝对定位（canvas 单位，纯设计坐标）。</summary>
        public static RectTransform At(RectTransform rt, float x, float y, float w, float h)
        {
            if (rt == null) return null;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        public static RectTransform Region(Transform parent, string name,
            float ax0, float ay0, float ax1, float ay1,
            float left, float bottom, float right, float top)
        {
            var rt = Node(name, parent);
            rt.anchorMin = new Vector2(ax0, ay0);
            rt.anchorMax = new Vector2(ax1, ay1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>竖向进度条：底色 + 描边 + 内条（v1.1.5 加底色描边；无 Sprite 用"内条铺宽"实现）。</summary>
        public static RectTransform Bar(Transform parent, string name, Color back, Color fill)
        {
            var bg = Box(parent, name, back);
            bg.raycastTarget = false;
            Border(bg.rectTransform, ColLine, BarBorder);   // v1.1.5：外描边

            var fg = Box(bg.rectTransform, "Fill", fill);
            fg.raycastTarget = false;
            var rt = fg.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(BarBorder, BarBorder);
            rt.offsetMax = new Vector2(-BarBorder, -BarBorder);
            return rt;
        }

        /// <summary>把进度条内条设成 ratio（0~1）。</summary>
        public static void SetBar(RectTransform fillRt, float ratio)
        {
            if (fillRt == null) return;
            float v = ratio < 0f ? 0f : (ratio > 1f ? 1f : ratio);
            fillRt.anchorMax = new Vector2(v, 1f);
            fillRt.offsetMax = new Vector2(-BarBorder, -BarBorder);
            fillRt.offsetMin = new Vector2(BarBorder, BarBorder);
        }

        /// <summary>给一块矩形四边各加一条细线（v1.1.5 描边用，纯代码画，不靠 Sprite）。</summary>
        public static void Border(RectTransform rt, Color color, float px)
        {
            if (rt == null) return;
            Edge(rt, "BorderT", color, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, px), true);
            Edge(rt, "BorderB", color, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, px), true);
            Edge(rt, "BorderL", color, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(px, 0f), false);
            Edge(rt, "BorderR", color, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(px, 0f), false);
        }

        static void Edge(RectTransform parent, string name, Color color, Vector2 aMin, Vector2 aMax, Vector2 size, bool horizontal)
        {
            var img = Box(parent, name, color);
            var rt = img.rectTransform;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = new Vector2(horizontal ? 0.5f : (aMin.x == 0f ? 0f : 1f),
                                   horizontal ? (aMin.y == 0f ? 0f : 1f) : 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>页签图标（v1.1.5）：一块 22×22 的色块，按页签序号取色；以后有真图标只换这里。</summary>
        public static Image TabIcon(Transform parent, int tab)
        {
            var img = Box(parent, "Icon", Game.View.Art.Palette.UiTab(tab));
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(TabIconSize, TabIconSize);
            rt.anchoredPosition = new Vector2(0f, -TabIconTop);
            return img;
        }

        /// <summary>按钮三态配色（v1.1.5）：普通白、高亮微亮、按下压暗、禁用灰透。</summary>
        public static ColorBlock BtnStates()
        {
            var cb = new ColorBlock();
            cb.normalColor = Color.white;
            cb.highlightedColor = BtnHighlight;
            cb.pressedColor = BtnPressed;
            cb.selectedColor = Color.white;
            cb.disabledColor = BtnDisabled;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.06f;
            return cb;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text ?? "";
            t.font = Font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            return t;
        }

        /// <summary>文字按钮：底色 + 文字 + 点击。可点区域由调用者保证 ≥ TouchSize。</summary>
        public static Button Btn(Transform parent, string name, string caption, Color bg, Color fg, int fontSize, UnityAction onClick)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = BtnStates();   // v1.1.5：三态配色统一走 BtnStates()
            // v0.79：所有按钮统一响一下（音量压低，别吵）
            if (onClick != null)
            {
                UnityEngine.Events.UnityAction wrapped = delegate
                {
                    Game.Core.Events.EventBus.Publish(
                        new Game.Core.Events.SfxCueEvent(Game.Core.Audio.SfxId.Button, 0.5f));
                    onClick();
                };
                btn.onClick.AddListener(wrapped);
            }

            var label = Label(rt, "Text", caption, fontSize, fg, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            return btn;
        }

        /// <summary>
        /// 输入框（v0.81）。multiline=true 时是能换行的多行框。
        /// 规矩：文字颜色/字号只走参数，别在外面改 Text。
        /// </summary>
        public static InputField Input(Transform parent, string name, string placeholder, string value,
                                       bool multiline, int fontSize)
        {
            var rt = Node(name, parent);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = ColSlot;   // v1.1.5：输入框底色走 Palette
            bg.raycastTarget = true;

            var field = rt.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;

            var txt = Label(rt, "Text", value ?? "", fontSize, UiTheme.Text,
                            multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            var tr = txt.rectTransform;
            Stretch(tr);
            tr.offsetMin = new Vector2(12f, 6f);
            tr.offsetMax = new Vector2(-12f, -6f);
            txt.supportRichText = false;
            txt.raycastTarget = false;
            txt.horizontalOverflow = multiline ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            txt.verticalOverflow = multiline ? VerticalWrapMode.Truncate : VerticalWrapMode.Truncate;

            var ph = Label(rt, "Placeholder", placeholder ?? "", fontSize,
                           new Color(ColDim.r, ColDim.g, ColDim.b, 0.75f),
                           multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            var pr = ph.rectTransform;
            Stretch(pr);
            pr.offsetMin = new Vector2(12f, 6f);
            pr.offsetMax = new Vector2(-12f, -6f);
            ph.raycastTarget = false;

            field.textComponent = txt;
            field.placeholder = ph;
            field.text = value ?? "";
            field.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            field.targetGraphic = bg;
            return field;
        }

        /// <summary>竖向滚动区：返回 content（往里塞子节点）。</summary>
        public static RectTransform ScrollList(Transform parent, string name, out ScrollRect scroll, bool autoVertical = true)
        {
            var viewport = Node(name, parent);
            var mask = viewport.gameObject.AddComponent<RectMask2D>();
            var sr = viewport.gameObject.AddComponent<ScrollRect>();
            var content = Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            if (autoVertical)
            {
                var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 8f;
                layout.childForceExpandHeight = false;
                layout.childForceExpandWidth = true;
                layout.childControlHeight = true;
                layout.childControlWidth = true;

                var fit = content.gameObject.AddComponent<ContentSizeFitter>();
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.inertia = true;
            sr.decelerationRate = 0.135f;
            sr.scrollSensitivity = 30f;

            scroll = sr;
            return content;
        }
    }
}

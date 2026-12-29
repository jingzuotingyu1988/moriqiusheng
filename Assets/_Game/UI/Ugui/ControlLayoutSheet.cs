// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.2.7 I3 自定义按键）
// 职责：设置里打开的自定义按键弹层——3 套方案切换、拖动摆位、调大小、调不透明度、重置本方案。
// 规矩：读写的键位数据全部走 Core/Settings/ControlLayoutKit；这里只画界面和收拖拽。
// 说明：层级 160，盖在设置弹层（150）上面；打开时设置层仍开着，关掉本层回到设置。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Settings;
using Game.UI.Ugui;

namespace Game.UI
{
    public class ControlLayoutSheet : MonoBehaviour
    {
        public static ControlLayoutSheet I;
        public static bool Open;

        const float StageX = 36f;
        const float StageY = 205f;
        const float StageW = 880f;
        const float StageH = 495f;

        static readonly Color SlotOn = new Color(0.24f, 0.36f, 0.30f, 1f);
        static readonly Color SlotOff = new Color(0.17f, 0.18f, 0.21f, 1f);
        static readonly Color PickOn = new Color(0.26f, 0.42f, 0.34f, 1f);
        static readonly Color PickOff = new Color(0.17f, 0.18f, 0.21f, 1f);

        static readonly Color[] KeyCols =
        {
            new Color(0.74f, 0.22f, 0.18f, 0.80f),   // attack
            new Color(0.62f, 0.42f, 0.18f, 0.80f),   // shoot
            new Color(0.26f, 0.52f, 0.32f, 0.80f),   // interact
            new Color(0.34f, 0.34f, 0.38f, 0.75f),   // cancel
            new Color(0.22f, 0.32f, 0.52f, 0.78f),   // bag
            new Color(0.44f, 0.38f, 0.22f, 0.75f),   // car
            new Color(0.58f, 0.52f, 0.22f, 0.70f),   // flash
        };

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;
        RectTransform _stage;

        readonly Button[] _slotBtns = new Button[ControlLayoutKit.SlotCount];
        readonly Button[] _pickBtns = new Button[ControlLayoutKit.KeyCount];
        readonly Button[] _keyBtns = new Button[ControlLayoutKit.KeyCount];

        Text _selText;
        Text _sizeText;
        Text _alphaText;
        Text _footerText;

        int _slot;
        int _selected;
        int _dragIndex = -1;
        int _dragFinger = -1;
        float _grabDX;
        float _grabDY;

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            Open = false;
            if (I == this) I = null;
        }

        public static void Toggle()
        {
            if (Open) { Hide(); return; }
            if (I == null)
            {
                var root = GameBootstrap.I;
                if (root == null) return;
                I = root.gameObject.AddComponent<ControlLayoutSheet>();
            }
            I.Show();
        }

        public void Show()
        {
            if (StartPage.Open || Open) return;
            UiKit.Ensure();
            if (_layer == null) Build();
            _slot = ControlLayoutKit.ActiveSlot;
            _selected = 0;
            _dragIndex = -1;
            _dragFinger = -1;
            Open = true;
            _layer.gameObject.SetActive(true);
            RefreshAll();
        }

        public static void Hide()
        {
            ControlLayoutKit.Save();
            Open = false;
            if (I != null)
            {
                I._dragIndex = -1;
                I._dragFinger = -1;
                if (I._layer != null) I._layer.gameObject.SetActive(false);
            }
            MobileShell.ApplyLayout();
        }

        void Build()
        {
            var go = new GameObject("ControlLayoutLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 160;   // 盖在设置层 150 上
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            var dim = UiKit.Box(_layer, "Dim", new Color(0f, 0f, 0f, 0.78f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = UiKit.Box(_layer, "Card", new Color(0.10f, 0.11f, 0.13f, 1f));
            UiKit.At(card.rectTransform, 260f, 70f, 1400f, 940f);
            card.raycastTarget = true;

            _body = UiKit.Node("Body", card.transform);
            UiKit.At(_body, 0f, 0f, 1400f, 940f);

            var title = UiKit.Label(_body, "Title", "自定义按键", 36, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 36f, 18f, 360f, 60f);

            var hint = UiKit.Label(_body, "Hint", "拖动舞台里的按键摆位置；选中后调大小、不透明度；每次修改自动保存当前方案",
                19, new Color(0.55f, 0.58f, 0.62f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(hint.rectTransform, 380f, 24f, 760f, 48f);

            var close = UiKit.Btn(_body, "Close", "关 闭", new Color(0.22f, 0.28f, 0.34f, 1f), UiTheme.Text, 28,
                delegate { Hide(); });
            UiKit.At(close.GetComponent<RectTransform>(), 1164f, 18f, 200f, 88f);

            // 3 套方案切换 + 重置
            for (int i = 0; i < ControlLayoutKit.SlotCount; i++)
            {
                int idx = i;
                _slotBtns[i] = UiKit.Btn(_body, "Slot" + i, "方案 " + (i + 1), SlotOff, UiTheme.Text, 26,
                    delegate { SwitchSlot(idx); });
                UiKit.At(_slotBtns[i].GetComponent<RectTransform>(), 36f + 208f * i, 100f, 196f, 88f);
            }

            var reset = UiKit.Btn(_body, "Reset", "重置本方案", new Color(0.30f, 0.20f, 0.18f, 0.95f), UiTheme.Text, 24,
                delegate { ResetCurrent(); });
            UiKit.At(reset.GetComponent<RectTransform>(), 700f, 100f, 240f, 88f);

            // 舞台（16:9，对照实际屏幕比例）
            var stage = UiKit.Box(_body, "Stage", new Color(0.05f, 0.07f, 0.09f, 0.96f));
            UiKit.At(stage.rectTransform, StageX, StageY, StageW, StageH);
            stage.raycastTarget = true;
            _stage = stage.rectTransform;

            for (int i = 0; i < ControlLayoutKit.KeyCount; i++)
            {
                int idx = i;
                Button btn = UiKit.Btn(_stage, "Key" + i, ControlLayoutKit.NameOf(i), KeyCols[i], UiTheme.Text, 24,
                    delegate { SelectKey(idx); });
                _keyBtns[i] = btn;
            }

            // 舞台下面一排快选键（点它也能选中）
            for (int i = 0; i < ControlLayoutKit.KeyCount; i++)
            {
                int idx = i;
                _pickBtns[i] = UiKit.Btn(_body, "Pick" + i, ControlLayoutKit.NameOf(i), PickOff, UiTheme.Text, 22,
                    delegate { SelectKey(idx); });
                UiKit.At(_pickBtns[i].GetComponent<RectTransform>(), 36f + 126f * i, 735f, 118f, 88f);
            }

            // 右侧：选中键 + 大小 + 不透明度
            _selText = UiKit.Label(_body, "SelText", "当前选中：攻击", 30, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(_selText.rectTransform, 936f, 205f, 428f, 52f);

            _sizeText = UiKit.Label(_body, "SizeText", "按键大小：100%", 24, UiTheme.Text, TextAnchor.MiddleLeft);
            UiKit.At(_sizeText.rectTransform, 936f, 272f, 428f, 44f);

            var sizeDown = UiKit.Btn(_body, "SizeDown", "缩小 10%", new Color(0.17f, 0.18f, 0.21f, 1f), UiTheme.Text, 22,
                delegate { NudgeScale(-ControlLayoutKit.ScaleStep); });
            UiKit.At(sizeDown.GetComponent<RectTransform>(), 936f, 326f, 208f, 92f);

            var sizeUp = UiKit.Btn(_body, "SizeUp", "放大 10%", new Color(0.17f, 0.18f, 0.21f, 1f), UiTheme.Text, 22,
                delegate { NudgeScale(ControlLayoutKit.ScaleStep); });
            UiKit.At(sizeUp.GetComponent<RectTransform>(), 1156f, 326f, 208f, 92f);

            _alphaText = UiKit.Label(_body, "AlphaText", "不透明度：100%", 24, UiTheme.Text, TextAnchor.MiddleLeft);
            UiKit.At(_alphaText.rectTransform, 936f, 440f, 428f, 44f);

            var alphaDown = UiKit.Btn(_body, "AlphaDown", "更透明 10%", new Color(0.17f, 0.18f, 0.21f, 1f), UiTheme.Text, 22,
                delegate { NudgeAlpha(-ControlLayoutKit.AlphaStep); });
            UiKit.At(alphaDown.GetComponent<RectTransform>(), 936f, 494f, 208f, 92f);

            var alphaUp = UiKit.Btn(_body, "AlphaUp", "更不透明 10%", new Color(0.17f, 0.18f, 0.21f, 1f), UiTheme.Text, 22,
                delegate { NudgeAlpha(ControlLayoutKit.AlphaStep); });
            UiKit.At(alphaUp.GetComponent<RectTransform>(), 1156f, 494f, 208f, 92f);

            var tip = UiKit.Label(_body, "Tip",
                "玩法说明\n· 直接拖舞台里的键，或先点下方小键选中\n· 大小范围 80%–150%，不透明度 30%–100%\n· 3 套方案各自保存，切换方案立即应用\n· 精简模式会隐藏退 / 车 / 手电（设置里切换）",
                19, new Color(0.55f, 0.58f, 0.62f, 1f), TextAnchor.UpperLeft);
            UiKit.At(tip.rectTransform, 936f, 606f, 428f, 200f);

            _footerText = UiKit.Label(_body, "FooterText", "当前方案：方案 1　已自动保存", 20,
                new Color(0.58f, 0.60f, 0.63f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(_footerText.rectTransform, 36f, 842f, 880f, 52f);

            _layer.gameObject.SetActive(false);
        }

        void SwitchSlot(int slot)
        {
            ControlLayoutKit.SetActiveSlot(slot);
            _slot = ControlLayoutKit.ActiveSlot;
            ControlLayoutKit.Save();
            RefreshAll();
            MobileShell.ApplyLayout();
        }

        void ResetCurrent()
        {
            ControlLayoutKit.ResetSlot(_slot);
            RefreshAll();
            MobileShell.ApplyLayout();
            ToastLog.Push("方案 " + (_slot + 1) + " 已重置为默认键位");
        }

        void SelectKey(int index)
        {
            if (index < 0 || index >= ControlLayoutKit.KeyCount) return;
            _selected = index;
            RefreshAll();
        }

        void NudgeScale(float delta)
        {
            ControlLayoutKit.AdjustScale(_slot, _selected, delta);
            ControlLayoutKit.Save();
            RefreshAll();
            MobileShell.ApplyLayout();
        }

        void NudgeAlpha(float delta)
        {
            ControlLayoutKit.AdjustAlpha(_slot, _selected, delta);
            ControlLayoutKit.Save();
            RefreshAll();
            MobileShell.ApplyLayout();
        }

        // ---------------- 舞台拖拽（直接读触摸/鼠标，只认落在舞台里的输入） ----------------

        void Update()
        {
            if (!Open || _layer == null || !_layer.gameObject.activeSelf) return;

            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began)
                    {
                        if (_dragIndex < 0 && TryStartDrag(t.position, t.fingerId)) { }
                    }
                    else if (_dragIndex >= 0 && _dragFinger == t.fingerId)
                    {
                        if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                            MoveDrag(t.position);
                        else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                            EndDrag();
                    }
                }
                return;
            }

            // 触点全没了（系统打断）：把触摸拖拽收掉，免得状态卡住
            if (_dragIndex >= 0 && _dragFinger >= 0) EndDrag();
            _dragFinger = -1;

            Vector2 mp = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                if (_dragIndex < 0) TryStartDrag(mp, -1);
            }
            else if (_dragIndex >= 0)
            {
                if (Input.GetMouseButton(0)) MoveDrag(mp);
                else EndDrag();
            }
        }

        bool TryStartDrag(Vector2 screenPos, int fingerId)
        {
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, screenPos, null, out lp))
                return false;
            if (lp.x < 0f || lp.x > StageW || lp.y > 0f || lp.y < -StageH) return false;

            float nx = lp.x / StageW;
            float ny = 1f + lp.y / StageH;
            float localDown = -lp.y;

            int hit = -1;
            float best = float.MaxValue;
            for (int i = 0; i < ControlLayoutKit.KeyCount; i++)
            {
                ControlLayoutKit.KeyLayout v = ControlLayoutKit.Get(_slot, i);
                float d = ControlLayoutKit.BaseDiameter(i) * UiLayout.TouchDesign * v.Scale * (StageW / UiLayout.BaseW);
                float cx = v.X * StageW;
                float cy = (1f - v.Y) * StageH;
                float r = Mathf.Max(d * 0.5f, 28f);   // 小键也给一点抓取余量
                float dx = lp.x - cx;
                float dy = localDown - cy;
                float dist2 = dx * dx + dy * dy;
                if (dist2 <= r * r && dist2 < best) { best = dist2; hit = i; }
            }
            if (hit < 0) return false;

            _selected = hit;
            _dragIndex = hit;
            _dragFinger = fingerId;
            ControlLayoutKit.KeyLayout cur = ControlLayoutKit.Get(_slot, hit);
            _grabDX = cur.X - nx;
            _grabDY = cur.Y - ny;
            RefreshAll();
            return true;
        }

        void MoveDrag(Vector2 screenPos)
        {
            if (_dragIndex < 0) return;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, screenPos, null, out lp))
                return;
            float nx = lp.x / StageW + _grabDX;
            float ny = 1f + lp.y / StageH + _grabDY;
            ControlLayoutKit.SetPosition(_slot, _dragIndex, nx, ny);
            RefreshPreview();
            MobileShell.ApplyLayout();
        }

        void EndDrag()
        {
            if (_dragIndex >= 0) ControlLayoutKit.Save();
            _dragIndex = -1;
            _dragFinger = -1;
        }

        // ---------------- 刷新 ----------------

        void RefreshAll()
        {
            if (_slotBtns[0] == null) return;
            _slot = ControlLayoutKit.ActiveSlot;

            for (int i = 0; i < ControlLayoutKit.SlotCount; i++)
            {
                var img = _slotBtns[i].targetGraphic;
                if (img != null) img.color = (i == _slot) ? SlotOn : SlotOff;
            }
            for (int i = 0; i < ControlLayoutKit.KeyCount; i++)
            {
                var pickImg = _pickBtns[i].targetGraphic;
                if (pickImg != null) pickImg.color = (i == _selected) ? PickOn : PickOff;
            }

            ControlLayoutKit.KeyLayout sel = ControlLayoutKit.Get(_slot, _selected);
            if (_selText != null) _selText.text = "当前选中：" + ControlLayoutKit.NameOf(_selected);
            if (_sizeText != null) _sizeText.text = "按键大小：" + Mathf.RoundToInt(sel.Scale * 100f) + "%";
            if (_alphaText != null) _alphaText.text = "不透明度：" + Mathf.RoundToInt(sel.Alpha * 100f) + "%";
            if (_footerText != null) _footerText.text = "当前方案：方案 " + (_slot + 1) + "　已自动保存";

            RefreshPreview();
        }

        void RefreshPreview()
        {
            for (int i = 0; i < ControlLayoutKit.KeyCount; i++)
            {
                if (_keyBtns[i] == null) continue;
                ControlLayoutKit.KeyLayout v = ControlLayoutKit.Get(_slot, i);

                float d = ControlLayoutKit.BaseDiameter(i) * UiLayout.TouchDesign * v.Scale * (StageW / UiLayout.BaseW);
                var rt = _keyBtns[i].GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(d, d);
                rt.anchoredPosition = new Vector2(v.X * StageW, -(1f - v.Y) * StageH);

                var img = _keyBtns[i].targetGraphic;
                if (img != null)
                {
                    Color c = KeyCols[i];
                    if (i == _selected)
                    {
                        c.r = Mathf.Min(1f, c.r * 1.18f);
                        c.g = Mathf.Min(1f, c.g * 1.18f);
                        c.b = Mathf.Min(1f, c.b * 1.18f);
                    }
                    c.a = KeyCols[i].a * v.Alpha;
                    img.color = c;
                }

                var label = _keyBtns[i].GetComponentInChildren<Text>();
                if (label != null) label.fontSize = Mathf.Max(16, Mathf.RoundToInt(d * 0.32f));
            }
        }
    }
}
// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.78 设置弹层）
// 职责：点顶上的齿轮弹出来的设置——一天多长、主音量、摇杆大小、自动存档开关。
// 规矩：只读写 GameBootstrap 的公开字段，不碰存档文件；关掉就整层隐藏。
// 说明：不占页签（15 个页签已经排满了），做成盖在面板上的弹层；
//       层级 150，比开场层（200）低，开场时弹不出来。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Settings;
using Game.Sim.Time;
using Game.UI.Ugui;

namespace Game.UI
{
    public class SettingsSheet : MonoBehaviour
    {
        public static SettingsSheet I;
        public static bool Open;

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            Open = false;
            if (I == this) I = null;
        }

        /// <summary>没有实例就临时建一个（场景忘了挂也能用）</summary>
        public static void Toggle()
        {
            if (Open) { Hide(); return; }

            if (I == null)
            {
                var root = GameBootstrap.I;
                if (root == null) return;
                I = root.gameObject.AddComponent<SettingsSheet>();
            }
            I.Show();
        }

        public void Show()
        {
            if (StartPage.Open) return;    // 还没进游戏，别弹设置
            UiKit.Ensure();
            if (_layer == null) Build();
            Open = true;
            _layer.gameObject.SetActive(true);
            Redraw();
        }

        public static void Hide()
        {
            Open = false;
            if (I != null && I._layer != null) I._layer.gameObject.SetActive(false);
        }

        void Build()
        {
            var go = new GameObject("SettingsLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 150;
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            var dim = UiKit.Box(_layer, "Dim", new Color(0f, 0f, 0f, 0.72f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;      // 挡住底下一切点击

            var card = UiKit.Box(_layer, "Card", new Color(0.10f, 0.11f, 0.13f, 1f));
            UiKit.At(card.rectTransform, 340f, 70f, 1240f, 940f);
            card.raycastTarget = true;

            _body = UiKit.Node("Body", card.transform);
            UiKit.At(_body, 0f, 0f, 1240f, 940f);

            _layer.gameObject.SetActive(false);
        }

        void Redraw()
        {
            for (int i = _body.childCount - 1; i >= 0; i--)
                Object.Destroy(_body.GetChild(i).gameObject);

            var b = GameBootstrap.I;
            if (b == null) return;

            var title = UiKit.Label(_body, "Title", "设置", 40, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 34f, 20f, 400f, 64f);

            var hint = UiKit.Label(_body, "Hint", "这些只存在这台设备上，不跟着存档走", 20,
                new Color(0.50f, 0.52f, 0.55f, 1f), TextAnchor.MiddleRight);
            UiKit.At(hint.rectTransform, 640f, 30f, 566f, 48f);

            // ① 一天多长
            Row(100f, "一天多长", "现实 " + b.DayMinutes + " 分钟");
            for (int i = 0; i < DayLength.Options.Length; i++)
            {
                int m = DayLength.Options[i];
                bool on = m == b.DayMinutes;
                Pick(290f + (182f) * i, 100f, 170f, m + " 分钟", on, delegate
                {
                    b.SetDayMinutes(m);
                    Redraw();
                });
            }

            // ② 主音量
            int volPct = Mathf.RoundToInt(b.MasterVolume * 100f);
            Row(220f, "主音量", volPct + "%");
            int[] vols = { 0, 25, 50, 75, 100 };
            for (int i = 0; i < vols.Length; i++)
            {
                int v = vols[i];
                bool on = Mathf.Abs(volPct - v) < 13;   // 就近高亮（0.8 → 75 也亮）
                Pick(290f + 160f * i, 220f, 148f, v + "%", on, delegate
                {
                    b.SetMasterVolume(v / 100f);
                    Redraw();
                });
            }

            // ③ 摇杆大小
            float js = b.JoyScale;
            Row(340f, "摇杆大小", js < 0.9f ? "小" : (js > 1.15f ? "大" : "中"));
            float[] scales = { 0.75f, 1.0f, 1.35f };
            string[] names = { "小", "中", "大" };
            for (int i = 0; i < scales.Length; i++)
            {
                int idx = i;
                bool on = Mathf.Abs(js - scales[i]) < 0.1f;
                Pick(290f + 212f * i, 340f, 200f, names[i], on, delegate
                {
                    b.SetJoyScale(scales[idx]);
                    Redraw();
                });
            }

            // v1.2.7 I3：自定义按键入口（3 套方案、拖动摆位、调大小透明度）
            var layoutBtn = UiKit.Btn(_body, "CustomLayout", "自定义按键", new Color(0.20f, 0.28f, 0.34f, 1f),
                UiTheme.Text, 24, delegate { ControlLayoutSheet.Toggle(); });
            UiKit.At(layoutBtn.GetComponent<RectTransform>(), 950f, 348f, 250f, 100f);

            // ④ 自动存档
            Row(460f, "每天自动存档", b.AutoSaveOn ? "开" : "关");
            Pick(290f, 460f, 200f, "开", b.AutoSaveOn, delegate
            {
                b.AutoSaveOn = true;
                ToastLog.Push("每天天亮自动存档：已开");
                Redraw();
            });
            Pick(510f, 460f, 200f, "关", !b.AutoSaveOn, delegate
            {
                b.AutoSaveOn = false;
                ToastLog.Push("自动存档已关，记得自己存");
                Redraw();
            });

            // ⑥ v1.1.6 画质：低 / 中 / 高（跟自动存档同一行，右边空位）
            var qLabel = UiKit.Label(_body, "QualityLabel", "画质", 28, UiTheme.Text, TextAnchor.MiddleLeft);
            UiKit.At(qLabel.rectTransform, 730f, 460f, 90f, 90f);
            string[] qNames = { "低", "中", "高" };
            for (int i = 0; i < qNames.Length; i++)
            {
                int tier = i;
                bool on = b.QualityTier == i;
                Pick(830f + 135f * i, 460f, 125f, qNames[i], on, delegate
                {
                    b.SetQualityTier(tier);
                    ToastLog.Push("画质已切到：" + qNames[tier]);
                    Redraw();
                });
            }

            // ⑤ v1.2.7 I4：传统 / 精简两档操作模式
            int mode = ControlLayoutKit.Mode;
            Row(580f, "操作模式", ControlLayoutKit.ModeName(mode));
            Pick(290f, 580f, 200f, "传统", mode == ControlLayoutKit.ModeTraditional, delegate
            {
                ControlLayoutKit.SetMode(ControlLayoutKit.ModeTraditional);
                ControlLayoutKit.Save();
                MobileShell.ApplyLayout();
                ToastLog.Push("操作模式：传统（显示全部按键）");
                Redraw();
            });
            Pick(510f, 580f, 200f, "精简", mode == ControlLayoutKit.ModeCompact, delegate
            {
                ControlLayoutKit.SetMode(ControlLayoutKit.ModeCompact);
                ControlLayoutKit.Save();
                MobileShell.ApplyLayout();
                ToastLog.Push("操作模式：精简（隐藏退 / 车 / 手电）");
                Redraw();
            });
            var modeHint = UiKit.Label(_body, "ModeHint", "传统：显示全部按键\n精简：隐藏退 / 车 / 手电", 18,
                new Color(0.55f, 0.58f, 0.62f, 1f), TextAnchor.UpperLeft);
            UiKit.At(modeHint.rectTransform, 730f, 598f, 470f, 80f);

            // ⑥ v1.2.7 I5：自动攻击（攻击范围内有怪自动挥）
            bool autoAttack = CombatSettingsKit.AutoAttack;
            Row(700f, "自动攻击", autoAttack ? "开" : "关");
            Pick(290f, 700f, 200f, "开", autoAttack, delegate
            {
                CombatSettingsKit.AutoAttack = true;
                ToastLog.Push("自动攻击：已开");
                Redraw();
            });
            Pick(510f, 700f, 200f, "关", !autoAttack, delegate
            {
                CombatSettingsKit.AutoAttack = false;
                ToastLog.Push("自动攻击：已关");
                Redraw();
            });
            var autoHint = UiKit.Label(_body, "AutoHint", "开启后攻击范围内有怪自动挥击\n关掉则只能手动点攻击", 18,
                new Color(0.55f, 0.58f, 0.62f, 1f), TextAnchor.UpperLeft);
            UiKit.At(autoHint.rectTransform, 730f, 718f, 470f, 80f);

            // ⑦ 激活码（免费版显示"无需激活"，收费版显示状态）
            var lic = UiKit.Btn(_body, "Lic", "激活码", new Color(0.20f, 0.24f, 0.30f, 1f), UiTheme.Text, 28,
                delegate { LicenseSheet.Toggle(); });
            UiKit.At(lic.GetComponent<RectTransform>(), 34f, 820f, 240f, 100f);

            var licState = UiKit.Label(_body, "LicState", Game.Core.Licensing.StartupGate.StatusText, 20,
                new Color(0.50f, 0.54f, 0.56f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(licState.rectTransform, 290f, 842f, 540f, 56f);

            // 关闭
            var close = UiKit.Btn(_body, "Close", "关 闭", new Color(0.22f, 0.28f, 0.34f, 1f), UiTheme.Text, 30,
                delegate { Hide(); });
            UiKit.At(close.GetComponent<RectTransform>(), 870f, 820f, 330f, 100f);
        }

        void Row(float y, string label, string value)
        {
            var l = UiKit.Label(_body, "L" + label, label, 28, UiTheme.Text, TextAnchor.MiddleLeft);
            UiKit.At(l.rectTransform, 34f, y, 240f, 90f);

            var v = UiKit.Label(_body, "V" + label, value, 24, new Color(0.58f, 0.60f, 0.63f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(v.rectTransform, 34f, y + 62f, 240f, 34f);
        }

        void Pick(float x, float y, float w, string caption, bool on, UnityEngine.Events.UnityAction act)
        {
            var btn = UiKit.Btn(_body, "P" + caption + x, caption,
                on ? new Color(0.24f, 0.36f, 0.30f, 1f) : new Color(0.17f, 0.18f, 0.21f, 1f),
                on ? UiTheme.Text : new Color(0.72f, 0.74f, 0.76f, 1f), 26, act);
            UiKit.At(btn.GetComponent<RectTransform>(), x, y + 8f, w, 100f);
        }
    }
}

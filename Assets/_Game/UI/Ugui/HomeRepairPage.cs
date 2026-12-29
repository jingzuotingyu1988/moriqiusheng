// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.2.3 E4 修楼弹层）
// 职责：盖在面板上的「修楼」弹层——5 个部位（门/窗/墙与地板/电灯/床）逐档列出，
//       每档选一款外观，点「修这档」扣材料开始修；有修复进行中时显示剩余秒数。
// 规矩：只读 home_repair 配置与家状态，动手只调 GameBootstrap.RepairHomePart；
//       不暂停时钟（修复按现实秒走）；关掉只隐藏本层，不动 Clock.Paused。
// 说明：不占页签，层级 165（高于占楼 160，低于开场层 200）。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Sim.Home;
using Game.UI.Ugui;

namespace Game.UI
{
    public class HomeRepairPage : MonoBehaviour
    {
        public static HomeRepairPage I;
        public static bool Open;

        const float RowW = 1150f;
        const float TierRowH = 150f;
        const float PartHeadH = 58f;

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;
        string _lastSig = "";
        Text _summaryText;
        readonly Dictionary<string, Text> _partStateTexts = new Dictionary<string, Text>();
        readonly Dictionary<string, int> _picked = new Dictionary<string, int>();

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            Open = false;
            if (I == this) I = null;
        }

        public static void Show()
        {
            if (StartPage.Open) return;
            var b = GameBootstrap.I;
            if (b == null) return;
            if (I == null) I = b.gameObject.AddComponent<HomeRepairPage>();
            I.OpenIt();
        }

        public static void Hide()
        {
            Open = false;
            if (I != null && I._layer != null) I._layer.gameObject.SetActive(false);
        }

        void OpenIt()
        {
            UiKit.Ensure();
            if (_layer == null) Build();
            Open = true;
            _layer.gameObject.SetActive(true);
            Redraw();
        }

        void Build()
        {
            var go = new GameObject("HomeRepairLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 165;
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            var dim = UiKit.Box(_layer, "Dim", new Color(0f, 0f, 0f, 0.76f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = UiKit.Box(_layer, "Card", new Color(0.10f, 0.11f, 0.13f, 1f));
            UiKit.At(card.rectTransform, 340f, 120f, 1240f, 840f);
            card.raycastTarget = true;

            _body = UiKit.Node("Body", card.transform);
            UiKit.At(_body, 0f, 0f, 1240f, 840f);

            _layer.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!Open || _body == null) return;
            var b = GameBootstrap.I;
            if (b == null) return;
            string sig = SignatureOf(b);
            if (sig != _lastSig) { Redraw(); return; }
            RefreshLive(b);
        }

        /// <summary>只刷新倒计时文字，不重建列表（避免每秒把滚动位置拉回顶部）</summary>
        void RefreshLive(GameBootstrap b)
        {
            if (b == null || b.Base == null || b.HomeRepair == null) return;
            if (_summaryText != null) _summaryText.text = b.HomeRepairSummary();
            foreach (var kv in _partStateTexts)
            {
                if (kv.Value == null) continue;
                string txt = "当前：" + b.HomeRepair.CurrentLabel(b.Base, kv.Key);
                if (kv.Value.text != txt) kv.Value.text = txt;
            }
        }

        static string SignatureOf(GameBootstrap b)
        {
            if (b == null || b.Base == null) return "nobase";
            var s = b.Base;
            return (s.HomeSet ? "1" : "0") + "|" + s.HomeCandidateId + "|" + s.HomeFloor + "|" + s.HomeRoom
                 + "|" + s.HomeDoorTier + ":" + s.HomeDoorStyle
                 + "|" + s.HomeWindowTier + ":" + s.HomeWindowStyle
                 + "|" + s.HomeFloorTier + ":" + s.HomeFloorStyle
                 + "|" + s.HomeLightTier + ":" + s.HomeLightStyle
                 + "|" + s.HomeBedTier + ":" + s.HomeBedStyle
                 + "|" + s.HomeRepairPart + ":" + s.HomeRepairTier + ":" + s.HomeRepairStyle;
        }

        void Redraw()
        {
            for (int i = _body.childCount - 1; i >= 0; i--)
                Object.Destroy(_body.GetChild(i).gameObject);
            _summaryText = null;
            _partStateTexts.Clear();

            var b = GameBootstrap.I;
            if (b == null) return;
            _lastSig = SignatureOf(b);

            var title = UiKit.Label(_body, "Title", "修 楼", 40, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 34f, 16f, 300f, 62f);

            var hint = UiKit.Label(_body, "Hint", "门 / 窗 / 墙与地板 / 电灯 / 床　逐块修　一次只能修一块",
                20, new Color(0.52f, 0.55f, 0.58f, 1f), TextAnchor.MiddleRight);
            UiKit.At(hint.rectTransform, 340f, 24f, 866f, 48f);

            if (b.Base == null || !b.Base.HomeSet)
            {
                var none = UiKit.Label(_body, "None", "还没有家——先回「我的家」选楼占一间房，再来修楼。",
                    28, UiTheme.Dim, TextAnchor.MiddleCenter);
                UiKit.At(none.rectTransform, 60f, 300f, 1120f, 100f);
                CloseButton("关 闭");
                return;
            }

            if (b.HomeRepair == null)
            {
                var none = UiKit.Label(_body, "None", "楼体修复配置没载进来（home_repair.json）",
                    28, UiTheme.Bad, TextAnchor.MiddleCenter);
                UiKit.At(none.rectTransform, 60f, 300f, 1120f, 100f);
                CloseButton("关 闭");
                return;
            }

            var sum = UiKit.Label(_body, "Summary", b.HomeRepairSummary(), 20, UiTheme.Text, TextAnchor.MiddleLeft);
            UiKit.At(sum.rectTransform, 34f, 78f, 1172f, 44f);
            _summaryText = sum;

            var frame = UiKit.Box(_body, "ScrollFrame", new Color(0.07f, 0.08f, 0.09f, 1f));
            UiKit.At(frame.rectTransform, 16f, 128f, 1208f, 606f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 8f, 8f, 1192f, 590f);

            var parts = b.HomeRepair.Parts;
            if (parts == null || parts.Count == 0)
            {
                var none = UiKit.Label(content, "None", "没有楼体修复档位配置", 24, UiTheme.Dim, TextAnchor.MiddleCenter);
                var le0 = none.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 60f; le0.preferredHeight = 60f;
            }
            else
            {
                for (int i = 0; i < parts.Count; i++)
                    if (parts[i] != null) DrawPart(content, b, parts[i]);
            }

            var tip = UiKit.Label(_body, "Tip", "锤子 ×1（背包 + 仓库合计，不消耗）　·　材料先扣仓库，不够再扣背包　·　修好立刻生效",
                20, new Color(0.58f, 0.60f, 0.63f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(tip.rectTransform, 34f, 750f, 840f, 60f);

            CloseButton("关 闭");
        }

        void DrawPart(Transform content, GameBootstrap b, RepairPartDef part)
        {
            bool active = b.Base.HomeRepairPart == part.Id;
            bool done = b.HomeRepair.IsRepaired(b.Base, part.Id);

            var head = UiKit.Box(content, "PartHead_" + part.Id, new Color(0.13f, 0.15f, 0.18f, 1f));
            var hle = head.gameObject.AddComponent<LayoutElement>();
            hle.minHeight = PartHeadH; hle.preferredHeight = PartHeadH;

            var ht = UiKit.Label(head.transform, "PartName", part.Name, 26,
                done ? UiTheme.Good : UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(ht.rectTransform, 16f, 4f, 280f, 50f);

            var hs = UiKit.Label(head.transform, "PartState",
                "当前：" + b.HomeRepair.CurrentLabel(b.Base, part.Id),
                20, active ? UiTheme.Good : (done ? UiTheme.Good : UiTheme.Text), TextAnchor.MiddleLeft);
            UiKit.At(hs.rectTransform, 300f, 4f, RowW - 320f, 50f);
            _partStateTexts[part.Id] = hs;

            if (part.Tiers == null) return;
            for (int i = 0; i < part.Tiers.Count; i++)
            {
                var tier = part.Tiers[i];
                if (tier != null) DrawTier(content, b, part, tier);
            }
        }

        void DrawTier(Transform content, GameBootstrap b, RepairPartDef part, RepairTierDef tier)
        {
            var row = UiKit.Box(content, "Tier_" + part.Id + "_" + tier.Id, new Color(0.11f, 0.12f, 0.14f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = TierRowH; le.preferredHeight = TierRowH;

            string title = tier.Name;
            if (part.Id == "bed")
                title += "　·　睡觉恢复 ×" + tier.RecoveryMultiplier.ToString("0.0");
            var nt = UiKit.Label(row.transform, "Name", title, 24, UiTheme.Text, TextAnchor.MiddleLeft);
            UiKit.At(nt.rectTransform, 16f, 8f, RowW - 280f, 34f);

            string cost = "材料：" + CostText(b, tier);
            var ct = UiKit.Label(row.transform, "Cost", cost + "　·　耗时 " + tier.Seconds.ToString("0") + " 秒",
                18, new Color(0.68f, 0.70f, 0.73f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(ct.rectTransform, 16f, 44f, RowW - 280f, 30f);

            string key = part.Id + "|" + tier.Id;
            int picked = 0;
            _picked.TryGetValue(key, out picked);
            int styles = tier.Sprites != null ? tier.Sprites.Count : 0;
            if (picked >= styles) picked = 0;

            for (int s = 0; s < styles && s < 6; s++)
            {
                int si = s;
                bool sel = si == picked;
                var sb = UiKit.Btn(row.transform, "Style_" + part.Id + "_" + tier.Id + "_" + si,
                    BuildingRepairSystem.StyleLabel(si) + " 款",
                    sel ? new Color(0.26f, 0.42f, 0.34f, 1f) : new Color(0.17f, 0.19f, 0.23f, 1f),
                    UiTheme.Text, 20, delegate
                    {
                        _picked[key] = si;
                        Redraw();
                    });
                UiKit.At(sb.GetComponent<RectTransform>(), 16f + si * 82f, 84f, 74f, 50f);
            }

            string tierId = tier.Id;
            var btn = UiKit.Btn(row.transform, "Repair_" + part.Id + "_" + tier.Id, "修这档", new Color(0.34f, 0.28f, 0.19f, 1f),
                UiTheme.Text, 24, delegate
                {
                    string msg = b.RepairHomePart(part.Id, tierId, _picked.ContainsKey(key) ? _picked[key] : 0);
                    ToastLog.Push(msg);
                    Redraw();
                });
            UiKit.At(btn.GetComponent<RectTransform>(), RowW - 232f, 70f, 212f, 64f);
        }

        string CostText(GameBootstrap b, RepairTierDef tier)
        {
            if (tier.Cost == null || tier.Cost.Count == 0) return "无";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < tier.Cost.Count; i++)
            {
                var c = tier.Cost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                if (sb.Length > 0) sb.Append("、");
                sb.Append(b.DisplayName(c.Id)).Append("×").Append(c.Count);
            }
            return sb.Length > 0 ? sb.ToString() : "无";
        }

        void CloseButton(string caption)
        {
            var close = UiKit.Btn(_body, "Close", caption, new Color(0.22f, 0.25f, 0.30f, 1f), UiTheme.Text, 26,
                delegate { Hide(); });
            UiKit.At(close.GetComponent<RectTransform>(), 910f, 754f, 300f, 62f);
        }
    }
}
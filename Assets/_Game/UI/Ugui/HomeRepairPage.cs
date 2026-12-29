// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.2.3 E4/E5 修楼弹层）
// 职责：盖在面板上的「修楼」弹层——5 个部位（门/窗/墙与地板/电灯/床）逐档列出，
//       每档选一款外观，可单修一块，也可「全修 4 部位（自动排队）」；右侧外观预览：
//       点档位/款式/修这档切该档贴图，4 个结构部位全修完自动切「修复后」整图。
// 规矩：只读 home_repair 配置与家状态，动手只调 GameBootstrap.RepairHomePart / RepairHomeAll；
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

        const float RowW = 880f;
        const float TierRowH = 150f;
        const float PartHeadH = 58f;

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;
        string _lastSig = "";
        Text _summaryText;
        readonly Dictionary<string, Text> _partStateTexts = new Dictionary<string, Text>();
        readonly Dictionary<string, int> _picked = new Dictionary<string, int>();
        readonly Dictionary<string, string> _planTier = new Dictionary<string, string>();
        readonly Dictionary<string, int> _planStyle = new Dictionary<string, int>();
        readonly Dictionary<string, string> _seenDone = new Dictionary<string, string>();

        // 右侧预览：默认看整楼（修复前 / 修复后）；点部位档位或完成一块后切该档贴图
        bool _previewWhole = true;
        string _previewPart = "door";
        string _previewTier = "";
        int _previewStyle = 0;
        Image _previewImage;
        Text _previewCaption;
        Sprite _previewSprite;

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            Open = false;
            if (_previewSprite != null) Destroy(_previewSprite);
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
            SyncSeenDone();
            _previewWhole = true;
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
            if (sig != _lastSig)
            {
                DetectCompletedPreview(b);
                Redraw();
                return;
            }
            RefreshLive(b);
        }

        /// <summary>只刷新倒计时和全修计划文字，不重建列表（避免每秒把滚动位置拉回顶部）</summary>
        void RefreshLive(GameBootstrap b)
        {
            if (b == null || b.Base == null || b.HomeRepair == null) return;
            if (_summaryText != null) _summaryText.text = b.HomeRepairSummary();
            foreach (var kv in _partStateTexts)
            {
                if (kv.Value == null) continue;
                string txt = "当前：" + b.HomeRepair.CurrentLabel(b.Base, kv.Key);
                if (BuildingRepairSystem.IsStructural(kv.Key)) txt += "　｜　" + PlanLabel(b, kv.Key);
                if (kv.Value.text != txt) kv.Value.text = txt;
            }
        }

        static string SignatureOf(GameBootstrap b)
        {
            if (b == null || b.Base == null) return "nobase";
            var s = b.Base;
            var sb = new System.Text.StringBuilder();
            sb.Append(s.HomeSet ? '1' : '0').Append('|').Append(s.HomeCandidateId).Append('|')
              .Append(s.HomeFloor).Append('|').Append(s.HomeRoom)
              .Append('|').Append(s.HomeDoorTier).Append(':').Append(s.HomeDoorStyle)
              .Append('|').Append(s.HomeWindowTier).Append(':').Append(s.HomeWindowStyle)
              .Append('|').Append(s.HomeFloorTier).Append(':').Append(s.HomeFloorStyle)
              .Append('|').Append(s.HomeLightTier).Append(':').Append(s.HomeLightStyle)
              .Append('|').Append(s.HomeBedTier).Append(':').Append(s.HomeBedStyle)
              .Append('|').Append(s.HomeRepairPart).Append(':').Append(s.HomeRepairTier).Append(':').Append(s.HomeRepairStyle)
              .Append('|');
            if (s.HomeRepairQueue != null)
                for (int i = 0; i < s.HomeRepairQueue.Count; i++) sb.Append(s.HomeRepairQueue[i]).Append(';');
            return sb.ToString();
        }

        void SyncSeenDone()
        {
            _seenDone.Clear();
            var b = GameBootstrap.I;
            if (b == null || b.Base == null || b.HomeRepair == null) return;
            for (int i = 0; i < b.HomeRepair.Parts.Count; i++)
            {
                var p = b.HomeRepair.Parts[i];
                if (p != null) _seenDone[p.Id] = b.HomeRepair.TierOf(b.Base, p.Id);
            }
        }

        /// <summary>修好一块自动把预览切到该档贴图；4 个结构部位全修完自动切修复后整图</summary>
        void DetectCompletedPreview(GameBootstrap b)
        {
            if (b == null || b.Base == null || b.HomeRepair == null) return;
            string newestPart = "";
            for (int i = 0; i < b.HomeRepair.Parts.Count; i++)
            {
                var p = b.HomeRepair.Parts[i];
                if (p == null) continue;
                string now = b.HomeRepair.TierOf(b.Base, p.Id);
                string old = "";
                _seenDone.TryGetValue(p.Id, out old);
                if (old == null) old = "";
                if (now != old)
                {
                    _seenDone[p.Id] = now;
                    if (!string.IsNullOrEmpty(now)) newestPart = p.Id;
                }
            }
            if (b.HomeRepair.AllStructureDone(b.Base))
            {
                _previewWhole = true;
                return;
            }
            if (!string.IsNullOrEmpty(newestPart))
            {
                _previewWhole = false;
                _previewPart = newestPart;
                _previewTier = b.HomeRepair.TierOf(b.Base, newestPart);
                _previewStyle = b.HomeRepair.StyleOf(b.Base, newestPart);
            }
        }

        void Redraw()
        {
            for (int i = _body.childCount - 1; i >= 0; i--)
                Object.Destroy(_body.GetChild(i).gameObject);
            _summaryText = null;
            _partStateTexts.Clear();
            _previewImage = null;
            _previewCaption = null;

            var b = GameBootstrap.I;
            if (b == null) return;
            _lastSig = SignatureOf(b);

            var title = UiKit.Label(_body, "Title", "修 楼", 40, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 34f, 16f, 300f, 62f);

            var hint = UiKit.Label(_body, "Hint", "门 / 窗 / 墙与地板 / 电灯 / 床　单修或全修（床不排全修）",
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
            UiKit.At(sum.rectTransform, 34f, 78f, 870f, 44f);
            _summaryText = sum;

            var frame = UiKit.Box(_body, "ScrollFrame", new Color(0.07f, 0.08f, 0.09f, 1f));
            UiKit.At(frame.rectTransform, 16f, 128f, 900f, 606f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 8f, 8f, 884f, 590f);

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

            BuildPreviewPanel(b);

            var tip = UiKit.Label(_body, "Tip", "锤子×1 不消耗　·　先扣仓库再扣背包",
                18, new Color(0.58f, 0.60f, 0.63f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(tip.rectTransform, 34f, 756f, 510f, 58f);

            var allBtn = UiKit.Btn(_body, "RepairAll", "全修 4 部位（自动排队）", new Color(0.24f, 0.38f, 0.30f, 1f),
                UiTheme.Text, 22, delegate
                {
                    var plans = BuildAllPlans(b);
                    string msg;
                    if (plans.Count == 0)
                        msg = b.HomeRepair.AllStructureDone(b.Base) ? "4 个楼体部位都修好了，不用全修" : "没有可修的楼体部位";
                    else
                        msg = b.RepairHomeAll(plans);
                    ToastLog.Push(msg);
                    Redraw();
                });
            UiKit.At(allBtn.GetComponent<RectTransform>(), 560f, 754f, 330f, 62f);

            CloseButton("关 闭");
        }

        List<RepairRequest> BuildAllPlans(GameBootstrap b)
        {
            var plans = new List<RepairRequest>();
            var parts = b.HomeRepair != null ? b.HomeRepair.Parts : null;
            if (parts == null) return plans;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part == null || !BuildingRepairSystem.IsStructural(part.Id)) continue;
                if (b.HomeRepair.IsRepaired(b.Base, part.Id)) continue;
                if (part.Tiers == null || part.Tiers.Count == 0) continue;
                string tierId = null;
                _planTier.TryGetValue(part.Id, out tierId);
                if (b.HomeRepair.FindTier(part.Id, tierId) == null) tierId = part.Tiers[0].Id;
                int style = 0;
                _planStyle.TryGetValue(part.Id, out style);
                if (style < 0 || style >= b.HomeRepair.StyleCount(part.Id, tierId)) style = 0;
                plans.Add(new RepairRequest { PartId = part.Id, TierId = tierId, StyleIndex = style });
            }
            return plans;
        }

        // ---------------- 右侧外观预览 ----------------

        void BuildPreviewPanel(GameBootstrap b)
        {
            var pf = UiKit.Box(_body, "PreviewFrame", new Color(0.07f, 0.08f, 0.09f, 1f));
            UiKit.At(pf.rectTransform, 924f, 128f, 300f, 606f);

            var pt = UiKit.Label(pf.transform, "PreviewTitle", "外观预览", 22, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(pt.rectTransform, 16f, 10f, 268f, 32f);

            var img = UiKit.Box(pf.transform, "PreviewImage", new Color(0.16f, 0.17f, 0.20f, 1f));
            UiKit.At(img.rectTransform, 20f, 46f, 260f, 230f);
            img.raycastTarget = false;
            _previewImage = img;

            var cap = UiKit.Label(pf.transform, "PreviewCaption", "", 18, UiTheme.Text, TextAnchor.UpperLeft);
            UiKit.At(cap.rectTransform, 16f, 286f, 268f, 150f);
            _previewCaption = cap;

            var tip = UiKit.Label(pf.transform, "PreviewTip", "点任意档位、款式或「修这档」\n可看对应贴图；全修完看修复后整图",
                16, new Color(0.55f, 0.58f, 0.61f, 1f), TextAnchor.UpperLeft);
            UiKit.At(tip.rectTransform, 16f, 438f, 268f, 58f);

            var whole = UiKit.Btn(pf.transform, "ViewWhole", "看整楼", new Color(0.22f, 0.26f, 0.32f, 1f),
                UiTheme.Text, 22, delegate { _previewWhole = true; Redraw(); });
            UiKit.At(whole.GetComponent<RectTransform>(), 16f, 516f, 268f, 58f);

            UpdatePreview(b);
        }

        void PreviewPart(string partId, string tierId, int style)
        {
            _previewWhole = false;
            _previewPart = partId;
            _previewTier = tierId;
            _previewStyle = style;
        }

        void UpdatePreview(GameBootstrap b)
        {
            if (b == null || b.Base == null || b.HomeRepair == null) { ShowPreview("", ""); return; }

            string path = "";
            string caption = "";
            if (_previewWhole)
            {
                bool all = b.HomeRepair.AllStructureDone(b.Base);
                path = b.HomeRepair.BuildingSpritePath(b.Base);
                caption = all
                    ? "整楼外观（修复后整图）\n4 个结构部位都修好了"
                    : "整楼外观（修复前整图）\n门 / 窗 / 墙与地板 / 电灯\n没全修完前都显示这张";
                ShowPreview(path, caption);
                return;
            }

            var part = b.HomeRepair.FindPart(_previewPart);
            string partName = part != null ? part.Name : _previewPart;
            string doneTier = b.HomeRepair.TierOf(b.Base, _previewPart);
            bool active = b.Base.HomeRepairPart == _previewPart;

            if (!string.IsNullOrEmpty(doneTier) && !active)
            {
                path = b.HomeRepair.CurrentSpritePath(b.Base, _previewPart);
                caption = partName + "：已修\n" + b.HomeRepair.TierName(_previewPart, doneTier)
                        + " · " + BuildingRepairSystem.StyleLabel(b.HomeRepair.StyleOf(b.Base, _previewPart)) + " 款";
            }
            else
            {
                string tierId = _previewTier;
                if (b.HomeRepair.FindTier(_previewPart, tierId) == null)
                {
                    tierId = active ? b.Base.HomeRepairTier : "";
                    if (b.HomeRepair.FindTier(_previewPart, tierId) == null && part != null && part.Tiers != null && part.Tiers.Count > 0)
                        tierId = part.Tiers[0].Id;
                }
                int style = active && tierId == b.Base.HomeRepairTier ? b.Base.HomeRepairStyle : _previewStyle;
                if (style < 0 || style >= b.HomeRepair.StyleCount(_previewPart, tierId)) style = 0;
                path = b.HomeRepair.SpritePathOf(_previewPart, tierId, style);
                if (active)
                {
                    int left = (int)System.Math.Ceiling(b.Base.HomeRepairRemaining > 0f ? b.Base.HomeRepairRemaining : 0f);
                    caption = partName + "：修复中\n" + b.HomeRepair.TierName(_previewPart, tierId)
                            + " · " + BuildingRepairSystem.StyleLabel(style) + " 款（剩 " + left + " 秒）";
                }
                else
                {
                    caption = partName + "：预览\n" + b.HomeRepair.TierName(_previewPart, tierId)
                            + " · " + BuildingRepairSystem.StyleLabel(style) + " 款（还没修）";
                }
            }
            ShowPreview(path, caption);
        }

        void ShowPreview(string path, string caption)
        {
            if (_previewCaption != null) _previewCaption.text = caption ?? "";
            if (_previewImage == null) return;

            if (_previewSprite != null)
            {
                Object.Destroy(_previewSprite);
                _previewSprite = null;
            }

            var tex = string.IsNullOrEmpty(path) ? null : Resources.Load<Texture2D>(path);
            if (tex == null)
            {
                _previewImage.sprite = null;
                _previewImage.color = new Color(0.16f, 0.17f, 0.20f, 1f);
                UiKit.At(_previewImage.rectTransform, 20f, 46f, 260f, 230f);
                return;
            }

            _previewSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            _previewImage.sprite = _previewSprite;
            _previewImage.color = Color.white;

            float w = 260f, h = 230f;
            float aspect = (float)tex.width / Mathf.Max(1, tex.height);
            if (aspect >= w / h) h = w / aspect; else w = h * aspect;
            UiKit.At(_previewImage.rectTransform, 20f + (260f - w) * 0.5f, 46f + (230f - h) * 0.5f, w, h);
        }

        // ---------------- 部位与档位行 ----------------

        string PlanLabel(GameBootstrap b, string partId)
        {
            if (b == null || b.HomeRepair == null) return "";
            var part = b.HomeRepair.FindPart(partId);
            if (part == null || part.Tiers == null || part.Tiers.Count == 0) return "";
            string tierId = null;
            _planTier.TryGetValue(partId, out tierId);
            if (b.HomeRepair.FindTier(partId, tierId) == null) tierId = part.Tiers[0].Id;
            int style = 0;
            _planStyle.TryGetValue(partId, out style);
            if (style < 0 || style >= b.HomeRepair.StyleCount(partId, tierId)) style = 0;
            return "全修计划：" + b.HomeRepair.TierName(partId, tierId)
                 + "（" + BuildingRepairSystem.StyleLabel(style) + "款）";
        }

        void DrawPart(Transform content, GameBootstrap b, RepairPartDef part)
        {
            bool active = b.Base.HomeRepairPart == part.Id;
            bool done = b.HomeRepair.IsRepaired(b.Base, part.Id);

            var head = UiKit.Box(content, "PartHead_" + part.Id, new Color(0.13f, 0.15f, 0.18f, 1f));
            var hle = head.gameObject.AddComponent<LayoutElement>();
            hle.minHeight = PartHeadH; hle.preferredHeight = PartHeadH;

            var ht = UiKit.Label(head.transform, "PartName", part.Name, 24,
                done ? UiTheme.Good : UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(ht.rectTransform, 14f, 4f, 210f, 50f);

            string stateText = "当前：" + b.HomeRepair.CurrentLabel(b.Base, part.Id);
            if (BuildingRepairSystem.IsStructural(part.Id)) stateText += "　｜　" + PlanLabel(b, part.Id);
            var hs = UiKit.Label(head.transform, "PartState", stateText, 18,
                active ? UiTheme.Good : (done ? UiTheme.Good : UiTheme.Text), TextAnchor.MiddleLeft);
            UiKit.At(hs.rectTransform, 228f, 4f, RowW - 242f, 50f);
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
            UiKit.At(nt.rectTransform, 16f, 8f, RowW - 220f, 34f);

            string cost = "材料：" + CostText(b, tier);
            var ct = UiKit.Label(row.transform, "Cost", cost + "　·　耗时 " + tier.Seconds.ToString("0") + " 秒",
                18, new Color(0.68f, 0.70f, 0.73f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(ct.rectTransform, 16f, 44f, RowW - 220f, 30f);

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
                        PreviewPart(part.Id, tier.Id, si);
                        Redraw();
                    });
                UiKit.At(sb.GetComponent<RectTransform>(), 16f + si * 76f, 84f, 68f, 50f);
            }

            string tierId = tier.Id;
            if (BuildingRepairSystem.IsStructural(part.Id))
            {
                var plan = UiKit.Btn(row.transform, "Plan_" + part.Id + "_" + tier.Id, "全修选它",
                    new Color(0.20f, 0.25f, 0.34f, 1f), UiTheme.Text, 18, delegate
                    {
                        _planTier[part.Id] = tierId;
                        _planStyle[part.Id] = _picked.ContainsKey(key) ? _picked[key] : 0;
                        PreviewPart(part.Id, tierId, _planStyle[part.Id]);
                        ToastLog.Push("全修时「" + part.Name + "」用：" + tier.Name + " "
                            + BuildingRepairSystem.StyleLabel(_planStyle[part.Id]) + " 款");
                        Redraw();
                    });
                UiKit.At(plan.GetComponent<RectTransform>(), RowW - 384f, 70f, 164f, 64f);
            }

            var btn = UiKit.Btn(row.transform, "Repair_" + part.Id + "_" + tier.Id, "修这档", new Color(0.34f, 0.28f, 0.19f, 1f),
                UiTheme.Text, 24, delegate
                {
                    int si = _picked.ContainsKey(key) ? _picked[key] : 0;
                    PreviewPart(part.Id, tierId, si);
                    string msg = b.RepairHomePart(part.Id, tierId, si);
                    ToastLog.Push(msg);
                    Redraw();
                });
            UiKit.At(btn.GetComponent<RectTransform>(), RowW - 208f, 70f, 194f, 64f);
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
// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：界面总控。管面板开关、分页、滚动位置；具体内容交给各个 View 画。
// 规矩：界面只读 GameBootstrap 的公开状态 + 调它的公开动作，不许直接改数据。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Control;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Sim.Plan;

namespace Game.UI
{
    public class UiRoot : MonoBehaviour
    {
        public bool PanelOpen;
        public int Tab;
        float _gapTimer;
        string _gapText = "";
        int _gapBadge;                   // 0 背包 / 1 合成 / 2 建造 / 3 据点
        public bool ShowEndgame;          // v0.44：撤离准备面板
        public bool ShowHelp;             // v0.62：按键说明（F1）
        public bool ShowInterior;         // v0.63：楼内搜刮面板
        public string SelectedItem = "";  // 背包里点中的物品
        public Vector2 BagScroll;
        public Vector2 ListScroll;
        public Vector2 BuildScroll;   // 建造页的下半区（场上建筑）
        public Vector2 WhBagScroll;   // 仓库页：左栏（背包）
        public Vector2 WhStoreScroll; // 仓库页：右栏（仓库）
        public Vector2 RegionScroll;  // 区域页
        public Vector2 MarketScroll;  // 集市页左栏（店铺）
        public Vector2 StaffScroll;   // 集市页右栏（居民）
        public Vector2 PlanScroll;        // 清单页左栏（缺口）
        public Vector2 PlanDetailScroll;  // 清单页右栏（逐项）
        public Vector2 PeopleScroll;      // 人口页
        public Vector2 FarmScroll;        // 农田页
        public Vector2 WorkshopScroll;    // 车间页
        public Vector2 ExpeditionScroll;  // 外出页
        public Vector2 BulletinScroll;    // 公告板：上半（缺货榜）
        public Vector2 JobScroll;         // 公告板：下半（招工榜）
        public readonly List<string> SquadSelected = new List<string>();   // 采集队选了谁
        public int SquadDays = 1;         // 出去几天
        public string SquadFind = "";     // v32：外出页"我要找"的物品（空 = 看总产出）
        public Vector2 WorkScroll;        // 车间订单面板
        public int WorkFor = -1;          // 正在给第几座车间下单（-1 = 没开）
        public int LearnFor = -1;         // 正在给第几个人选技能（-1 = 没开）

        // 入职考核弹窗状态（空 = 没在考）
        public List<QuizQuestionDef> Quiz = new List<QuizQuestionDef>();
        public string QuizJobId = "";
        public int QuizResident = -1;
        public int QuizIndex;
        public int QuizCorrect;

        static readonly string[] TabNames = { "背包", "合成", "建造", "据点", "AI 工坊", "仓库", "区域", "集市", "公告板", "清单", "人口", "农田", "车间", "外出", "存档" };
        public static readonly Vector2 PanelSize = new Vector2(920f, 620f);

        /// <summary>v0.68：手机外壳（UGUI）算好的正文区域，像素、左上原点。零 = 没有外壳。</summary>
        public static Rect ContentRectPx = Rect.zero;

        void Awake()
        {
            ToastLog.Init();
        }

        void Update()
        {
            if (InputReader.BagDown) PanelOpen = !PanelOpen;
            if (PanelOpen && InputReader.CancelDown) PanelOpen = false;
            if (InputReader.HelpDown) ShowHelp = !ShowHelp;   // v0.62：F1 随时能看键位
        }

        void OnGUI()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null) return;

            HudView.Draw(b);
            ToastLog.Draw();

            if (PanelOpen) DrawPanel(b);

            // v0.62：按键说明盖在最上面（不挡输入，只是看不明白的时候翻一眼）
            if (ShowInterior)
            {
                float iw = 760f, ih = 460f;
                InteriorView.Draw(this, new Rect((Screen.width - iw) * 0.5f, (Screen.height - ih) * 0.5f, iw, ih), b);
            }

            if (ShowHelp)
            {
                float hw = 620f, hh = 470f;
                HelpView.Draw(new Rect((Screen.width - hw) * 0.5f, (Screen.height - hh) * 0.5f, hw, hh));
            }
        }

        void DrawPanel(GameBootstrap b)
        {
            if (MobileShell.Active)
            {
                DrawMobileContent(b);
                return;
            }

            float w = Screen.width;
            float h = Screen.height;

            UiTheme.Fill(new Rect(0f, 0f, w, h), UiTheme.DimBg);

            float pw = PanelSize.x;
            float ph = PanelSize.y;
            Rect panel = new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);

            UiTheme.Fill(panel, UiTheme.Panel);
            UiTheme.Frame(panel, UiTheme.Line);

            // 标题栏
            Rect header = new Rect(panel.x + 16f, panel.y + 10f, panel.width - 32f, 40f);
            UiTheme.Label(new Rect(header.x, header.y, 200f, header.height), "据点终端", 18, UiTheme.Accent);

            // 分页按钮
            // 13 个页签：宽度/间距按数量自适应，右侧给关闭按钮留 70
            float rightPad = 70f;
            float tabSpan = header.width - 62f - rightPad;
            float gap = tabSpan / TabNames.Length;
            float tabW = gap - 4f;
            if (tabW > 62f) tabW = 62f;
            float tx = header.x + 62f;
            for (int i = 0; i < TabNames.Length; i++)
            {
                Rect r = new Rect(tx + i * gap, header.y + 4f, tabW, 32f);
                Color tint = (Tab == i) ? new Color(0.28f, 0.30f, 0.34f) : new Color(0.16f, 0.17f, 0.20f);
                if (UiTheme.Button(r, TabNames[i], tint, 13)) { Tab = i; ListScroll = Vector2.zero; BuildScroll = Vector2.zero; }

                // v0.49：清单页签右上角挂个角标，写着撤离还剩几项没齐
                if (i == 9 && _gapBadge > 0)
                    UiTheme.Label(new Rect(r.xMax - 16f, r.y + 1f, 14f, 14f), _gapBadge.ToString(), 10,
                        UiTheme.Bad, TextAnchor.MiddleCenter);
            }

            // v0.49：还差哪一项、差多少（页脚左侧一行小字，1 秒刷一次，别每帧翻背包）
            _gapTimer += Time.unscaledDeltaTime;
            if (_gapTimer >= 1f)
            {
                _gapTimer = 0f;
                var gst = b.EndgameStatusOf();
                _gapText = b.Ended ? "" : EndgameGap.FooterOf(gst, b.EndgameTrend, b.EndgameAdvice, b.NextGoalTitle(), b.NextGoalHint());
                _gapBadge = b.Ended ? 0 : EndgameGap.BadgeOf(gst);
            }

            // 关闭按钮
            Rect close = new Rect(panel.xMax - 60f, header.y + 4f, 44f, 32f);
            if (UiTheme.Button(close, "×", new Color(0.32f, 0.18f, 0.18f))) PanelOpen = false;

            // 内容区
            Rect content = new Rect(panel.x + 16f, panel.y + 60f, panel.width - 32f, panel.height - 76f);
            UiTheme.Fill(content, new Color(0.08f, 0.09f, 0.10f, 1f));
            UiTheme.Frame(content, UiTheme.Line);

            switch (Tab)
            {
                case 0: BagView.Draw(this, content, b); break;
                case 1: CraftView.Draw(this, content, b); break;
                case 2: BuildView.Draw(this, content, b); break;
                case 3: BaseView.Draw(this, content, b); break;
                case 4: AiView.Draw(this, content, b); break;
                case 5: WarehouseView.Draw(this, content, b); break;
                case 6: RegionView.Draw(this, content, b); break;
                case 7: MarketView.Draw(this, content, b); break;
                case 8: BulletinView.Draw(this, content, b); break;
                case 9: PlanView.Draw(this, content, b); break;
                case 10: PeopleView.Draw(this, content, b); break;
                case 11: FarmView.Draw(this, content, b); break;
                case 12: WorkshopView.Draw(this, content, b); break;
                case 14: SaveTransferView.Draw(this, content, b); break;
                case 13: ExpeditionView.Draw(this, content, b); break;
                default: RegionView.Draw(this, content, b); break;
            }

            // v0.44：撤离（结算优先，其次准备清单）
            Rect inner = new Rect(panel.x + 16f, panel.y + 60f, panel.width - 32f, panel.height - 76f);
            if (b.EndingOpen)
                EndgameView.DrawEnding(this, inner, b);
            else if (b.RoadOpen)
                EndgameView.DrawRoad(this, inner, b);
            else if (b.RoadResult != null && b.RoadResult.TurnedBack)
                EndgameView.DrawRoadBack(this, inner, b);
            else if (ShowEndgame)
                EndgameView.DrawPrepare(this, new Rect(panel.x + 16f, panel.y + 60f, panel.width - 32f, panel.height - 76f), b);

            if (!string.IsNullOrEmpty(_gapText))
                UiTheme.Label(new Rect(panel.x + 16f, panel.yMax - 18f, panel.width - 200f, 16f), _gapText, 11, UiTheme.Bad);
            UiTheme.Label(new Rect(panel.x + 16f, panel.yMax - 18f, panel.width - 32f, 16f),
                "Tab 关闭　ESC 关闭　F1 键位", 12, UiTheme.Dim, TextAnchor.MiddleRight);
        }

        /// <summary>v0.68：手机外壳下的正文。页签、关闭键都由 UGUI 管，这里只画当前页内容。</summary>
        void DrawMobileContent(GameBootstrap b)
        {
            if (MobileShell.PageIsUgui(Tab)) return;   // v0.69：这一页已由 UGUI 画

            Rect area = ContentRectPx;
            if (area.width < 10f || area.height < 10f) return;

            Rect inner = new Rect(area.x + 12f, area.y + 8f, area.width - 24f, area.height - 16f);

            switch (Tab)
            {
                case 0: BagView.Draw(this, inner, b); break;
                case 1: CraftView.Draw(this, inner, b); break;
                case 2: BuildView.Draw(this, inner, b); break;
                case 3: BaseView.Draw(this, inner, b); break;
                case 4: AiView.Draw(this, inner, b); break;
                case 5: WarehouseView.Draw(this, inner, b); break;
                case 6: RegionView.Draw(this, inner, b); break;
                case 7: MarketView.Draw(this, inner, b); break;
                case 8: BulletinView.Draw(this, inner, b); break;
                case 9: PlanView.Draw(this, inner, b); break;
                case 10: PeopleView.Draw(this, inner, b); break;
                case 11: FarmView.Draw(this, inner, b); break;
                case 12: WorkshopView.Draw(this, inner, b); break;
                case 13: ExpeditionView.Draw(this, inner, b); break;
                case 14: SaveTransferView.Draw(this, inner, b); break;
                default: RegionView.Draw(this, inner, b); break;
            }

            if (b.EndingOpen) EndgameView.DrawEnding(this, inner, b);
            else if (b.RoadOpen) EndgameView.DrawRoad(this, inner, b);
            else if (b.RoadResult != null && b.RoadResult.TurnedBack) EndgameView.DrawRoadBack(this, inner, b);
            else if (ShowEndgame) EndgameView.DrawPrepare(this, inner, b);

            if (!string.IsNullOrEmpty(_gapText))
                UiTheme.Label(new Rect(inner.x, inner.yMax - 18f, inner.width, 16f), _gapText, 11, UiTheme.Bad);
        }
    }
}

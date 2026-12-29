// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：区域页。列出所有区域、解锁状态、本区通关条件，点按钮转移。
// 规矩：只读 GameBootstrap 的公开状态 + 调 SwitchRegion，不自己改数据。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;

namespace Game.UI
{
    public static class RegionView
    {
        const float RowH = 110f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            if (b.Regions == null || b.Regions.All.Count == 0)
            {
                UiTheme.Label(new Rect(area.x + 16f, area.y + 16f, area.width - 32f, 20f),
                    "没有区域配置（Resources/Configs/regions.json）", 14, UiTheme.Bad);
                return;
            }

            var cur = b.CurrentRegion;
            Rect head = new Rect(area.x + 14f, area.y + 10f, area.width - 28f, 20f);
            UiTheme.Label(head, "当前区域：" + (cur != null ? cur.Name : "未知"), 14, UiTheme.Accent);
            UiTheme.Label(new Rect(head.x, head.y, head.width, 20f),
                "夜里不能转移", 12, UiTheme.Dim, TextAnchor.MiddleRight);

            Rect scrollArea = new Rect(area.x + 10f, area.y + 38f, area.width - 20f, area.height - 48f);
            var all = b.Regions.All;
            Rect viewRect = new Rect(0f, 0f, scrollArea.width - 20f, all.Count * RowH + 8f);

            root.RegionScroll = GUI.BeginScrollView(scrollArea, root.RegionScroll, viewRect);

            for (int i = 0; i < all.Count; i++)
            {
                Rect row = new Rect(4f, 4f + i * RowH, viewRect.width - 8f, RowH - 8f);
                DrawRow(b, row, all[i]);
            }

            GUI.EndScrollView();
        }

        static void DrawRow(GameBootstrap b, Rect row, RegionDef def)
        {
            bool isCurrent = b.CurrentRegion != null && b.CurrentRegion.Id == def.Id;
            bool cleared = b.IsRegionClearedById(def.Id);
            bool unlocked = b.IsRegionUnlocked(def.Id);

            Color frame = isCurrent ? UiTheme.Accent : (unlocked ? UiTheme.Line : new Color(0.22f, 0.22f, 0.24f));
            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, frame);

            UiTheme.Label(new Rect(row.x + 12f, row.y + 6f, 220f, 22f), def.Name, 15,
                unlocked ? UiTheme.Text : UiTheme.Dim);

            string state;
            Color stateColor;
            if (isCurrent) { state = "● 当前区域"; stateColor = UiTheme.Accent; }
            else if (cleared) { state = "✓ 已稳定"; stateColor = UiTheme.Good; }
            else if (unlocked) { state = "可进入"; stateColor = UiTheme.Dim; }
            else { state = "未解锁"; stateColor = UiTheme.Bad; }
            UiTheme.Label(new Rect(row.x + 200f, row.y + 8f, 140f, 20f), state, 12, stateColor);

            UiTheme.Label(new Rect(row.x + 12f, row.y + 30f, row.width - 200f, 18f), def.Desc, 12, UiTheme.Dim);

            string cond = "通关条件：居民 ≥" + b.Regions.NeedResidents(def, b.NeedResidents)
                        + "　建筑种类 ≥" + b.Regions.NeedBuildingTypes(def, b.NeedBuildingTypes)
                        + "　存粮 ≥" + b.Regions.NeedFoodDays(def, b.NeedFoodDays).ToString("0") + " 天";
            if (!string.IsNullOrEmpty(def.UnlockAfter) && !cleared)
            {
                var prev = b.Regions.DefOf(def.UnlockAfter);
                cond += "　｜　需先稳定：" + (prev != null ? prev.Name : def.UnlockAfter);
            }
            UiTheme.Label(new Rect(row.x + 12f, row.y + 50f, row.width - 140f, 18f), cond, 12,
                unlocked ? UiTheme.Dim : UiTheme.Bad);

            // v19：这一片产什么、缺什么
            UiTheme.Label(new Rect(row.x + 12f, row.y + 70f, row.width - 140f, 18f),
                b.RegionLootHint(def), 12, unlocked ? UiTheme.Accent : UiTheme.Dim);

            // v27：跑商的价目（背多少货、多少钱、路上几天）
            Game.Sim.Region.TravelQuote quote = isCurrent ? null : b.QuoteTravel(def.Id);
            bool canAfford = quote == null || b.Cash >= quote.Fee;
            if (quote != null && unlocked)
            {
                string trip = "跑一趟：运费 " + quote.Fee + " 元（背 " + quote.Weight.ToString("0.#") +
                              " 公斤货），路上 " + quote.Days + " 天，工资和开销照跑";
                UiTheme.Label(new Rect(row.x + 12f, row.y + 88f, row.width - 140f, 16f), trip, 11,
                    canAfford ? UiTheme.Dim : UiTheme.Bad);
            }

            Rect btn = new Rect(row.xMax - 112f, row.y + 24f, 100f, 30f);
            if (isCurrent)
            {
                UiTheme.Label(btn, "所在地", 12, UiTheme.Accent, TextAnchor.MiddleCenter);
            }
            else if (!unlocked)
            {
                UiTheme.Label(btn, "未解锁", 12, UiTheme.Bad, TextAnchor.MiddleCenter);
            }
            else if (UiTheme.Button(btn,
                         canAfford ? "转移过去" : "运费不够",
                         canAfford ? new Color(0.20f, 0.30f, 0.34f) : new Color(0.20f, 0.20f, 0.22f)))
            {
                if (canAfford) b.SwitchRegion(def.Id);
            }
        }
    }
}

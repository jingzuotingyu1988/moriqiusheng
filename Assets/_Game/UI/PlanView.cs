// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：需求清单页（第 9 页签）。左边"总共还要捡什么"，右边每条配方/建筑差多少。
// 规矩：只读，不改任何数据；中文名、材料账都从 GameBootstrap / NeedPlanner 拿。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Sim.Plan;
using Game.Core.Config;

namespace Game.UI
{
    public static class PlanView
    {
        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            DrawTop(area, b);

            DrawGoals(root, new Rect(area.x + 10f, area.y + 96f, area.width - 20f, 66f), b);

            Rect body = new Rect(area.x + 10f, area.y + 168f, area.width - 20f, area.height - 178f);
            float leftW = body.width * 0.40f;

            Rect left = new Rect(body.x, body.y, leftW, body.height);
            Rect right = new Rect(body.x + leftW + 8f, body.y, body.width - leftW - 8f, body.height);

            List<NeedEntry> entries = NeedPlanner.Build(b.RecipeCfg, b.BuildingCfg, b.Bag, b.Warehouse);
            List<GapLine> gaps = NeedPlanner.AggregateGaps(entries);

            DrawGaps(root, left, b, gaps);
            DrawEntries(root, right, b, entries);
        }

        // ---------------- 主线目标（v36） ----------------

        static void DrawGoals(UiRoot root, Rect r, GameBootstrap b)
        {
            List<GoalLine> lines = b.GoalLines();
            UiTheme.Fill(r, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(r, UiTheme.Line);

            int total = lines.Count;
            int done = 0;
            for (int i = 0; i < total; i++) if (lines[i].Done) done++;

            UiTheme.Label(new Rect(r.x + 10f, r.y + 4f, 260f, 18f),
                "主线目标　" + done + "/" + total, 13, UiTheme.Accent);
            // v0.44：右上角"撤离准备"入口（做了 12 条主线就能走）
            var st = b.EndgameStatusOf();
            string btnText = b.Ended ? "已通关（评级 " + (b.Ending != null ? b.Ending.Grade : "?") + "）"
                                     : "撤离准备 " + st.OkCount + "/" + st.Total;
            if (st.Ready && !b.Ended) btnText = "✓ " + btnText + "　可出发";
            if (UiTheme.Button(new Rect(r.xMax - 250f, r.y + 2f, 140f, 22f), btnText,
                               (b.Ended || st.Ready) ? UiTheme.Good : UiTheme.Slot, 12))
                root.ShowEndgame = true;
            UiTheme.Label(new Rect(r.x + 300f, r.y + 4f, r.width - 560f, 18f),
                "做完一条自动跳下一条", 11, UiTheme.Dim, TextAnchor.MiddleRight);

            // 一条一行，最多画 3 行：当前那条 + 后面两条（过去的折叠成 ✓ 计数）
            float y = r.y + 24f;
            int shown = 0;
            for (int i = 0; i < total && shown < 3; i++)
            {
                GoalLine g = lines[i];
                if (g.Done) continue;

                bool isCurrent = !g.Locked;
                string mark = isCurrent ? "→ " : "· ";
                string reward = g.Def.RewardCash > 0 ? "　+ " + g.Def.RewardCash + " 元" : "";   // v40
                string text = mark + g.Def.Title + (g.Need > 1 ? "　" + g.Have + "/" + g.Need : "") + reward +
                              (isCurrent && !string.IsNullOrEmpty(g.Def.Hint) ? "　（" + g.Def.Hint + "）" : "");
                UiTheme.Label(new Rect(r.x + 10f, y, r.width - 20f, 14f), text, 11,
                    isCurrent ? UiTheme.Text : UiTheme.Dim);
                y += 14f;
                shown++;
            }

            if (shown == 0)
                UiTheme.Label(new Rect(r.x + 10f, y, r.width - 20f, 14f), "全部完成——这片地你站住了", 11, UiTheme.Good);
        }

        // ---------------- 顶部：本区通关还差什么 ----------------

        static void DrawTop(Rect area, GameBootstrap b)
        {
            Rect bar = new Rect(area.x + 10f, area.y + 8f, area.width - 20f, 84f);
            UiTheme.Fill(bar, new Color(0.09f, 0.10f, 0.12f, 1f));
            bool cleared = b.IsRegionCleared();
            UiTheme.Frame(bar, cleared ? UiTheme.Good : UiTheme.Line);

            string title = b.CurrentRegion != null ? "本区还差什么 · " + b.CurrentRegion.Name : "本区还差什么";
            UiTheme.Label(new Rect(bar.x + 12f, bar.y + 6f, 300f, 20f), title, 14, UiTheme.Accent);

            UiTheme.Label(new Rect(bar.xMax - 200f, bar.y + 6f, 190f, 20f),
                cleared ? "已达标" : "未达标", 13, cleared ? UiTheme.Good : UiTheme.Bad, TextAnchor.MiddleRight);

            float residents = b.Base.Residents.Count;
            float types = b.Base.DistinctBuildingTypes;
            float food = b.Colony.FoodDaysLeft(b.Base, b.Bag);

            float x = bar.x + 12f;
            float w = (bar.width - 24f) / 3f;
            CondCell(new Rect(x, bar.y + 30f, w - 8f, 30f), "居民", residents, b.RegionNeedResidents);
            CondCell(new Rect(x + w, bar.y + 30f, w - 8f, 30f), "建筑种类", types, b.RegionNeedBuildingTypes);
            CondCell(new Rect(x + w * 2f, bar.y + 30f, w - 8f, 30f), "存粮天数", food, b.RegionNeedFoodDays);

            // 建筑种类还差哪几种，直接点名（不然玩家只知道 3/5，不知道该盖啥）
            string missing = "";
            var defs = b.BuildingCfg.Buildings;
            for (int i = 0; i < defs.Count; i++)
            {
                if (defs[i] == null) continue;
                if (b.Base.CountBuilding(defs[i].Id) > 0) continue;
                if (missing.Length > 0) missing += "、";
                missing += defs[i].Name;
            }

            string tip = missing.Length > 0 ? "还没造：" + missing : "建筑种类已经齐了";
            UiTheme.Label(new Rect(bar.x + 12f, bar.yMax - 24f, bar.width - 24f, 18f), tip, 11,
                missing.Length > 0 ? UiTheme.Dim : UiTheme.Good);
        }

        static void CondCell(Rect r, string label, float now, float need)
        {
            bool ok = need <= 0f || now >= need;
            UiTheme.Label(new Rect(r.x, r.y, 70f, 16f), label, 12, UiTheme.Dim);
            string text = now.ToString("0.#") + " / " + need.ToString("0.#");
            UiTheme.Label(new Rect(r.x + 66f, r.y, r.width - 66f, 16f), text, 12,
                ok ? UiTheme.Good : UiTheme.Bad);
            float v = need > 0f ? now / need : 1f;
            UiTheme.Bar(new Rect(r.x, r.y + 18f, r.width, 6f), v, ok ? UiTheme.Good : UiTheme.Accent);
        }

        // ---------------- 左：总共还要捡什么 ----------------

        static void DrawGaps(UiRoot root, Rect area, GameBootstrap b, List<GapLine> gaps)
        {
            UiTheme.Fill(area, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(area, UiTheme.Line);

            UiTheme.Label(new Rect(area.x + 12f, area.y + 8f, area.width - 24f, 20f),
                "要捡的东西（缺口大的在前）", 13, UiTheme.Accent);

            if (gaps.Count == 0)
            {
                UiTheme.Label(new Rect(area.x + 12f, area.y + 34f, area.width - 24f, 20f),
                    "所有配方和建筑的材料都够了", 12, UiTheme.Good);
                return;
            }

            Rect scroll = new Rect(area.x + 8f, area.y + 32f, area.width - 16f, area.height - 40f);
            root.PlanScroll = GUI.BeginScrollView(scroll, root.PlanScroll,
                new Rect(0f, 0f, scroll.width - 20f, gaps.Count * 28f + 8f));

            float y = 4f;
            for (int i = 0; i < gaps.Count; i++)
            {
                GapLine g = gaps[i];
                Rect row = new Rect(0f, y, scroll.width - 24f, 24f);
                UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
                UiTheme.Frame(row, UiTheme.Line);

                Color icon = UiTheme.CategoryColor(b.CategoryOf(g.ItemId));
                UiTheme.Fill(new Rect(row.x + 6f, row.y + 6f, 12f, 12f), icon);

                UiTheme.Label(new Rect(row.x + 24f, row.y + 3f, 130f, 18f), b.DisplayName(g.ItemId), 12, UiTheme.Text);

                UiTheme.Label(new Rect(row.x + 150f, row.y + 3f, 80f, 18f),
                    "仓 " + b.Warehouse.Count(g.ItemId) + " / 包 " + b.Bag.Count(g.ItemId), 11, UiTheme.Dim);

                UiTheme.Label(new Rect(row.xMax - 90f, row.y + 3f, 84f, 18f),
                    "还差 " + g.Gap, 12, UiTheme.Bad, TextAnchor.MiddleRight);

                y += 28f;
            }

            GUI.EndScrollView();
        }

        // ---------------- 右：每条配方 / 建筑差多少 ----------------

        static void DrawEntries(UiRoot root, Rect area, GameBootstrap b, List<NeedEntry> entries)
        {
            UiTheme.Fill(area, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(area, UiTheme.Line);

            UiTheme.Label(new Rect(area.x + 12f, area.y + 8f, area.width - 24f, 20f),
                "逐项明细（合成 / 建造）", 13, UiTheme.Accent);

            Rect scroll = new Rect(area.x + 8f, area.y + 32f, area.width - 16f, area.height - 40f);

            float contentH = 0f;
            for (int i = 0; i < entries.Count; i++)
                contentH += 24f + entries[i].Lines.Count * 20f + 10f;

            root.PlanDetailScroll = GUI.BeginScrollView(scroll, root.PlanDetailScroll,
                new Rect(0f, 0f, scroll.width - 20f, contentH + 8f));

            float y = 4f;
            for (int i = 0; i < entries.Count; i++)
            {
                NeedEntry e = entries[i];
                float h = 24f + e.Lines.Count * 20f + 10f;

                Rect box = new Rect(0f, y, scroll.width - 24f, h - 6f);
                UiTheme.Fill(box, new Color(0.12f, 0.13f, 0.15f, 1f));
                UiTheme.Frame(box, e.Enough ? new Color(0.24f, 0.34f, 0.26f) : UiTheme.Line);

                string kindName = e.Kind == "build" ? "建造" : "合成";
                UiTheme.Label(new Rect(box.x + 8f, box.y + 3f, 200f, 18f),
                    b.DisplayName(e.Title) + "（" + kindName + "）", 12, UiTheme.Text);

                string state = e.Enough ? ("料够了，能做 " + e.CanMake) : "缺料";
                UiTheme.Label(new Rect(box.xMax - 130f, box.y + 3f, 122f, 18f), state, 11,
                    e.Enough ? UiTheme.Good : UiTheme.Bad, TextAnchor.MiddleRight);

                float ly = box.y + 24f;
                for (int k = 0; k < e.Lines.Count; k++)
                {
                    NeedLine l = e.Lines[k];
                    UiTheme.Label(new Rect(box.x + 16f, ly, 110f, 18f), b.DisplayName(l.ItemId), 11, UiTheme.Dim);

                    string have = l.Have + " / " + l.Need;
                    UiTheme.Label(new Rect(box.x + 128f, ly, 80f, 18f), have, 11,
                        l.Enough ? UiTheme.Good : UiTheme.Text);

                    if (!l.Enough)
                        UiTheme.Label(new Rect(box.x + 208f, ly, 90f, 18f), "差 " + l.Gap, 11, UiTheme.Bad);

                    ly += 20f;
                }

                y += h;
            }

            GUI.EndScrollView();
        }
    }
}

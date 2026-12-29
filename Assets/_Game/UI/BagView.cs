// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：背包页。左边格子网格，右边物品详情。
// 规矩：只读 b.Bag，不许在这里 TryAdd / TryRemove。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;

namespace Game.UI
{
    public static class BagView
    {
        const int Cols = 8;
        const float SlotW = 64f;
        const float SlotH = 64f;
        const float Gap = 8f;
        const float Pad = 12f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            // v31：顶上一条"背包等级 / 手推车"，下面是原来的格子 + 详情
            float headH = HeadHeight(b);
            Rect head = new Rect(area.x + Pad, area.y + Pad, area.width - Pad * 2f, headH);
            DrawHead(b, head);

            float top = head.yMax + Pad;
            float restH = area.yMax - top - Pad;
            float gridW = Cols * SlotW + (Cols - 1) * Gap + Pad * 2f;
            Rect gridArea = new Rect(area.x + Pad, top, gridW, restH);
            Rect detail = new Rect(gridArea.xMax + Pad, top,
                                   area.xMax - gridArea.xMax - Pad * 2f, restH);

            var items = b.SortedBagItems();   // v0.57：按类别排好，不再看字典顺序
            int rows = (items.Count + Cols - 1) / Cols;
            if (rows < 1) rows = 1;

            float contentH = rows * SlotH + (rows - 1) * Gap + Pad * 2f;
            Rect viewRect = new Rect(0f, 0f, gridArea.width - 20f, contentH);

            root.BagScroll = GUI.BeginScrollView(gridArea, root.BagScroll, viewRect);

            for (int i = 0; i < items.Count; i++)
            {
                int col = i % Cols;
                int row = i / Cols;
                Rect slot = new Rect(Pad + col * (SlotW + Gap), Pad + row * (SlotH + Gap), SlotW, SlotH);
                DrawSlot(root, b, slot, items[i].Key, items[i].Value);
            }

            GUI.EndScrollView();

            DrawDetail(root, b, detail);
        }

        static float HeadHeight(GameBootstrap b) { return 84f; }

        /// v31：背包等级 + 手推车。这里只调 GameBootstrap 的公开方法，不自己改数据。
        static void DrawHead(GameBootstrap b, Rect r)
        {
            UiTheme.Fill(r, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(r, UiTheme.Line);

            float y = r.y + 8f;
            float leftW = r.width * 0.52f;

            // 左：现在多大、怎么算出来的
            string cap = b.Bag.MaxWeight.ToString("0");
            UiTheme.Label(new Rect(r.x + 14f, y, leftW, 22f),
                "背包 Lv" + b.BagLevel + "　" + b.Bag.CurrentWeight.ToString("0.0") + "/" + cap + " 公斤　"
                + b.Bag.CurrentVolume.ToString("0") + "/" + b.Bag.MaxVolume.ToString("0") + " 升　"
                + b.Bag.UsedSlots + "/" + b.Bag.MaxSlots + " 格" + (b.CartOut ? "（推着车）" : ""), 14, UiTheme.Text);

            var q = b.BagQuote();
            string detail = "基础 " + b.BaseMaxWeight.ToString("0");
            if (q != null) detail += " + 升级 +" + q.Bonus.ToString("0");
            if (b.CartOut) detail += " + 推车 +" + b.BagGear.CartBonus.ToString("0") + "公斤/+" + b.BagGear.CartVolume.ToString("0") + "升";
            detail += "，书 ×" + b.BagBookMul.ToString("0.00");
            UiTheme.Label(new Rect(r.x + 14f, y + 24f, leftW, 18f), detail, 12, UiTheme.Dim);

            // 左二：下一级要什么
            if (q != null && q.Maxed)
            {
                UiTheme.Label(new Rect(r.x + 14f, y + 46f, leftW, 18f), "已经到顶（Lv" + b.BagGear.MaxLevel + "）", 12, UiTheme.Good);
            }
            else if (q != null)
            {
                string cost = "升 Lv" + q.ToLevel + "（+" + q.Bonus.ToString("0") + " 公斤 / +" + q.BonusVolume.ToString("0")
                              + " 升 / +" + q.BonusSlots + " 格）需：";
                if (q.Cost.Count == 0) cost += "无";
                else
                {
                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < q.Cost.Count; i++)
                    {
                        if (i > 0) sb.Append("　");
                        sb.Append(b.DisplayName(q.Cost[i].Id) + "×" + q.Cost[i].Count);
                    }
                    cost += sb.ToString();
                }
                UiTheme.Label(new Rect(r.x + 14f, y + 46f, leftW, 18f), cost, 12, q.Missing.Count > 0 ? UiTheme.Dim : UiTheme.Text);
            }

            // 右：按钮区
            float bx = r.x + leftW + 10f;
            float bw = r.width - leftW - 24f;
            Rect upBtn = new Rect(bx, y + 2f, bw, 30f);
            bool canUpgrade = q != null && !q.Maxed && q.WorkshopOk && q.Missing.Count == 0;

            bool oldEnabled = GUI.enabled;
            GUI.enabled = canUpgrade;
            if (UiTheme.Button(upBtn, q != null && !q.Maxed ? "升级背包" : "已到顶", UiTheme.Accent, 14))
                b.UpgradeBag();
            GUI.enabled = oldEnabled;

            // 第二行：卡在哪（工作台不够 / 料不够），说人话
            string why = "";
            if (q != null && !q.Maxed)
            {
                if (!q.WorkshopOk) why = "工作台要 Lv" + q.NeedWorkshopLevel + "（现在 Lv" + q.WorkshopLevel + "）";
                else if (q.Missing.Count > 0) why = "料不够：" + q.Missing[0];
            }
            if (!string.IsNullOrEmpty(why))
                UiTheme.Label(new Rect(bx, y + 34f, bw, 18f), why, 12, UiTheme.Bad);

            // 第三行：手推车
            Rect cartBtn = new Rect(bx, y + 50f, bw, 26f);
            if (!b.CartBuilt)
            {
                var cartCost = b.BagGear.CartCost;
                var sb = new System.Text.StringBuilder("造手推车（");
                for (int i = 0; i < cartCost.Count; i++)
                {
                    if (i > 0) sb.Append(" ");
                    sb.Append(b.DisplayName(cartCost[i].Id) + "×" + cartCost[i].Count);
                }
                sb.Append("）");
                if (UiTheme.Button(cartBtn, sb.ToString(), UiTheme.Slot, 12)) b.BuildCart();
            }
            else
            {
                bool old2 = GUI.enabled;
                GUI.enabled = true;
                if (UiTheme.Button(cartBtn, b.CartOut ? "手推车放回家（+12 公斤 / 禁冲刺）" : "推车出门（+12 公斤，跑不动）",
                                   b.CartOut ? UiTheme.Good : UiTheme.Slot, 12))
                    b.ToggleCart();
                GUI.enabled = old2;
            }
        }

        static void DrawSlot(UiRoot root, GameBootstrap b, Rect r, string id, int count)
        {
            bool selected = root.SelectedItem == id;
            string cat = b.CategoryOf(id);

            UiTheme.Fill(r, selected ? new Color(0.26f, 0.24f, 0.16f) : UiTheme.Slot);
            UiTheme.Frame(r, selected ? UiTheme.Accent : UiTheme.Line);

            // 图标：类别色块 + 名字首字
            Rect icon = new Rect(r.x + 10f, r.y + 8f, r.width - 20f, 26f);
            UiTheme.Fill(icon, UiTheme.CategoryColor(cat));
            string name = b.DisplayName(id);
            UiTheme.Label(icon, string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1), 16, Color.white, TextAnchor.MiddleCenter);

            UiTheme.Label(new Rect(r.x + 4f, r.yMax - 22f, r.width - 8f, 18f), "x" + count, 12, UiTheme.Text, TextAnchor.MiddleRight);

            if (GUI.Button(r, "", UiTheme.Blank))
                root.SelectedItem = selected ? "" : id;
        }

        static void DrawDetail(UiRoot root, GameBootstrap b, Rect d)
        {
            UiTheme.Fill(d, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(d, UiTheme.Line);

            UiTheme.Label(new Rect(d.x + 14f, d.y + 10f, d.width - 28f, 22f), "物品详情", 14, UiTheme.Accent);
            UiTheme.Fill(new Rect(d.x + 14f, d.y + 36f, d.width - 28f, 1f), UiTheme.Line);

            if (string.IsNullOrEmpty(root.SelectedItem) || b.Bag.Count(root.SelectedItem) <= 0)
            {
                UiTheme.Label(new Rect(d.x + 14f, d.y + 48f, d.width - 28f, 20f), "点左边的格子查看", 13, UiTheme.Dim);
                return;
            }

            string id = root.SelectedItem;
            string name = b.DisplayName(id);
            string cat = b.CategoryOf(id);
            int count = b.Bag.Count(id);
            float unit = b.WeightOf(id);

            Rect icon = new Rect(d.x + 14f, d.y + 48f, 56f, 56f);
            UiTheme.Fill(icon, UiTheme.CategoryColor(cat));
            UiTheme.Label(icon, string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1), 24, Color.white, TextAnchor.MiddleCenter);

            UiTheme.Label(new Rect(d.x + 82f, d.y + 48f, d.width - 100f, 24f), name, 16, UiTheme.Text);
            UiTheme.Label(new Rect(d.x + 82f, d.y + 74f, d.width - 100f, 20f), "类别：" + CatName(cat), 13, UiTheme.Dim);

            float y = d.y + 124f;
            Line(d, ref y, "数量", "x" + count);
            Line(d, ref y, "单件重量", unit.ToString("0.0") + " 公斤");
            Line(d, ref y, "合计重量", (unit * count).ToString("0.0") + " 公斤");

            // 用途提示：能用来做什么
            y += 6f;
            string use = UsageHint(b, id);
            if (!string.IsNullOrEmpty(use))
            {
                UiTheme.Label(new Rect(d.x + 14f, y, d.width - 28f, 20f), "用途", 13, UiTheme.Accent);
                UiTheme.Label(new Rect(d.x + 14f, y + 20f, d.width - 28f, 44f), use, 12, UiTheme.Dim);
                y += 68f;
            }

            // v39：能吃能喝能包扎的，这里直接 "用一件"
            if (b.CanUseItem(id))
            {
                Rect btn = new Rect(d.x + 14f, y, d.width - 28f, 34f);
                if (UiTheme.Button(btn, "用一件（" + name + "）", UiTheme.Accent, 14))
                {
                    string msg = b.UseItem(id);
                    Game.Core.Events.EventBus.Publish(new Game.Core.Events.ToastEvent(msg));
                }
                y += 40f;
            }

            // v0.57：丢东西——腾地方用，丢在脚边能捡回来
            if (y + 34f < d.yMax - 8f)
            {
                if (UiTheme.Button(new Rect(d.x + 14f, y, (d.width - 36f) * 0.5f, 32f), "丢 1 个", UiTheme.Slot, 13))
                {
                    string dm;
                    b.DropFromBag(id, 1, out dm);
                    Game.Core.Events.EventBus.Publish(new Game.Core.Events.ToastEvent(dm));
                }
                if (UiTheme.Button(new Rect(d.x + 22f + (d.width - 36f) * 0.5f, y, (d.width - 36f) * 0.5f, 32f), "全丢（x" + count + "）", UiTheme.Slot, 13))
                {
                    string dm;
                    b.DropFromBag(id, count, out dm);
                    Game.Core.Events.EventBus.Publish(new Game.Core.Events.ToastEvent(dm));
                }
            }
        }

        static void Line(Rect d, ref float y, string k, string v)
        {
            UiTheme.Label(new Rect(d.x + 14f, y, d.width * 0.5f, 18f), k, 13, UiTheme.Dim);
            UiTheme.Label(new Rect(d.x + d.width * 0.5f, y, d.width * 0.5f - 14f, 18f), v, 13, UiTheme.Text, TextAnchor.MiddleRight);
            y += 20f;
        }

        static string CatName(string cat)
        {
            switch (cat)
            {
                case "material": return "材料";
                case "part": return "半成品";
                case "seed": return "种子";
                case "consume": return "消耗品";
                case "tool": return "工具";
                case "book": return "书籍残页";
                default: return "其他";
            }
        }

        /// 这件东西能用来造什么 / 建什么，让玩家一眼看懂垃圾的价值
        static string UsageHint(GameBootstrap b, string id)
        {
            var sb = new System.Text.StringBuilder();

            var recipes = b.Crafting.AllRecipes;
            for (int i = 0; i < recipes.Count; i++)
                if (Uses(recipes[i].Cost, id)) sb.Append("合成「" + recipes[i].Name + "」　");

            var builds = b.Building.AllBuildings;
            for (int i = 0; i < builds.Count; i++)
                if (Uses(builds[i].Cost, id)) sb.Append("建造「" + builds[i].Name + "」　");

            if (b.CategoryOf(id) == "book") sb.Append("集齐 3 页自动拼成整本");
            if (b.CategoryOf(id) == "part" && sb.Length == 0) sb.Append("半成品，主要用来造成品");
            return sb.ToString();
        }

        static bool Uses(List<Game.Core.Config.CostEntry> cost, string id)
        {
            if (cost == null) return false;
            for (int i = 0; i < cost.Count; i++)
                if (cost[i].Id == id) return true;
            return false;
        }
    }
}

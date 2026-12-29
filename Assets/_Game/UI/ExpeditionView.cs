// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：外出页。选人 + 选车 + 选天数 + 选地点派采集队，看在外面的队伍，随时召回。
// 规矩：能不能派由 ExpeditionSystem 判，界面只做选择；选中的名单临时存在 UiRoot 上。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Sim.Expedition;

namespace Game.UI
{
    public static class ExpeditionView
    {
        const float ChipH = 28f;
        const float ChipW = 116f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            var squads = b.Squads;

            Rect head = new Rect(area.x + 14f, area.y + 10f, area.width - 28f, 20f);
            UiTheme.Label(head, "外出　采集队 " + squads.Count + " 支在外面", 14, UiTheme.Accent);
            UiTheme.Label(new Rect(head.x, head.y, head.width, 20f),
                "仓库口粮 " + b.Colony.FoodDaysLeft(b.Base, b.Warehouse).ToString("0.0") + " 天", 12, UiTheme.Dim, TextAnchor.MiddleRight);

            string tip = squads.Count == 0
                ? "选人 → 选车 → 选天数 → 点地点【出发】。这趟最多带回多少由车定，装不下的丢野外。"
                : "在外面的人不产岗位的东西；每人每天吃 2 份口粮，碰怪当天空手；车每天烧油，没油就动不了。";
            UiTheme.Label(new Rect(area.x + 14f, area.y + 32f, area.width - 28f, 18f), tip, 12, UiTheme.Dim);

            float y = area.y + 56f;

            // ---------- 在外面的队伍 ----------
            if (squads.Count > 0)
            {
                for (int i = 0; i < squads.Count; i++)
                {
                    Rect row = new Rect(area.x + 14f, y, area.width - 28f, 34f);
                    UiTheme.Fill(row, new Color(0.13f, 0.15f, 0.13f, 1f));
                    UiTheme.Frame(row, UiTheme.Accent);
                    UiTheme.Label(new Rect(row.x + 10f, row.y + 7f, row.width - 130f, 20f),
                        b.SquadText(squads[i]), 13, UiTheme.Text);
                    if (UiTheme.Button(new Rect(row.xMax - 90f, row.y + 4f, 80f, 26f), "召回", new Color(0.32f, 0.22f, 0.22f)))
                        b.RecallSquad(i);
                    y += 38f;
                }
                y += 4f;
            }

            // ---------- 选人 ----------
            UiTheme.Label(new Rect(area.x + 14f, y, 200f, 18f),
                "选人（最多 " + b.Expedition.MaxMembers + "）", 12, UiTheme.Accent);
            y += 22f;

            var residents = b.Base != null ? b.Base.Residents : new List<Game.Data.Runtime.Resident>();
            if (residents.Count == 0)
            {
                UiTheme.Label(new Rect(area.x + 14f, y, area.width - 28f, 18f), "据点还没人，先收编一个", 12, UiTheme.Bad);
                y += 24f;
            }
            else
            {
                for (int i = 0; i < residents.Count; i++)
                {
                    int col = i % 6;
                    int rowi = i / 6;
                    Rect chip = new Rect(area.x + 14f + col * (ChipW + 8f), y + rowi * (ChipH + 6f), ChipW, ChipH);
                    string name = residents[i].Name;
                    bool away = b.IsAway(name);
                    bool picked = root.SquadSelected.Contains(name);

                    Color tint = away ? new Color(0.14f, 0.14f, 0.16f)
                              : picked ? new Color(0.24f, 0.34f, 0.28f)
                              : new Color(0.18f, 0.19f, 0.22f);

                    string label = name + (away ? "（在外）" : picked ? " ✓" : "");
                    if (UiTheme.Button(chip, label, tint, 12) && !away)
                    {
                        if (picked) root.SquadSelected.Remove(name);
                        else if (root.SquadSelected.Count < b.Expedition.MaxMembers) root.SquadSelected.Add(name);
                        else ToastLog.Push("一队最多 " + b.Expedition.MaxMembers + " 人");
                    }
                }
                int rows = (residents.Count + 5) / 6;
                y += rows * (ChipH + 6f) + 4f;
            }

            // ---------- 天数 ----------
            UiTheme.Label(new Rect(area.x + 14f, y, 90f, 18f), "出去几天", 12, UiTheme.Accent);
            for (int d = 1; d <= b.Expedition.MaxDays; d++)
            {
                Rect btn = new Rect(area.x + 100f + (d - 1) * 66f, y - 3f, 58f, 24f);
                Color tint = root.SquadDays == d ? new Color(0.24f, 0.32f, 0.40f) : new Color(0.18f, 0.19f, 0.22f);
                if (UiTheme.Button(btn, d + " 天", tint, 12)) root.SquadDays = d;
            }
            UiTheme.Label(new Rect(area.x + 320f, y, area.width - 340f, 18f),
                "已选 " + root.SquadSelected.Count + " 人", 12, UiTheme.Dim, TextAnchor.MiddleRight);
            y += 28f;

            // ---------- 车（v33）----------
            UiTheme.Label(new Rect(area.x + 14f, y, 60f, 18f), "用什么车", 12, UiTheme.Accent);
            var vqs = b.VehicleQuotes();
            float vx = area.x + 78f;
            for (int i = 0; i < vqs.Count; i++)
            {
                var q = vqs[i];
                bool on = b.SquadVehicle == q.Id;
                float bw = q.Id == "" ? 96f : 132f;
                Rect btn = new Rect(vx, y - 3f, bw, 24f);
                string label = q.Owned
                    ? (q.Id == "" ? q.Name + " " + q.Carry.ToString("0") + "/人"
                                  : q.Name + " " + q.Carry.ToString("0") + "kg")
                    : q.Name + "（未造）";
                Color tint = on ? new Color(0.24f, 0.34f, 0.28f)
                           : q.Owned ? new Color(0.18f, 0.19f, 0.22f)
                           : new Color(0.18f, 0.16f, 0.16f);
                if (UiTheme.Button(btn, label, tint, 11))
                {
                    if (q.Owned) b.SquadVehicle = q.Id;
                    else b.BuildVehicle(q.Id);
                }
                vx += bw + 6f;
            }
            y += 26f;

            // 选中那辆车的细节（油耗 / 遇怪加成 / 造价或缺口）
            VehicleBuildQuote cur = null;
            for (int i = 0; i < vqs.Count; i++) if (vqs[i].Id == b.SquadVehicle) cur = vqs[i];
            if (cur == null && vqs.Count > 0) cur = vqs[0];
            if (cur != null)
            {
                string detail = cur.Id == ""
                    ? "步行：每人 5 公斤 / 8 升，不用油，遇怪概率照旧"
                    : cur.Name + "：一趟 " + cur.Carry.ToString("0") + " 公斤 / " + cur.Volume.ToString("0") + " 升" +
                      (cur.FuelPerDay > 0 ? " · 每天烧 " + cur.FuelPerDay + " 份燃料" : " · 不用油") +
                      (cur.RiskBonus > 0f ? " · 遇怪 +" + (cur.RiskBonus * 100f).ToString("0") + "%" : "");
                if (!cur.Owned)
                {
                    detail += "　｜　未造：需工作台 Lv" + cur.NeedWorkshopLevel +
                              (cur.Missing.Count > 0 ? "，料不够 " + string.Join("、", cur.Missing.ToArray()) : "，材料齐了，点车名就造");
                }
                else
                {
                    detail += "　｜　" + b.VehicleKmText(cur.Id);
                }
                UiTheme.Label(new Rect(area.x + 14f, y - 2f, area.width - 28f, 16f), detail, 11,
                    cur.Owned ? UiTheme.Dim : UiTheme.Bad);
                y += 20f;

                // v0.60：到报废线了，给两条出口——别只是"不许派"就卡死
                if (cur.Owned && cur.Id != "" && b.SalvageOpen(cur.Id))
                {
                    UiTheme.Label(new Rect(area.x + 14f, y - 2f, area.width - 28f, 16f),
                        "这车到报废线了：" + b.SalvageText(cur.Id), 11, UiTheme.Bad);
                    y += 18f;

                    int cash = b.SalvageCashOf(cur.Id);
                    if (UiTheme.Button(new Rect(area.x + 14f, y - 2f, 132f, 22f), "卖二手 " + cash + " 元",
                            new Color(0.26f, 0.22f, 0.18f), 11))
                        ToastLog.Push(b.SalvageSellOut(cur.Id));

                    var parts = b.SalvagePartsOf(cur.Id);
                    string pLabel = "拆件回料";
                    if (parts.Count > 0) pLabel = "拆件 " + b.DisplayName(parts[0].Id) + "×" + parts[0].Count;
                    if (UiTheme.Button(new Rect(area.x + 152f, y - 2f, 132f, 22f), pLabel,
                            new Color(0.20f, 0.24f, 0.28f), 11))
                        ToastLog.Push(b.SalvageStripOut(cur.Id));
                    y += 26f;
                }
            }

            // ---------- 修车铺（v34）：要钱要料要排期，修完才回来 ----
            string jobText = b.VehicleService != null ? b.VehicleService.ServiceJobText : "";
            if (!string.IsNullOrEmpty(jobText))
            {
                UiTheme.Label(new Rect(area.x + 14f, y, area.width - 28f, 18f), "修车铺：" + jobText, 12, UiTheme.Bad);
                y += 22f;
            }
            else if (cur != null && cur.Owned && cur.Id != "")
            {
                var quotes = b.ServiceQuotes(cur.Id);
                float sx = area.x + 14f;
                for (int i = 0; i < quotes.Count; i++)
                {
                    ServiceQuote q = quotes[i];
                    bool ok = q.ShopOk && q.EnoughMoney && q.Missing.Count == 0 && !q.Fresh;
                    var wear = b.VehicleService != null ? b.VehicleService.WearOf(cur.Id, q.WearId) : null;
                    string label = q.TierName + " " + q.Days + "天 " + q.Money + "元" +
                                   (wear != null ? (wear.Due ? "（到期！）" : "（剩 " + wear.LeftKm.ToString("0") + "km）") : "");
                    Rect btn = new Rect(sx, y - 2f, 176f, 24f);
                    if (UiTheme.Button(btn, label, ok ? new Color(0.20f, 0.30f, 0.26f) : new Color(0.20f, 0.18f, 0.18f), 11))
                    {
                        if (ok) b.SendVehicleToService(cur.Id, q.WearId);
                        else if (!q.ShopOk) ToastLog.Push("要先把修车铺建起来（" + q.TierName + " 需 Lv" + q.NeedShopLevel + "）");
                        else if (!q.EnoughMoney) ToastLog.Push("工时费不够：要 " + q.Money + " 元");
                        else ToastLog.Push("料不够：" + string.Join("、", q.Missing.ToArray()));
                    }
                    sx += 182f;
                }
                if (quotes.Count > 0) UiTheme.Label(new Rect(sx + 4f, y - 2f, 80f, 18f), "修车铺 Lv" +
                    b.VehicleService.ShopLevel(b.Base), 11, UiTheme.Dim);
                y += 26f;
            }
            y += 6f;

            // ---------- 地点 ----------
            var spots = b.RegionSpots();
            if (spots.Count == 0)
            {
                UiTheme.Label(new Rect(area.x + 14f, y, area.width - 28f, 18f), "这片区域没有可派的搜刮点", 12, UiTheme.Bad);
                return;
            }

            // ---------- v32：我要找 XX（点产出预览 + 排序）----------
            var findIds = b.RegionLootItemIds();
            if (findIds.Count > 0)
            {
                UiTheme.Label(new Rect(area.x + 14f, y, 70f, 18f), "我要找", 12, UiTheme.Accent);

                float bx = area.x + 78f;
                Rect allBtn = new Rect(bx, y - 3f, 56f, 24f);
                if (UiTheme.Button(allBtn, "不限", string.IsNullOrEmpty(root.SquadFind) ? new Color(0.24f, 0.32f, 0.40f) : new Color(0.18f, 0.19f, 0.22f), 12))
                    root.SquadFind = "";

                int showN = findIds.Count < 8 ? findIds.Count : 8;
                for (int i = 0; i < showN; i++)
                {
                    string id = findIds[i];
                    Rect btn = new Rect(bx + 62f + i * 74f, y - 3f, 70f, 24f);
                    bool on = root.SquadFind == id;
                    if (UiTheme.Button(btn, b.DisplayName(id), on ? new Color(0.24f, 0.34f, 0.28f) : new Color(0.18f, 0.19f, 0.22f), 12))
                        root.SquadFind = on ? "" : id;
                }
                y += 28f;
            }

            Rect scrollArea = new Rect(area.x + 10f, y, area.width - 20f, area.yMax - y - 6f);
            if (scrollArea.height < 60f) return;

            // 排序：选了"我要找"就按那件东西的期望件数排，否则按总件数排
            var sorted = new List<LootSpot>(spots);
            sorted.Sort((a, c) =>
            {
                float va = string.IsNullOrEmpty(root.SquadFind) ? b.SpotTotal(a.Id) : b.SpotItemPerRoll(a.Id, root.SquadFind);
                float vc = string.IsNullOrEmpty(root.SquadFind) ? b.SpotTotal(c.Id) : b.SpotItemPerRoll(c.Id, root.SquadFind);
                if (Mathf.Abs(va - vc) < 0.0001f) return string.CompareOrdinal(a.Id, c.Id);
                return vc.CompareTo(va);
            });

            Rect viewRect = new Rect(0f, 0f, scrollArea.width - 20f, sorted.Count * 52f + 8f);
            root.ExpeditionScroll = GUI.BeginScrollView(scrollArea, root.ExpeditionScroll, viewRect);

            for (int i = 0; i < sorted.Count; i++)
            {
                LootSpot spot = sorted[i];
                Rect row = new Rect(4f, 4f + i * 52f, viewRect.width - 8f, 46f);
                UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
                UiTheme.Frame(row, UiTheme.Line);

                // 选了我找的东西：这件东西最多的那行给个绿边
                bool best = i == 0 && !string.IsNullOrEmpty(root.SquadFind) && b.SpotItemPerRoll(spot.Id, root.SquadFind) > 0f;
                if (best) UiTheme.Frame(row, UiTheme.Good);

                string total = b.SpotTotal(spot.Id).ToString("0.0");
                UiTheme.Label(new Rect(row.x + 10f, row.y + 6f, 220f, 20f),
                    spot.Name + "　平均每次 " + total + " 件", 13, best ? UiTheme.Good : UiTheme.Text);

                // 选了我找的东西就把它顶到最前面显示
                string detail;
                if (!string.IsNullOrEmpty(root.SquadFind))
                {
                    float mine = b.SpotItemPerRoll(spot.Id, root.SquadFind);
                    detail = b.DisplayName(root.SquadFind) + " 约 " + mine.ToString("0.0") + " 件/次　" + b.SpotTopText(spot.Id, 2);
                }
                else detail = b.SpotTopText(spot.Id, 3);

                UiTheme.Label(new Rect(row.x + 10f, row.y + 25f, row.width - 140f, 16f), detail, 11,
                    !string.IsNullOrEmpty(root.SquadFind) && b.SpotItemPerRoll(spot.Id, root.SquadFind) <= 0f ? UiTheme.Dim : UiTheme.Dim);

                float tripKm = b.SquadTripKm(spot.Id, root.SquadDays);
                if (tripKm > 0f)
                    UiTheme.Label(new Rect(row.xMax - 168f, row.y + 26f, 56f, 16f), tripKm.ToString("0") + "km", 10, UiTheme.Dim);
                bool can = root.SquadSelected.Count > 0;
                if (UiTheme.Button(new Rect(row.xMax - 110f, row.y + 8f, 100f, 30f), can ? "出发" : "先选人",
                        can ? new Color(0.20f, 0.32f, 0.26f) : new Color(0.18f, 0.18f, 0.20f)))
                {
                    if (can)
                    {
                        var names = new List<string>(root.SquadSelected);
                        if (b.SendSquad(spot.Id, names, root.SquadDays))
                            root.SquadSelected.Clear();
                    }
                }
            }

            GUI.EndScrollView();
        }
    }
}

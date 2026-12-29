// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.71 UGUI 外出页）
// 职责：手机版外出——选人（大号名字块）、选天数、选车、按地点出发，回来能召回。
// 规矩：能不能派由 ExpeditionSystem 判；选中名单存在 UiRoot 上，本页只管点。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Sim.Expedition;
using Game.UI.Ugui;

namespace Game.UI
{
    public class ExpeditionPage : MobilePage
    {
        const float HeadH = 92f;
        const float ChipH = 120f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.Squads.Count).Append('|').Append(_root != null ? _root.SquadDays : 0).Append('|')
              .Append(_b.SquadVehicle).Append('|').Append(_root != null ? _root.SquadFind : "").Append('|')
              .Append(_b.Base.Residents.Count).Append('|')
              .Append(_b.Colony.FoodDaysLeft(_b.Base, _b.Warehouse).ToString("0.0")).Append('|');
            if (_root != null)
                for (int i = 0; i < _root.SquadSelected.Count; i++) sb.Append(_root.SquadSelected[i]).Append(',');
            for (int i = 0; i < _b.Base.Residents.Count; i++) sb.Append(_b.Base.Residents[i].Job).Append(',');
            for (int i = 0; i < _b.Squads.Count; i++) sb.Append(_b.Squads[i].SpotId).Append(_b.Squads[i].DaysLeft).Append(';');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            DrawHead();

            var frame = UiKit.Box(_body, "Body", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, 12f, HeadH, W - 24f, H - HeadH - 12f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 12f, 8f, W - 48f, H - HeadH - 28f);

            Line(content, _b.Squads.Count == 0
                ? "选人 → 选天数 → 选车 → 点地点【出发】。一趟最多带回多少由车定。"
                : "在外面的人不产岗位的东西；每人每天吃 2 份口粮，碰怪当天空手；车每天烧油。", 20, UiTheme.Dim, 34f);

            DrawSquads(content);
            DrawMembers(content);
            DrawDays(content);
            DrawVehicles(content);
            DrawFind(content);
            DrawSpots(content);
        }

        void DrawHead()
        {
            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var t = Txt(bar.transform, "外出　采集队 " + _b.Squads.Count + " 支在外面", 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 12f, W * 0.55f, 40f);

            var f = Txt(bar.transform, "仓库口粮 " + _b.Colony.FoodDaysLeft(_b.Base, _b.Warehouse).ToString("0.0") + " 天",
                22, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.At(f.rectTransform, W * 0.55f, 12f, W * 0.45f - 30f, 40f);
        }

        void Line(RectTransform parent, string text, int size, Color color, float h)
        {
            var t = Txt(parent, text, size, color);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.minHeight = h; le.preferredHeight = h;
        }

        // ---------------- 在外面的队伍 ----------------

        void DrawSquads(RectTransform parent)
        {
            if (_b.Squads.Count == 0) return;
            Line(parent, "在外面的队伍", 24, UiTheme.Accent, 40f);

            for (int i = 0; i < _b.Squads.Count; i++)
            {
                int idx = i;
                var row = UiKit.Node("Sq" + i, parent);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 144f; le.preferredHeight = 144f;

                var t = Txt(row, _b.SquadText(_b.Squads[i]), 22, UiTheme.Text);
                UiKit.At(t.rectTransform, 8f, 8f, W - 272f, 120f);

                var btn = Btn(row, "召回", new Color(0.34f, 0.22f, 0.22f, 1f), delegate
                {
                    _b.RecallSquad(idx);
                    MarkDirty();
                }, 24);
                UiKit.At(btn.GetComponent<RectTransform>(), W - 250f, 6f, 208f, 120f);
            }
        }

        // ---------------- 选人 ----------------

        void DrawMembers(RectTransform parent)
        {
            var residents = _b.Base != null ? _b.Base.Residents : new List<Game.Data.Runtime.Resident>();
            Line(parent, "选人（最多 " + _b.Expedition.MaxMembers + "，已选 " + (_root != null ? _root.SquadSelected.Count : 0) + "）",
                24, UiTheme.Accent, 40f);

            if (residents.Count == 0)
            {
                Line(parent, "据点还没人，先去据点页收编一个", 22, UiTheme.Bad, 40f);
                return;
            }

            const int perRow = 6;
            int rows = (residents.Count + perRow - 1) / perRow;
            for (int r = 0; r < rows; r++)
            {
                var row = UiKit.Node("MemRow" + r, parent);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = ChipH + 10f; le.preferredHeight = ChipH + 10f;

                for (int c = 0; c < perRow; c++)
                {
                    int i = r * perRow + c;
                    if (i >= residents.Count) break;

                    int ri = i;
                    string name = residents[i].Name;
                    bool away = _b.IsAway(name);
                    bool picked = _root != null && _root.SquadSelected.Contains(name);

                    Color tint = away ? new Color(0.14f, 0.14f, 0.16f, 1f)
                               : picked ? new Color(0.24f, 0.36f, 0.28f, 1f)
                               : new Color(0.18f, 0.19f, 0.24f, 1f);

                    string label = name + (away ? "\n（在外）" : picked ? " ✓" : "");
                    var btn = Btn(row, label, tint, delegate
                    {
                        if (_b.IsAway(name)) { ToastLog.Push(name + " 还在外面"); return; }
                        if (picked) _root.SquadSelected.Remove(name);
                        else if (_root.SquadSelected.Count >= _b.Expedition.MaxMembers)
                        { ToastLog.Push("一队最多 " + _b.Expedition.MaxMembers + " 人"); return; }
                        else _root.SquadSelected.Add(name);
                        MarkDirty();
                    }, 22);

                    float bw = (W - 48f - 5f * 8f) / perRow;
                    UiKit.At(btn.GetComponent<RectTransform>(), c * (bw + 8f), 4f, bw, ChipH);
                }
            }
        }

        // ---------------- 天数 ----------------

        void DrawDays(RectTransform parent)
        {
            var row = UiKit.Node("DaysRow", parent);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = ChipH + 14f; le.preferredHeight = ChipH + 14f;

            var t = Txt(row, "出去几天", 24, UiTheme.Accent);
            UiKit.At(t.rectTransform, 4f, 30f, 160f, 40f);

            for (int d = 1; d <= _b.Expedition.MaxDays; d++)
            {
                int days = d;
                bool on = _root != null && _root.SquadDays == d;
                var btn = Btn(row, d + " 天", on ? new Color(0.24f, 0.34f, 0.44f, 1f) : new Color(0.18f, 0.19f, 0.24f, 1f),
                    delegate
                    {
                        if (_root == null) return;
                        _root.SquadDays = days;
                        MarkDirty();
                    }, 24);
                UiKit.At(btn.GetComponent<RectTransform>(), 170f + (d - 1) * 132f, 4f, 124f, ChipH);
            }
        }

        // ---------------- 车 ----------------

        void DrawVehicles(RectTransform parent)
        {
            var vqs = _b.VehicleQuotes();
            Line(parent, "用什么车", 24, UiTheme.Accent, 40f);

            var row = UiKit.Node("VehRow", parent);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = ChipH + 14f; le.preferredHeight = ChipH + 14f;

            float bx = 0f;
            for (int i = 0; i < vqs.Count; i++)
            {
                var q = vqs[i];
                bool on = _b.SquadVehicle == q.Id;
                float bw = q.Id == "" ? 170f : 240f;

                string label = q.Owned
                    ? (q.Id == "" ? q.Name + "\n" + q.Carry.ToString("0") + "kg/人" : q.Name + "\n" + q.Carry.ToString("0") + "kg")
                    : q.Name + "\n（未造，点了就建）";

                Color tint = on ? new Color(0.24f, 0.36f, 0.28f, 1f)
                           : q.Owned ? new Color(0.18f, 0.19f, 0.24f, 1f)
                           : new Color(0.20f, 0.16f, 0.16f, 1f);

                var btn = Btn(row, label, tint, delegate
                {
                    if (q.Owned) { _b.SquadVehicle = q.Id; MarkDirty(); }
                    else { _b.BuildVehicle(q.Id); MarkDirty(); }
                }, 22);
                UiKit.At(btn.GetComponent<RectTransform>(), bx, 4f, bw, ChipH);
                bx += bw + 10f;
            }

            // 细节
            VehicleBuildQuote cur = null;
            for (int i = 0; i < vqs.Count; i++) if (vqs[i].Id == _b.SquadVehicle) cur = vqs[i];
            if (cur == null && vqs.Count > 0) cur = vqs[0];
            if (cur == null) return;

            string detail = cur.Id == ""
                ? "步行：每人 5 公斤 / 8 升，不用油"
                : cur.Name + "：一趟 " + cur.Carry.ToString("0") + " 公斤 / " + cur.Volume.ToString("0") + " 升"
                  + (cur.FuelPerDay > 0 ? " · 每天烧 " + cur.FuelPerDay + " 份燃料" : " · 不用油")
                  + (cur.RiskBonus > 0f ? " · 遇怪 +" + (cur.RiskBonus * 100f).ToString("0") + "%" : "");
            if (!cur.Owned)
                detail += "　｜　未造：需工作台 Lv" + cur.NeedWorkshopLevel
                        + (cur.Missing.Count > 0 ? "，料不够 " + string.Join("、", cur.Missing.ToArray()) : "，材料齐了，点车名就造");
            else
                detail += "　｜　" + _b.VehicleKmText(cur.Id);
            Line(parent, detail, 20, cur.Owned ? UiTheme.Dim : UiTheme.Bad, 34f);

            // 报废：给两条出口
            if (cur.Owned && cur.Id != "" && _b.SalvageOpen(cur.Id))
            {
                Line(parent, "到报废线了：" + _b.SalvageText(cur.Id), 20, UiTheme.Bad, 34f);

                var row2 = UiKit.Node("SalvageRow", parent);
                var le2 = row2.gameObject.AddComponent<LayoutElement>();
                le2.minHeight = 136f; le2.preferredHeight = 136f;

                var sell = Btn(row2, "卖二手 " + _b.SalvageCashOf(cur.Id) + " 元", new Color(0.30f, 0.24f, 0.18f, 1f),
                    delegate { ToastLog.Push(_b.SalvageSellOut(cur.Id)); MarkDirty(); }, 24);
                UiKit.At(sell.GetComponent<RectTransform>(), 0f, 4f, 300f, 120f);

                var parts = _b.SalvagePartsOf(cur.Id);
                string pLabel = "拆件回料";
                if (parts.Count > 0) pLabel = "拆件 " + _b.DisplayName(parts[0].Id) + "×" + parts[0].Count;
                var strip = Btn(row2, pLabel, new Color(0.22f, 0.26f, 0.32f, 1f),
                    delegate { ToastLog.Push(_b.SalvageStripOut(cur.Id)); MarkDirty(); }, 24);
                UiKit.At(strip.GetComponent<RectTransform>(), 316f, 4f, 300f, 120f);
            }

            // 修车铺
            string jobText = _b.VehicleService != null ? _b.VehicleService.ServiceJobText : "";
            if (!string.IsNullOrEmpty(jobText))
            {
                Line(parent, "修车铺：" + jobText, 20, UiTheme.Bad, 34f);
                return;
            }
            if (!cur.Owned || cur.Id == "") return;

            var quotes = _b.ServiceQuotes(cur.Id);
            if (quotes.Count == 0) return;

            var row3 = UiKit.Node("ServiceRow", parent);
            var le3 = row3.gameObject.AddComponent<LayoutElement>();
            le3.minHeight = ChipH + 14f; le3.preferredHeight = ChipH + 14f;

            float sx = 0f;
            for (int i = 0; i < quotes.Count; i++)
            {
                ServiceQuote q = quotes[i];
                bool ok = q.ShopOk && q.EnoughMoney && q.Missing.Count == 0 && !q.Fresh;
                var wear = _b.VehicleService != null ? _b.VehicleService.WearOf(cur.Id, q.WearId) : null;
                string label = q.TierName + "\n" + q.Days + "天 " + q.Money + "元"
                             + (wear != null ? (wear.Due ? "（到期！）" : "（剩 " + wear.LeftKm.ToString("0") + "km）") : "");

                var btn = Btn(row3, label, ok ? new Color(0.22f, 0.34f, 0.28f, 1f) : new Color(0.22f, 0.18f, 0.18f, 1f),
                    delegate
                    {
                        if (ok) { _b.SendVehicleToService(cur.Id, q.WearId); MarkDirty(); }
                        else if (!q.ShopOk) ToastLog.Push("要先把修车铺建起来（" + q.TierName + " 需 Lv" + q.NeedShopLevel + "）");
                        else if (!q.EnoughMoney) ToastLog.Push("工时费不够：要 " + q.Money + " 元");
                        else ToastLog.Push("料不够：" + string.Join("、", q.Missing.ToArray()));
                    }, 20);
                UiKit.At(btn.GetComponent<RectTransform>(), sx, 4f, 300f, ChipH);
                sx += 310f;
            }
        }

        // ---------------- 我要找 ----------------

        void DrawFind(RectTransform parent)
        {
            var ids = _b.RegionLootItemIds();
            if (ids.Count == 0) return;

            var row = UiKit.Node("FindRow", parent);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 100f; le.preferredHeight = 100f;

            var t = Txt(row, "我要找", 22, UiTheme.Accent);
            UiKit.At(t.rectTransform, 4f, 32f, 100f, 36f);

            string cur = _root != null ? _root.SquadFind : "";
            var all = Btn(row, "不限", string.IsNullOrEmpty(cur) ? new Color(0.24f, 0.34f, 0.42f, 1f) : new Color(0.18f, 0.19f, 0.24f, 1f),
                delegate { if (_root != null) { _root.SquadFind = ""; MarkDirty(); } }, 20);
            UiKit.At(all.GetComponent<RectTransform>(), 104f, 4f, 120f, 104f);

            int show = ids.Count < 6 ? ids.Count : 6;
            for (int i = 0; i < show; i++)
            {
                string id = ids[i];
                bool on = cur == id;
                var btn = Btn(row, _b.DisplayName(id), on ? new Color(0.24f, 0.36f, 0.28f, 1f) : new Color(0.18f, 0.19f, 0.24f, 1f),
                    delegate
                    {
                        if (_root == null) return;
                        _root.SquadFind = (_root.SquadFind == id) ? "" : id;
                        MarkDirty();
                    }, 20);
                UiKit.At(btn.GetComponent<RectTransform>(), 234f + i * 158f, 4f, 150f, 104f);
            }
        }

        // ---------------- 地点 ----------------

        void DrawSpots(RectTransform parent)
        {
            var spots = _b.RegionSpots();
            if (spots.Count == 0)
            {
                Line(parent, "这片区域没有可派的搜刮点", 22, UiTheme.Bad, 40f);
                return;
            }

            string find = _root != null ? _root.SquadFind : "";
            var sorted = new List<LootSpot>(spots);
            sorted.Sort((a, c) =>
            {
                float va = string.IsNullOrEmpty(find) ? _b.SpotTotal(a.Id) : _b.SpotItemPerRoll(a.Id, find);
                float vc = string.IsNullOrEmpty(find) ? _b.SpotTotal(c.Id) : _b.SpotItemPerRoll(c.Id, find);
                if (Mathf.Abs(va - vc) < 0.0001f) return string.CompareOrdinal(a.Id, c.Id);
                return vc.CompareTo(va);
            });

            Line(parent, "去哪儿（点【出发】派队）", 24, UiTheme.Accent, 40f);

            bool hasMember = _root != null && _root.SquadSelected.Count > 0;

            for (int i = 0; i < sorted.Count; i++)
            {
                var spot = sorted[i];
                var row = UiKit.Node("Spot" + i, parent);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 184f; le.preferredHeight = 184f;

                bool best = i == 0 && !string.IsNullOrEmpty(find) && _b.SpotItemPerRoll(spot.Id, find) > 0f;

                var name = Txt(row, spot.Name + "　平均每次 " + _b.SpotTotal(spot.Id).ToString("0.0") + " 件", 24,
                    best ? UiTheme.Good : UiTheme.Text);
                UiKit.At(name.rectTransform, 10f, 8f, W - 320f, 34f);

                string detail;
                if (!string.IsNullOrEmpty(find))
                    detail = _b.DisplayName(find) + " 约 " + _b.SpotItemPerRoll(spot.Id, find).ToString("0.0") + " 件/次　" + _b.SpotTopText(spot.Id, 2);
                else
                    detail = _b.SpotTopText(spot.Id, 3);

                var d = Txt(row, detail, 20, UiTheme.Dim);
                UiKit.At(d.rectTransform, 10f, 46f, W - 320f, 60f);

                float tripKm = _b.SquadTripKm(spot.Id, _root != null ? _root.SquadDays : 1);
                if (tripKm > 0f)
                {
                    var km = Txt(row, "来回 " + tripKm.ToString("0") + " km", 20, UiTheme.Dim);
                    UiKit.At(km.rectTransform, 10f, 110f, 300f, 30f);
                }

                string spotId = spot.Id;
                var go = Btn(row, hasMember ? "出发" : "先选人",
                    hasMember ? new Color(0.22f, 0.34f, 0.26f, 1f) : new Color(0.18f, 0.18f, 0.20f, 1f),
                    delegate
                    {
                        if (_root == null) return;
                        if (_root.SquadSelected.Count == 0) { ToastLog.Push("先选人"); return; }
                        var names = new List<string>(_root.SquadSelected);
                        if (_b.SendSquad(spotId, names, _root.SquadDays)) _root.SquadSelected.Clear();
                        MarkDirty();
                    }, 26);
                UiKit.At(go.GetComponent<RectTransform>(), W - 300f, 26f, 268f, 120f);
            }
        }
    }
}

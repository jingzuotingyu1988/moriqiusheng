// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.72 UGUI 区域页）
// 职责：区域列表——哪个区能进、通关还差什么、跑一趟多少运费，一个大键转移。
// 规矩：只读 b.Regions 与 b 的公开判断，转移只调 b.SwitchRegion。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.UI.Ugui;

namespace Game.UI
{
    public class RegionPage : MobilePage
    {
        const float HeadH = 88f;
        const float RowH = 240f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.CurrentRegion != null ? _b.CurrentRegion.Id : "").Append('|').Append(_b.Cash).Append('|');
            var all = _b.Regions != null ? _b.Regions.All : null;
            if (all == null) return "none";
            for (int i = 0; i < all.Count; i++)
                sb.Append(all[i].Id).Append(_b.IsRegionUnlocked(all[i].Id) ? '1' : '0')
                  .Append(_b.IsRegionClearedById(all[i].Id) ? '1' : '0').Append(',');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var t = Txt(bar.transform, "当前区域：" + (_b.CurrentRegion != null ? _b.CurrentRegion.Name : "未知"), 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 12f, W * 0.55f, 40f);

            var tip = Txt(bar.transform, "夜里不能转移", 22, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.At(tip.rectTransform, W * 0.55f, 12f, W * 0.45f - 30f, 40f);

            if (_b.Regions == null || _b.Regions.All.Count == 0)
            {
                var e = Txt(_body, "没有区域配置（Resources/Configs/regions.json）", 24, UiTheme.Bad);
                UiKit.At(e.rectTransform, 24f, HeadH + 10f, W - 48f, 40f);
                return;
            }

            var frame = UiKit.Box(_body, "ListFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, 12f, HeadH, W - 24f, H - HeadH - 12f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 8f, W - 44f, H - HeadH - 28f);

            var all = _b.Regions.All;
            for (int i = 0; i < all.Count; i++) DrawRow(content, all[i]);
        }

        void DrawRow(RectTransform parent, RegionDef def)
        {
            bool isCurrent = _b.CurrentRegion != null && _b.CurrentRegion.Id == def.Id;
            bool cleared = _b.IsRegionClearedById(def.Id);
            bool unlocked = _b.IsRegionUnlocked(def.Id);

            var row = UiKit.Box(parent, "R_" + def.Id, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = W - 44f;

            var name = Txt(row.transform, def.Name + (isCurrent ? "　● 当前区域" : cleared ? "　✓ 已稳定" : unlocked ? "" : "　未解锁"),
                26, isCurrent ? UiTheme.Accent : (unlocked ? UiTheme.Text : UiTheme.Dim));
            UiKit.At(name.rectTransform, 16f, 12f, w - 320f, 38f);

            var desc = Txt(row.transform, def.Desc, 22, UiTheme.Dim);
            UiKit.At(desc.rectTransform, 16f, 52f, w - 320f, 34f);

            string cond = "通关：居民 ≥" + _b.Regions.NeedResidents(def, _b.NeedResidents)
                        + "　建筑 ≥" + _b.Regions.NeedBuildingTypes(def, _b.NeedBuildingTypes)
                        + " 类　存粮 ≥" + _b.Regions.NeedFoodDays(def, _b.NeedFoodDays).ToString("0") + " 天";
            if (!string.IsNullOrEmpty(def.UnlockAfter) && !cleared)
            {
                var prev = _b.Regions.DefOf(def.UnlockAfter);
                cond += "　｜　先稳定：" + (prev != null ? prev.Name : def.UnlockAfter);
            }
            var c = Txt(row.transform, cond, 22, unlocked ? UiTheme.Dim : UiTheme.Bad);
            UiKit.At(c.rectTransform, 16f, 88f, w - 320f, 34f);

            var loot = Txt(row.transform, _b.RegionLootHint(def), 22, unlocked ? UiTheme.Accent : UiTheme.Dim);
            UiKit.At(loot.rectTransform, 16f, 122f, w - 320f, 34f);

            Game.Sim.Region.TravelQuote quote = isCurrent ? null : _b.QuoteTravel(def.Id);
            bool canAfford = quote == null || _b.Cash >= quote.Fee;
            if (quote != null && unlocked)
            {
                var q = Txt(row.transform, "跑一趟：运费 " + quote.Fee + " 元（背 " + quote.Weight.ToString("0.#")
                    + " 公斤货），路上 " + quote.Days + " 天，工资照发", 22, canAfford ? UiTheme.Dim : UiTheme.Bad);
                UiKit.At(q.rectTransform, 16f, 156f, w - 320f, 34f);
            }

            if (isCurrent || !unlocked)
            {
                var lab = Txt(row.transform, isCurrent ? "所在地" : "未解锁", 24,
                    isCurrent ? UiTheme.Accent : UiTheme.Bad, TextAnchor.MiddleCenter);
                UiKit.At(lab.rectTransform, w - 280f, 60f, 264f, 120f);
            }
            else
            {
                string id = def.Id;
                var btn = Btn(row.transform, canAfford ? "转移过去" : "运费不够",
                    canAfford ? new Color(0.22f, 0.32f, 0.36f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                    delegate
                    {
                        if (!canAfford) { ToastLog.Push("运费不够：" + quote.Fee + " 元"); return; }
                        _b.SwitchRegion(id);
                        MarkDirty();
                    }, 28);
                UiKit.At(btn.GetComponent<RectTransform>(), w - 280f, 60f, 264f, 120f);
            }
        }
    }
}

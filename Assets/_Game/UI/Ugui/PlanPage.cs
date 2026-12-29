// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.72 UGUI 清单页）
// 职责：上面"本区还差什么"，中间主线目标，下面左"要捡什么"右"逐项明细"。
// 规矩：只读；材料账全部来自 NeedPlanner，界面不自己算。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Sim.Plan;
using Game.UI.Ugui;

namespace Game.UI
{
    public class PlanPage : MobilePage
    {
        const float TopH = 172f;
        const float GoalH = 158f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.Base.Residents.Count).Append('|').Append(_b.Base.DistinctBuildingTypes).Append('|')
              .Append(_b.Colony.FoodDaysLeft(_b.Base, _b.Bag).ToString("0.0")).Append('|')
              .Append(_b.Cash).Append('|').Append(_b.Ended ? 1 : 0).Append('|');
            var goals = _b.GoalLines();
            for (int i = 0; i < goals.Count; i++) sb.Append(goals[i].Done ? '1' : '0').Append(goals[i].Have).Append(',');
            var entries = NeedPlanner.Build(_b.RecipeCfg, _b.BuildingCfg, _b.Bag, _b.Warehouse);
            sb.Append('|');
            for (int i = 0; i < entries.Count; i++) sb.Append(entries[i].Enough ? '1' : '0').Append(',');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            DrawTop();
            DrawGoals();

            float bodyY = TopH + GoalH + 12f;
            float bodyH = H - bodyY - 12f;
            if (bodyH < 100f) return;

            float leftW = (W - 36f) * 0.40f;

            List<NeedEntry> entries = NeedPlanner.Build(_b.RecipeCfg, _b.BuildingCfg, _b.Bag, _b.Warehouse);
            List<GapLine> gaps = NeedPlanner.AggregateGaps(entries);

            DrawGaps(12f, bodyY, leftW, bodyH, gaps);
            DrawEntries(12f + leftW + 12f, bodyY, W - 24f - leftW - 12f, bodyH, entries);
        }

        void DrawTop()
        {
            var bar = UiKit.Box(_body, "Top", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, TopH - 16f);

            bool cleared = _b.IsRegionCleared();
            var t = Txt(bar.transform, _b.CurrentRegion != null ? "本区还差什么 · " + _b.CurrentRegion.Name : "本区还差什么",
                28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 8f, W * 0.6f, 40f);

            var st = Txt(bar.transform, cleared ? "已达标" : "未达标", 26, cleared ? UiTheme.Good : UiTheme.Bad, TextAnchor.MiddleRight);
            UiKit.At(st.rectTransform, W * 0.6f, 8f, W * 0.4f - 40f, 40f);

            float cw = (W - 60f) / 3f;
            CondCell(bar.transform, 18f, 52f, cw - 10f, "居民", _b.Base.Residents.Count, _b.RegionNeedResidents);
            CondCell(bar.transform, 18f + cw, 52f, cw - 10f, "建筑种类", _b.Base.DistinctBuildingTypes, _b.RegionNeedBuildingTypes);
            CondCell(bar.transform, 18f + cw * 2f, 52f, cw - 10f, "存粮天数", _b.Colony.FoodDaysLeft(_b.Base, _b.Bag), _b.RegionNeedFoodDays);

            string missing = "";
            var defs = _b.BuildingCfg.Buildings;
            for (int i = 0; i < defs.Count; i++)
            {
                if (defs[i] == null) continue;
                if (_b.Base.CountBuilding(defs[i].Id) > 0) continue;
                if (missing.Length > 0) missing += "、";
                missing += defs[i].Name;
            }
            var tip = Txt(bar.transform, missing.Length > 0 ? "还没造：" + missing : "建筑种类已经齐了",
                22, missing.Length > 0 ? UiTheme.Dim : UiTheme.Good);
            UiKit.At(tip.rectTransform, 18f, 118f, W - 60f, 36f);
        }

        void CondCell(Transform parent, float x, float y, float w, string label, float now, float need)
        {
            bool ok = need <= 0f || now >= need;

            var l = Txt(parent, label, 22, UiTheme.Dim);
            UiKit.At(l.rectTransform, x, y, w * 0.5f, 32f);

            var v = Txt(parent, now.ToString("0.#") + " / " + need.ToString("0.#"), 22, ok ? UiTheme.Good : UiTheme.Bad, TextAnchor.MiddleRight);
            UiKit.At(v.rectTransform, x + w * 0.45f, y, w * 0.55f, 32f);

            float ratio = need > 0f ? now / need : 1f;
            var fill = UiKit.Bar(parent, "Bar_" + label, UiKit.ColBarBack, ok ? UiTheme.Good : UiTheme.Accent);
            UiKit.At(fill.parent as RectTransform, x, y + 36f, w, 10f);
            UiKit.SetBar(fill, ratio);
        }

        void DrawGoals()
        {
            var r = UiKit.Box(_body, "Goals", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(r.rectTransform, 12f, TopH, W - 24f, GoalH - 12f);

            List<GoalLine> lines = _b.GoalLines();
            int total = lines.Count;
            int done = 0;
            for (int i = 0; i < total; i++) if (lines[i].Done) done++;

            var t = Txt(r.transform, "主线目标　" + done + "/" + total, 26, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 8f, W * 0.4f, 40f);

            var st = _b.EndgameStatusOf();
            string btnText = _b.Ended ? "已通关（" + (_b.Ending != null ? _b.Ending.Grade : "?") + "）"
                                      : "撤离准备 " + st.OkCount + "/" + st.Total;
            if (st.Ready && !_b.Ended) btnText = "✓ " + btnText;

            var btn = Btn(r.transform, btnText, (_b.Ended || st.Ready) ? new Color(0.22f, 0.34f, 0.26f, 1f) : new Color(0.22f, 0.24f, 0.30f, 1f),
                delegate { _root.ShowEndgame = true; }, 24);
            UiKit.At(btn.GetComponent<RectTransform>(), W - 24f - 328f, 8f, 308f, 112f);

            float y = 108f;
            int shown = 0;
            for (int i = 0; i < total && shown < 2; i++)
            {
                GoalLine g = lines[i];
                if (g.Done) continue;
                bool isCurrent = !g.Locked;
                string reward = g.Def.RewardCash > 0 ? "　+ " + g.Def.RewardCash + " 元" : "";
                string text = (isCurrent ? "→ " : "· ") + g.Def.Title
                            + (g.Need > 1 ? "　" + g.Have + "/" + g.Need : "") + reward
                            + (isCurrent && !string.IsNullOrEmpty(g.Def.Hint) ? "　（" + g.Def.Hint + "）" : "");
                var lab = Txt(r.transform, text, 22, isCurrent ? UiTheme.Text : UiTheme.Dim);
                UiKit.At(lab.rectTransform, 18f, y, W - 60f, 34f);
                y += 34f;
                shown++;
            }
            if (shown == 0)
            {
                var lab = Txt(r.transform, "全部完成——这片地你站住了", 22, UiTheme.Good);
                UiKit.At(lab.rectTransform, 18f, 112f, W - 60f, 34f);
            }
        }

        void DrawGaps(float x, float y, float w, float h, List<GapLine> gaps)
        {
            var frame = UiKit.Box(_body, "Gaps", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var t = Txt(frame.transform, "要捡的东西（缺口大的在前）", 24, UiTheme.Accent);
            UiKit.At(t.rectTransform, 14f, 8f, w - 28f, 40f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 52f, w - 20f, h - 62f);

            if (gaps.Count == 0)
            {
                var e = Txt(content, "所有配方和建筑的材料都够了", 22, UiTheme.Good);
                var le0 = e.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 60f; le0.preferredHeight = 60f;
                return;
            }

            for (int i = 0; i < gaps.Count; i++)
            {
                GapLine g = gaps[i];
                var row = UiKit.Box(content, "G_" + g.ItemId, new Color(0.12f, 0.13f, 0.15f, 1f));
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 120f; le.preferredHeight = 120f;

                float rw = w - 40f;
                var icon = UiKit.Box(row.transform, "Ico", UiTheme.CategoryColor(_b.CategoryOf(g.ItemId)));
                UiKit.At(icon.rectTransform, 12f, 34f, 44f, 44f);

                var n = Txt(row.transform, _b.DisplayName(g.ItemId), 24, UiTheme.Text);
                UiKit.At(n.rectTransform, 66f, 10f, rw - 80f, 38f);

                var c = Txt(row.transform, "仓 " + _b.Warehouse.Count(g.ItemId) + "　包 " + _b.Bag.Count(g.ItemId), 22, UiTheme.Dim);
                UiKit.At(c.rectTransform, 66f, 52f, rw - 80f, 34f);

                var gap = Txt(row.transform, "还差 " + g.Gap, 24, UiTheme.Bad);
                UiKit.At(gap.rectTransform, 66f, 88f, rw - 80f, 30f);
            }
        }

        void DrawEntries(float x, float y, float w, float h, List<NeedEntry> entries)
        {
            var frame = UiKit.Box(_body, "Entries", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var t = Txt(frame.transform, "逐项明细（合成 / 建造）", 24, UiTheme.Accent);
            UiKit.At(t.rectTransform, 14f, 8f, w - 28f, 40f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 52f, w - 20f, h - 62f);

            if (entries.Count == 0)
            {
                var e = Txt(content, "没有要算的东西", 22, UiTheme.Dim);
                var le0 = e.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 60f; le0.preferredHeight = 60f;
                return;
            }

            float rowW = w - 40f;
            for (int i = 0; i < entries.Count; i++)
            {
                NeedEntry e = entries[i];
                float boxH = 124f + e.Lines.Count * 40f;

                var box = UiKit.Box(content, "E" + i, new Color(0.12f, 0.13f, 0.15f, 1f));
                var le = box.gameObject.AddComponent<LayoutElement>();
                le.minHeight = boxH; le.preferredHeight = boxH;

                string kind = e.Kind == "build" ? "建造" : "合成";
                var title = Txt(box.transform, _b.DisplayName(e.Title) + "（" + kind + "）", 24, UiTheme.Text);
                UiKit.At(title.rectTransform, 14f, 8f, rowW - 260f, 38f);

                var state = Txt(box.transform, e.Enough ? "料够了，能做 " + e.CanMake : "缺料", 22,
                    e.Enough ? UiTheme.Good : UiTheme.Bad, TextAnchor.MiddleRight);
                UiKit.At(state.rectTransform, rowW - 280f, 8f, 270f, 38f);

                float ly = 54f;
                for (int k = 0; k < e.Lines.Count; k++)
                {
                    NeedLine l = e.Lines[k];
                    var item = Txt(box.transform, _b.DisplayName(l.ItemId), 22, UiTheme.Dim);
                    UiKit.At(item.rectTransform, 24f, ly, 240f, 34f);

                    var have = Txt(box.transform, l.Have + " / " + l.Need, 22, l.Enough ? UiTheme.Good : UiTheme.Text);
                    UiKit.At(have.rectTransform, 272f, ly, 200f, 34f);

                    if (!l.Enough)
                    {
                        var d = Txt(box.transform, "差 " + l.Gap, 22, UiTheme.Bad);
                        UiKit.At(d.rectTransform, 480f, ly, 180f, 34f);
                    }
                    ly += 40f;
                }
            }
        }
    }
}

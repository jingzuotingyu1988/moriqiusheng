// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.72 UGUI 农田页）
// 职责：每块地一行，熟了给「收获」、空了给「播种」、还在长给「等着」。
// 规矩：状态由 FarmSystem 算，界面只显示；播种/收获走 GameBootstrap 的入口。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Data.Runtime;
using Game.UI.Ugui;

namespace Game.UI
{
    public class FarmPage : MobilePage
    {
        const float HeadH = 132f;
        const float RowH = 176f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var plots = _b.FarmPlots();
            var sb = new System.Text.StringBuilder();
            sb.Append(plots.Count).Append('|').Append(_b.SeedCount()).Append('|').Append(_b.FarmerCount()).Append('|');
            for (int i = 0; i < plots.Count; i++)
            {
                sb.Append(_b.Farm.IsEmpty(plots[i]) ? 'e' : 'f')
                  .Append(_b.Farm.IsRipe(plots[i], _b.Clock.Day) ? 'r' : '-')
                  .Append(plots[i].Level).Append(',');
            }
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            List<BuildingInstance> plots = _b.FarmPlots();

            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var t = Txt(bar.transform, "农田　共 " + plots.Count + " 块", 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 10f, W * 0.5f, 40f);

            var k = Txt(bar.transform, "菜种 " + _b.SeedCount() + " 包　农民 " + _b.FarmerCount() + " 人",
                24, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.At(k.rectTransform, W * 0.5f, 10f, W * 0.5f - 30f, 40f);

            string tip;
            Color tipColor;
            if (plots.Count == 0)
            {
                tip = "还没有田。去「建造」页造一块农田（木构件 2 + 铁件 1），造好就能种。";
                tipColor = UiTheme.Dim;
            }
            else if (_b.FarmerCount() == 0)
            {
                tip = "没农民：得你自己点播种/收获。想自动照看就去「人口」页把某人改成农民。";
                tipColor = UiTheme.Bad;
            }
            else
            {
                tip = "农民每块地每天照看一件：先收熟的，再给空地播种（每播一块花 1 包菜种）。";
                tipColor = UiTheme.Dim;
            }
            var tipT = Txt(bar.transform, tip, 22, tipColor);
            UiKit.At(tipT.rectTransform, 18f, 56f, W - 60f, 56f);

            if (plots.Count == 0) return;

            var frame = UiKit.Box(_body, "ListFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, 12f, HeadH, W - 24f, H - HeadH - 12f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 8f, W - 44f, H - HeadH - 28f);

            for (int i = 0; i < plots.Count; i++) DrawRow(content, plots[i]);
        }

        void DrawRow(RectTransform parent, BuildingInstance plot)
        {
            bool empty = _b.Farm.IsEmpty(plot);
            bool ripe = _b.Farm.IsRipe(plot, _b.Clock.Day);

            var row = UiKit.Box(parent, "Plot", new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = W - 44f;

            var icon = UiKit.Box(row.transform, "Icon", empty ? new Color(0.24f, 0.22f, 0.18f, 1f) : new Color(0.24f, 0.40f, 0.26f, 1f));
            UiKit.At(icon.rectTransform, 14f, 24f, 120f, 120f);
            var ch = Txt(icon.transform, empty ? "空" : "菜", 44, Color.white, TextAnchor.MiddleCenter);
            UiKit.Stretch(ch.rectTransform);

            var n = Txt(row.transform, "农田　Lv" + plot.Level + "（每季 " + _b.Farm.YieldOf(plot) + " 颗）", 26, UiTheme.Text);
            UiKit.At(n.rectTransform, 140f, 20f, w - 460f, 38f);

            var s = Txt(row.transform, _b.FarmPlotText(plot), 22, ripe ? UiTheme.Good : UiTheme.Dim);
            UiKit.At(s.rectTransform, 140f, 62f, w - 460f, 80f);

            if (ripe)
            {
                var btn = Btn(row.transform, "收获", new Color(0.22f, 0.38f, 0.26f, 1f), delegate
                {
                    int got = _b.HarvestPlot(plot);
                    ToastLog.Push(got > 0
                        ? "收了 " + _b.DisplayName(_b.Farm.CropItemId) + " " + got + " 颗（进仓库）"
                        : "仓库塞不下了，先腾地方");
                    MarkDirty();
                }, 28);
                UiKit.At(btn.GetComponent<RectTransform>(), w - 280f, 26f, 264f, 120f);
            }
            else if (empty)
            {
                var btn = Btn(row.transform, "播种", new Color(0.22f, 0.32f, 0.36f, 1f), delegate
                {
                    if (_b.SowPlot(plot)) ToastLog.Push("播下了，要等 " + _b.Farm.GrowthDays + " 天");
                    else ToastLog.Push("没菜种了（去搜刮居民楼/超市仓库，或集市看看）");
                    MarkDirty();
                }, 28);
                UiKit.At(btn.GetComponent<RectTransform>(), w - 280f, 26f, 264f, 120f);
            }
            else
            {
                var lab = Txt(row.transform, "等着", 26, UiTheme.Dim, TextAnchor.MiddleCenter);
                UiKit.At(lab.rectTransform, w - 280f, 26f, 264f, 120f);
            }
        }
    }
}

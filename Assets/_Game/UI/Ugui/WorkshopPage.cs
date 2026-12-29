// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.72 UGUI 车间页）
// 职责：每座车间一行（订单进度、工位），三个大键：选订单 / 做一件 / 结单；选订单是弹层。
// 规矩：工位与产能由 WorkshopSystem 算，界面只显示；下单走 b.SetWorkOrder。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.UI.Ugui;

namespace Game.UI
{
    public class WorkshopPage : MobilePage
    {
        const float HeadH = 132f;
        const float RowH = 224f;
        const int OrderCount = 10;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_root != null ? _root.WorkFor : -1).Append('|').Append(_b.WorkshopWorkerCount()).Append('|');
            var shops = _b.Workshops();
            for (int i = 0; i < shops.Count; i++)
                sb.Append(shops[i].Level).Append(shops[i].WorkRecipe).Append(shops[i].WorkLeft).Append(',');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            List<Game.Data.Runtime.BuildingInstance> shops = _b.Workshops();

            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var t = Txt(bar.transform, "车间　共 " + shops.Count + " 座", 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 10f, W * 0.5f, 40f);

            var k = Txt(bar.transform, "车间工 " + _b.WorkshopWorkerCount() + " 人", 24, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.At(k.rectTransform, W * 0.5f, 10f, W * 0.5f - 30f, 40f);

            string tip;
            Color tipColor;
            if (shops.Count == 0)
            {
                tip = "还没有车间。去「建造」页造一座（木构件 3 + 铁件 2），造好才能下单。";
                tipColor = UiTheme.Dim;
            }
            else if (_b.WorkshopWorkerCount() == 0)
            {
                tip = "没车间工：只能自己点【做一件】。想自动干就去「人口」页把人改成车间工（日薪 4）。";
                tipColor = UiTheme.Bad;
            }
            else
            {
                tip = "一个人一天做一件；一座车间能塞几个人看等级（Lv1 一人、Lv3 三人），料从仓库扣，成品进仓库。";
                tipColor = UiTheme.Dim;
            }
            var tipT = Txt(bar.transform, tip, 22, tipColor);
            UiKit.At(tipT.rectTransform, 18f, 56f, W - 60f, 56f);

            if (shops.Count == 0) return;

            var frame = UiKit.Box(_body, "ListFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, 12f, HeadH, W - 24f, H - HeadH - 12f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 8f, W - 44f, H - HeadH - 28f);

            for (int i = 0; i < shops.Count; i++) DrawRow(content, shops[i], i);

            if (_root != null && _root.WorkFor >= 0 && _root.WorkFor < shops.Count)
                DrawOrderPanel(shops[_root.WorkFor]);
            else if (_root != null) _root.WorkFor = -1;
        }

        void DrawRow(RectTransform parent, Game.Data.Runtime.BuildingInstance shop, int index)
        {
            bool hasOrder = !string.IsNullOrEmpty(shop.WorkRecipe) && shop.WorkLeft > 0;

            var row = UiKit.Box(parent, "W" + index, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = W - 44f;

            var icon = UiKit.Box(row.transform, "Icon", hasOrder ? new Color(0.26f, 0.34f, 0.44f, 1f) : new Color(0.20f, 0.21f, 0.24f, 1f));
            UiKit.At(icon.rectTransform, 14f, 30f, 120f, 120f);
            var ch = Txt(icon.transform, "厂", 44, Color.white, TextAnchor.MiddleCenter);
            UiKit.Stretch(ch.rectTransform);

            var n = Txt(row.transform, "车间　Lv" + shop.Level + "（工位 " + _b.Workshop.Slots(shop) + "）", 28, UiTheme.Text);
            UiKit.At(n.rectTransform, 142f, 16f, w - 520f, 40f);

            var s = Txt(row.transform, _b.WorkshopText(shop), 22, hasOrder ? UiTheme.Good : UiTheme.Dim);
            UiKit.At(s.rectTransform, 142f, 58f, w - 520f, 80f);

            var note = Txt(row.transform, "料在仓库，成品也进仓库", 20, UiTheme.Dim);
            UiKit.At(note.rectTransform, 142f, 148f, w - 520f, 34f);

            int idx = index;
            var pick = Btn(row.transform, "选订单", new Color(0.22f, 0.28f, 0.36f, 1f),
                delegate { _root.WorkFor = idx; MarkDirty(); }, 24);
            UiKit.At(pick.GetComponent<RectTransform>(), w - 348f, 16f, 330f, 92f);

            var make = Btn(row.transform, "做一件", hasOrder ? new Color(0.22f, 0.36f, 0.26f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (!_b.WorkshopMakeNow(shop)) ToastLog.Push("料不够或没订单，做不了");
                    MarkDirty();
                }, 24);
            UiKit.At(make.GetComponent<RectTransform>(), w - 348f, 116f, 160f, 92f);

            var cancel = Btn(row.transform, "结单", hasOrder ? new Color(0.34f, 0.24f, 0.24f, 1f) : new Color(0.18f, 0.18f, 0.20f, 1f),
                delegate
                {
                    _b.CancelWorkOrder(shop);
                    ToastLog.Push("单子撤了");
                    MarkDirty();
                }, 24);
            UiKit.At(cancel.GetComponent<RectTransform>(), w - 178f, 116f, 160f, 92f);
        }

        // ---------------- 选订单弹层 ----------------

        void DrawOrderPanel(Game.Data.Runtime.BuildingInstance shop)
        {
            var dim = UiKit.Box(_body, "Dim", new Color(0f, 0f, 0f, 0.72f));
            dim.raycastTarget = true;
            UiKit.Stretch(dim.rectTransform);

            var panel = UiKit.Box(_body, "OrderPanel", new Color(0.07f, 0.08f, 0.10f, 0.99f));
            UiKit.At(panel.rectTransform, 60f, 20f, W - 120f, H - 40f);

            var t = Txt(panel.transform, "给车间选个订单（一次下 " + OrderCount + " 件）", 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 20f, 12f, W - 260f, 44f);

            var close = Btn(panel.transform, "关闭", new Color(0.34f, 0.20f, 0.20f, 1f), delegate
            {
                _root.WorkFor = -1;
                MarkDirty();
            }, 24);
            UiKit.At(close.GetComponent<RectTransform>(), W - 120f - 188f, 8f, 168f, 112f);

            var frame = UiKit.Box(panel.transform, "Frame", new Color(0.08f, 0.09f, 0.11f, 1f));
            UiKit.At(frame.rectTransform, 14f, 116f, W - 148f, H - 176f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 8f, W - 168f, H - 196f);

            var recipes = _b.Crafting.AllRecipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef r = recipes[i];
                bool can = true;
                if (r.Cost != null)
                    for (int c = 0; c < r.Cost.Count; c++)
                        if (_b.Warehouse.Count(r.Cost[c].Id) < r.Cost[c].Count) can = false;

                var row = UiKit.Box(content, "O" + i, new Color(0.11f, 0.12f, 0.14f, 1f));
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 156f; le.preferredHeight = 156f;

                float rw = W - 188f;

                var n = Txt(row.transform, r.Name + " ×" + r.OutputCount, 26, UiTheme.Text);
                UiKit.At(n.rectTransform, 16f, 10f, rw - 320f, 38f);

                var sb = new System.Text.StringBuilder();
                if (r.Cost != null)
                    for (int c = 0; c < r.Cost.Count; c++)
                    {
                        if (c > 0) sb.Append("　");
                        sb.Append(_b.DisplayName(r.Cost[c].Id) + " " + _b.Warehouse.Count(r.Cost[c].Id) + "/" + r.Cost[c].Count);
                    }
                var cost = Txt(row.transform, sb.ToString(), 22, can ? UiTheme.Good : UiTheme.Bad);
                UiKit.At(cost.rectTransform, 16f, 56f, rw - 320f, 76f);

                string rid = r.Id;
                var btn = Btn(row.transform, can ? "下单" : "料不足", can ? new Color(0.22f, 0.34f, 0.26f, 1f) : new Color(0.18f, 0.18f, 0.20f, 1f),
                    delegate
                    {
                        _b.SetWorkOrder(shop, rid, OrderCount);
                        _root.WorkFor = -1;
                        MarkDirty();
                    }, 26);
                UiKit.At(btn.GetComponent<RectTransform>(), rw - 312f, 16f, 296f, 120f);
            }
        }
    }
}

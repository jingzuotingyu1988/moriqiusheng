// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.71 UGUI 仓库页）
// 职责：手机版仓库——左边背包右边仓库，每行「存1/全存」「取1/全取」两个大键。
// 规矩：只通过 b.StoreItem / b.TakeItem 搬东西，界面不碰 Inventory。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.UI.Ugui;

namespace Game.UI
{
    public class WarehousePage : MobilePage
    {
        const float HeadH = 96f;
        const float RowH = 156f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var kv in _b.Bag.All) sb.Append(kv.Key).Append(kv.Value).Append(',');
            sb.Append('|');
            if (_b.Warehouse != null)
                foreach (var kv in _b.Warehouse.All) sb.Append(kv.Key).Append(kv.Value).Append(',');
            sb.Append('|').Append(_b.WarehouseCapacity.ToString("0"));
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            float colW = (W - 36f) * 0.5f;
            DrawColumn(12f, 8f, colW, H - 20f, true);
            DrawColumn(12f + colW + 12f, 8f, colW, H - 20f, false);
        }

        void DrawColumn(float x, float y, float w, float h, bool isBag)
        {
            var frame = UiKit.Box(_body, isBag ? "BagCol" : "WhCol", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            string title;
            Color titleColor;
            if (isBag)
            {
                title = "背包　" + _b.Bag.CurrentWeight.ToString("0.0") + "/" + _b.Bag.MaxWeight.ToString("0") + " 公斤　"
                      + _b.Bag.CurrentVolume.ToString("0") + "/" + _b.Bag.MaxVolume.ToString("0") + " 升　"
                      + _b.Bag.UsedSlots + "/" + _b.Bag.MaxSlots + " 格";
                titleColor = UiTheme.Accent;
            }
            else
            {
                bool has = _b.WarehouseCapacity > 0f;
                title = "据点仓库　" + (_b.Warehouse != null ? _b.Warehouse.CurrentWeight.ToString("0.0") : "0.0")
                      + "/" + _b.WarehouseCapacity.ToString("0") + " 公斤"
                      + (has ? "" : "（还没储物箱）");
                titleColor = has ? UiTheme.Accent : UiTheme.Bad;
            }

            var t = Txt(frame.transform, title, 22, titleColor);
            UiKit.At(t.rectTransform, 14f, 8f, w - 28f, 60f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, HeadH - 24f, w - 20f, h - HeadH + 12f);

            List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>(isBag ? _b.Bag.All : (_b.Warehouse != null ? _b.Warehouse.All : new List<KeyValuePair<string, int>>()));

            if (items.Count == 0)
            {
                string empty = isBag ? "背包是空的" : (_b.WarehouseCapacity <= 0f ? "先造一个储物箱（建造页）" : "仓库是空的");
                var e = Txt(content, empty, 22, UiTheme.Dim);
                var le0 = e.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 44f; le0.preferredHeight = 44f;
                return;
            }

            for (int i = 0; i < items.Count; i++) DrawRow(content, items[i].Key, items[i].Value, isBag, w);
        }

        void DrawRow(RectTransform parent, string id, int count, bool isBag, float colW)
        {
            var row = UiKit.Box(parent, "I_" + id, new Color(0.13f, 0.14f, 0.16f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = colW - 40f;
            string name = _b.DisplayName(id);
            float unit = _b.WeightOf(id);

            var n = Txt(row.transform, name + "　×" + count, 24, UiTheme.Text);
            UiKit.At(n.rectTransform, 12f, 8f, w - 300f, 32f);

            var wt = Txt(row.transform, (unit * count).ToString("0.0") + " 公斤", 20, UiTheme.Dim);
            UiKit.At(wt.rectTransform, 12f, 44f, w - 300f, 28f);

            bool can = isBag ? _b.WarehouseCapacity > 0f : true;

            string oneText = isBag ? "存1" : "取1";
            string allText = isBag ? "全存" : "全取";

            var one = Btn(row.transform, oneText,
                can ? new Color(0.22f, 0.30f, 0.26f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (!can) { ToastLog.Push("仓库还没建（储物箱）"); return; }
                    if (isBag) _b.StoreItem(id, 1); else _b.TakeItem(id, 1);
                    MarkDirty();
                }, 24);
            UiKit.At(one.GetComponent<RectTransform>(), w - 328f, 12f, 152f, 120f);

            var all = Btn(row.transform, allText,
                can ? new Color(0.22f, 0.26f, 0.32f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (!can) { ToastLog.Push("仓库还没建（储物箱）"); return; }
                    if (isBag) _b.StoreItem(id, count); else _b.TakeItem(id, count);
                    MarkDirty();
                }, 24);
            UiKit.At(all.GetComponent<RectTransform>(), w - 168f, 12f, 156f, 120f);
        }
    }
}

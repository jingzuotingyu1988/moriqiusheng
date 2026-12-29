// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：仓库页。左边背包、右边据点仓库，点按钮两边搬。
// 规矩：只通过 b.StoreItem / b.TakeItem 改数据，界面自己不碰 Inventory。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;

namespace Game.UI
{
    public static class WarehouseView
    {
        const float RowH = 40f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            float pad = 12f;
            float colW = (area.width - pad * 3f) * 0.5f;

            Rect left = new Rect(area.x + pad, area.y + pad, colW, area.height - pad * 2f);
            Rect right = new Rect(left.xMax + pad, left.y, colW, left.height);

            DrawColumn(root, b, left, true, root.WhBagScroll, v => root.WhBagScroll = v);
            DrawColumn(root, b, right, false, root.WhStoreScroll, v => root.WhStoreScroll = v);
        }

        static void DrawColumn(UiRoot root, GameBootstrap b, Rect r, bool isBag, Vector2 scroll,
                               System.Action<Vector2> setScroll)
        {
            UiTheme.Fill(r, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(r, UiTheme.Line);

            string title;
            if (isBag)
                title = "背包　" + b.Bag.CurrentWeight.ToString("0.0") + "/" + b.Bag.MaxWeight.ToString("0") + " 公斤　"
                        + b.Bag.CurrentVolume.ToString("0") + "/" + b.Bag.MaxVolume.ToString("0") + " 升　"
                        + b.Bag.UsedSlots + "/" + b.Bag.MaxSlots + " 格";
            else
                title = "据点仓库　" + (b.Warehouse != null ? b.Warehouse.CurrentWeight.ToString("0.0") : "0.0") +
                        "/" + b.WarehouseCapacity.ToString("0") + " 公斤　"
                        + (b.Warehouse != null ? b.Warehouse.CurrentVolume.ToString("0") + "/" + b.Warehouse.MaxVolume.ToString("0") + " 升　"
                                                + b.Warehouse.UsedSlots + "/" + b.Warehouse.MaxSlots + " 格" : "") +
                        (b.WarehouseCapacity <= 0f ? "（还没储物箱）" : "");

            UiTheme.Label(new Rect(r.x + 12f, r.y + 8f, r.width - 24f, 20f), title, 13,
                isBag ? UiTheme.Accent : (b.WarehouseCapacity > 0f ? UiTheme.Accent : UiTheme.Bad));

            Rect listArea = new Rect(r.x + 8f, r.y + 34f, r.width - 16f, r.height - 42f);
            var items = new List<KeyValuePair<string, int>>(isBag ? b.Bag.All : b.Warehouse.All);

            if (items.Count == 0)
            {
                UiTheme.Label(new Rect(listArea.x + 6f, listArea.y + 6f, listArea.width - 12f, 20f),
                    isBag ? "背包是空的" : (b.WarehouseCapacity <= 0f ? "先造一个储物箱（建造页）" : "仓库是空的"),
                    12, UiTheme.Dim);
                return;
            }

            float contentH = items.Count * RowH + 4f;
            Rect viewRect = new Rect(0f, 0f, listArea.width - 20f, contentH);
            Vector2 now = GUI.BeginScrollView(listArea, scroll, viewRect);

            for (int i = 0; i < items.Count; i++)
            {
                Rect row = new Rect(2f, 2f + i * RowH, viewRect.width - 4f, RowH - 4f);
                DrawRow(b, row, items[i].Key, items[i].Value, isBag);
            }

            GUI.EndScrollView();
            setScroll(now);
        }

        static void DrawRow(GameBootstrap b, Rect row, string id, int count, bool isBag)
        {
            UiTheme.Fill(row, new Color(0.13f, 0.14f, 0.16f, 1f));
            UiTheme.Frame(row, UiTheme.Line);

            string name = b.DisplayName(id);
            float unit = b.WeightOf(id);
            UiTheme.Label(new Rect(row.x + 10f, row.y + 4f, 150f, 18f), name + "　x" + count, 13, UiTheme.Text);
            UiTheme.Label(new Rect(row.x + 10f, row.y + 22f, 150f, 14f),
                (unit * count).ToString("0.0") + " 公斤", 11, UiTheme.Dim);

            Rect one = new Rect(row.xMax - 106f, row.y + 7f, 48f, 24f);
            Rect all = new Rect(row.xMax - 54f, row.y + 7f, 48f, 24f);

            string oneText = isBag ? "存1" : "取1";
            string allText = isBag ? "全存" : "全取";

            bool can = isBag ? b.WarehouseCapacity > 0f : true;

            if (UiTheme.Button(one, oneText, can ? new Color(0.20f, 0.28f, 0.24f) : new Color(0.20f, 0.20f, 0.22f)))
            {
                if (isBag) b.StoreItem(id, 1);
                else b.TakeItem(id, 1);
            }

            if (UiTheme.Button(all, allText, can ? new Color(0.22f, 0.26f, 0.30f) : new Color(0.20f, 0.20f, 0.22f)))
            {
                if (isBag) b.StoreItem(id, count);
                else b.TakeItem(id, count);
            }
        }
    }
}

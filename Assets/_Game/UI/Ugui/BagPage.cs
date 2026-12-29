// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.69 UGUI 背包页）
// 职责：手机版背包——大格子（130×130，远超 48dp）、右侧详情、用/丢按钮。
// 规矩：只读 b.Bag 和 b 的公开方法；所有会改数据的动作都必须走 b 的公开动作。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.UI.Ugui;

namespace Game.UI
{
    public class BagPage : MobilePage
    {
        const float Cell = 168f;
        const float Gap = 10f;
        const int Cols = 4;
        const float HeadH = 104f;
        const float WaterInfoH = 118f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.BagLevel).Append('/').Append(_b.Bag.CurrentWeight.ToString("0.0"))
              .Append('/').Append(_b.Bag.UsedSlots).Append('/').Append(_b.CartBuilt ? 1 : 0)
              .Append(_b.CartOut ? 1 : 0).Append('|').Append(_b.Cash).Append('|')
              .Append(_root != null ? _root.SelectedItem : "").Append('|');
            var items = _b.SortedBagItems();
            for (int i = 0; i < items.Count; i++)
                sb.Append(items[i].Key).Append(':').Append(items[i].Value).Append(',');
            // v1.3.3 水D3：背包页水源提示随水井/净水机今日状态、仓库净水/污水数量刷新
            var w = _b.Water;
            string cw = w != null ? w.CleanWaterId : "water";
            string dw = w != null ? w.DirtyWaterId : "dirty_water";
            sb.Append('|').Append(w != null ? w.StatusVersion : 0).Append('|')
              .Append(_b.Warehouse != null ? _b.Warehouse.Count(cw) : 0).Append(',')
              .Append(_b.Warehouse != null ? _b.Warehouse.Count(dw) : 0);
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            DrawHead();
            DrawGrid();
            DrawDetail();
        }

        void DrawHead()
        {
            var head = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(head.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            string cap = _b.Bag.MaxWeight.ToString("0");
            string line1 = "背包 Lv" + _b.BagLevel + "　" + _b.Bag.CurrentWeight.ToString("0.0") + "/" + cap + " 公斤　"
                         + _b.Bag.CurrentVolume.ToString("0") + "/" + _b.Bag.MaxVolume.ToString("0") + " 升　"
                         + _b.Bag.UsedSlots + "/" + _b.Bag.MaxSlots + " 格" + (_b.CartOut ? "（推着车）" : "");

            var t1 = Txt(head.transform, line1, 26, UiTheme.Text);
            UiKit.At(t1.rectTransform, 18f, 10f, W - 660f, 34f);

            var q = _b.BagQuote();
            string line2 = "基础 " + _b.BaseMaxWeight.ToString("0");
            if (q != null) line2 += "　升级 +" + q.Bonus.ToString("0");
            if (_b.CartOut) line2 += "　推车 +" + _b.BagGear.CartBonus.ToString("0") + " 公斤";
            line2 += "　书 ×" + _b.BagBookMul.ToString("0.00");

            var t2 = Txt(head.transform, line2, 20, UiTheme.Dim);
            UiKit.At(t2.rectTransform, 18f, 48f, W - 660f, 28f);

            // 升级按钮
            bool maxed = q == null || q.Maxed;
            bool can = q != null && !q.Maxed && q.WorkshopOk && q.Missing.Count == 0;
            var upBg = can ? UiTheme.Accent : new Color(0.20f, 0.21f, 0.24f, 1f);
            var up = Btn(head.transform, maxed ? "背包已到顶" : "升级背包", upBg, delegate
            {
                if (can) { _b.UpgradeBag(); MarkDirty(); }
            }, 24);
            UiKit.At(up.GetComponent<RectTransform>(), W - 610f, 10f, 280f, HeadH - 28f);

            // 卡在哪
            string why = "";
            if (q != null && !q.Maxed)
            {
                if (!q.WorkshopOk) why = "工作台要 Lv" + q.NeedWorkshopLevel + "（现在 Lv" + q.WorkshopLevel + "）";
                else if (q.Missing.Count > 0) why = "料不够：" + q.Missing[0];
            }
            if (!string.IsNullOrEmpty(why))
            {
                var tw = Txt(head.transform, why, 18, UiTheme.Bad);
                UiKit.At(tw.rectTransform, 18f, 76f, W - 660f, 22f);
            }

            // 手推车
            var cart = Btn(head.transform, _b.CartBuilt ? (_b.CartOut ? "车放回家" : "推车出门") : "造手推车",
                _b.CartBuilt ? (_b.CartOut ? new Color(0.24f, 0.38f, 0.28f, 1f) : new Color(0.24f, 0.25f, 0.30f, 1f))
                             : new Color(0.28f, 0.26f, 0.20f, 1f),
                delegate
                {
                    if (!_b.CartBuilt) _b.BuildCart();
                    else _b.ToggleCart();
                    MarkDirty();
                }, 22);
            UiKit.At(cart.GetComponent<RectTransform>(), W - 316f, 10f, 292f, HeadH - 28f);
        }

        void DrawGrid()
        {
            float gx = 12f, gy = HeadH;
            float gw = W * 0.44f;
            float gh = H - HeadH - 12f - WaterInfoH - 8f;

            var frame = UiKit.Box(_body, "GridFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, gx, gy, gw, gh);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, false);
            var listRt = content.parent as RectTransform;
            if (listRt != null) UiKit.At(listRt, 6f, 6f, gw - 12f, gh - 12f);

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(Cell, Cell);
            grid.spacing = new Vector2(Gap, Gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Cols;
            grid.childAlignment = TextAnchor.UpperLeft;

            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var items = _b.SortedBagItems();
            for (int i = 0; i < items.Count; i++)
                MakeSlot(content, items[i].Key, items[i].Value);
            DrawWaterInfo(gx, H - 12f - WaterInfoH, gw, WaterInfoH);
        }

        // v1.3.3 水D3：背包页常驻水源说明、今日配给与污染状态（放在左侧格子下方，不挡右侧详情与按钮）
        void DrawWaterInfo(float x, float y, float w, float h)
        {
            var wsys = _b.Water;
            var wc = _b.WaterCfg;
            var uc = _b.UpkeepCfg;
            int ration = wc != null && wc.DailyRation > 0 ? wc.DailyRation : 1;
            int wellDraw = wsys != null ? wsys.WellDrawPerDay : 2;
            float poll = wsys != null ? wsys.WellPollutionRate : 0.5f;
            int pollPct = Mathf.RoundToInt(poll * 100f);
            int filterPer = wsys != null ? wsys.PurifierFilterPerDay : 1;
            int maxDirty = wsys != null ? wsys.PurifierMaxDirtyPerDay : 2;
            int colFilter = uc != null && uc.CollectorFilterPerDay > 0 ? uc.CollectorFilterPerDay : 1;
            var colDef = _b.Building != null && uc != null ? _b.Building.DefOf(uc.CollectorBuildingId) : null;
            float colWater = colDef != null && colDef.ProducesPerDay > 0f ? colDef.ProducesPerDay : 2f;
            string cleanId = wsys != null ? wsys.CleanWaterId : "water";
            string dirtyId = wsys != null ? wsys.DirtyWaterId : "dirty_water";
            int bagClean = _b.Bag != null ? _b.Bag.Count(cleanId) : 0;
            int bagDirty = _b.Bag != null ? _b.Bag.Count(dirtyId) : 0;
            int whClean = _b.Warehouse != null ? _b.Warehouse.Count(cleanId) : 0;
            int whDirty = _b.Warehouse != null ? _b.Warehouse.Count(dirtyId) : 0;
            int dirtyTotal = bagDirty + whDirty;

            var box = UiKit.Box(_body, "WaterInfo", new Color(0.08f, 0.12f, 0.15f, 1f));
            UiKit.At(box.rectTransform, x, y, w, h);
            var t1 = Txt(box.transform, "水源：集水器收雨水，" + colFilter + " 块布换 " + colWater.ToString("0.#") + " 份净水/天；搜刮也有少量水", 18, new Color(0.62f, 0.82f, 0.92f, 1f));
            UiKit.At(t1.rectTransform, 10f, 4f, w - 20f, 26f);
            var t2 = Txt(box.transform, "水井每天抽 " + wellDraw + " 份，" + pollPct + "% 是污水；净水机 " + filterPer + " 块布最多净化 " + maxDirty + " 份污水", 18, UiTheme.Text);
            UiKit.At(t2.rectTransform, 10f, 30f, w - 20f, 26f);
            var t3 = Txt(box.transform, "今日配给：背包和仓库都没净水时，早上自动补 " + ration + " 份（不叠加）", 18, UiTheme.Accent);
            UiKit.At(t3.rectTransform, 10f, 56f, w - 20f, 26f);
            var t4 = Txt(box.transform, "污染状态：现有污水 " + dirtyTotal + " 份（背包 " + bagDirty + " / 仓库 " + whDirty + "），不能直饮；净水 " + (bagClean + whClean) + " 份", 18, dirtyTotal > 0 ? UiTheme.Bad : UiTheme.Dim);
            UiKit.At(t4.rectTransform, 10f, 82f, w - 20f, 26f);
        }

        void MakeSlot(RectTransform parent, string id, int count)
        {
            bool selected = _root != null && _root.SelectedItem == id;
            string cat = _b.CategoryOf(id);
            Color baseCol = UiTheme.CategoryColor(cat);
            Color bg = selected ? new Color(0.34f, 0.30f, 0.18f, 1f) : new Color(baseCol.r * 0.45f, baseCol.g * 0.45f, baseCol.b * 0.45f, 1f);

            string name = _b.DisplayName(id);
            string first = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1);

            var btn = UiKit.Btn(parent, "Slot_" + id, first, bg, Color.white, 44, delegate
            {
                if (_root == null) return;
                _root.SelectedItem = (_root.SelectedItem == id) ? "" : id;
                MarkDirty();
            });

            var rt = btn.GetComponent<RectTransform>();
            if (rt != null)
            {
                var le = rt.gameObject.AddComponent<LayoutElement>();
                le.minWidth = Cell;
                le.preferredWidth = Cell;
                le.minHeight = Cell;
                le.preferredHeight = Cell;
            }

            var cnt = Txt(btn.transform, "x" + count, 22, UiTheme.Text, TextAnchor.LowerRight);
            UiKit.At(cnt.rectTransform, 6f, Cell - 32f, Cell - 12f, 26f);
        }

        void DrawDetail()
        {
            float dx = W * 0.44f + 18f;
            float dw = W - dx - 12f;
            float dy = HeadH;
            float dh = H - HeadH - 12f;

            var panel = UiKit.Box(_body, "Detail", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(panel.rectTransform, dx, dy, dw, dh);

            var title = Txt(panel.transform, "物品详情", 26, UiTheme.Accent);
            UiKit.At(title.rectTransform, 16f, 10f, dw - 32f, 32f);

            // v1.3.1 水B1：快捷买净水常驻按钮（不选物品也在）
            DrawQuickBuy(panel.transform, dw, dh);

            string id = _root != null ? _root.SelectedItem : "";
            if (string.IsNullOrEmpty(id) || _b.Bag.Count(id) <= 0)
            {
                var hint = Txt(panel.transform, "点左边的格子看详情", 24, UiTheme.Dim);
                UiKit.At(hint.rectTransform, 16f, 52f, dw - 32f, 30f);
                return;
            }

            string name = _b.DisplayName(id);
            string cat = _b.CategoryOf(id);
            int count = _b.Bag.Count(id);
            float unit = _b.WeightOf(id);

            float y = 50f;
            LineAt(panel.transform, dw, "名称", name, ref y, 34, 28, UiTheme.Text);
            LineAt(panel.transform, dw, "类别", CatName(cat), ref y, 30, 24, UiTheme.Dim);
            LineAt(panel.transform, dw, "数量", "x" + count, ref y, 30, 24, UiTheme.Text);
            LineAt(panel.transform, dw, "单件重量", unit.ToString("0.0") + " 公斤", ref y, 30, 24, UiTheme.Text);
            LineAt(panel.transform, dw, "合计重量", (unit * count).ToString("0.0") + " 公斤", ref y, 30, 24, UiTheme.Text);

            string use = UsageHint(id);
            if (!string.IsNullOrEmpty(use))
            {
                y += 6f;
                var ut = Txt(panel.transform, "用途", 24, UiTheme.Accent);
                UiKit.At(ut.rectTransform, 16f, y, dw - 32f, 26f);
                y += 28f;
                var uv = Txt(panel.transform, use, 20, UiTheme.Dim);
                var urt = uv.rectTransform;
                UiKit.At(urt, 16f, y, dw - 32f, 86f);
                y += 92f;
            }

            y += 6f;

            if (_b.CanUseItem(id))
            {
                bool isWater = _b.Consume != null && _b.Consume.CanWash(id);
                var useBtn = Btn(panel.transform, isWater ? "喝（" + name + "）" : "用一件（" + name + "）", UiTheme.Accent, delegate
                {
                    string msg = _b.UseItem(id);
                    Game.Core.Events.EventBus.Publish(new Game.Core.Events.ToastEvent(msg));
                    MarkDirty();
                }, 24);
                UiKit.At(useBtn.GetComponent<RectTransform>(), 16f, y, dw - 32f, 120f);
                y += 126f;
            }

            // v1.2.1 C1：净水还能洗脸 / 洗衣（花 1 份净水，外观切到「洗净·仍破」）
            if (_b.Consume != null && _b.Consume.CanWash(id))
            {
                var washBtn = Btn(panel.transform, "洗脸 / 洗衣（" + name + "）", new Color(0.20f, 0.32f, 0.34f, 1f), delegate
                {
                    var res = _b.Consume.Wash(id, _b.Bag, _b.Player);
                    if (res.Ok)
                    {
                        _b.RefreshBagCapacity();
                        Game.Core.Events.EventBus.Publish(new Game.Core.Events.BaseChangedEvent());
                    }
                    Game.Core.Events.EventBus.Publish(new Game.Core.Events.ToastEvent(res.Message));
                    MarkDirty();
                }, 24);
                UiKit.At(washBtn.GetComponent<RectTransform>(), 16f, y, dw - 32f, 120f);
                y += 126f;
            }

            float half = (dw - 40f) * 0.5f;
            var drop1 = Btn(panel.transform, "丢 1 个", new Color(0.24f, 0.24f, 0.28f, 1f), delegate
            {
                string msg;
                _b.DropFromBag(id, 1, out msg);
                Game.Core.Events.EventBus.Publish(new Game.Core.Events.ToastEvent(msg));
                MarkDirty();
            }, 24);
            UiKit.At(drop1.GetComponent<RectTransform>(), 16f, y, half, 120f);

            var dropAll = Btn(panel.transform, "全丢（x" + count + "）", new Color(0.30f, 0.20f, 0.20f, 1f), delegate
            {
                string msg;
                _b.DropFromBag(id, count, out msg);
                Game.Core.Events.EventBus.Publish(new Game.Core.Events.ToastEvent(msg));
                MarkDirty();
            }, 24);
            UiKit.At(dropAll.GetComponent<RectTransform>(), 24f + half, y, half, 120f);
        }

        void DrawQuickBuy(Transform parent, float dw, float dh)
        {
            int price = _b.QuickWaterPrice;
            var btn = Btn(parent, "快捷买净水 " + price + " 元/份", new Color(0.16f, 0.34f, 0.42f, 1f), delegate
            {
                _b.QuickBuyWater();
                MarkDirty();
            }, 24);
            UiKit.At(btn.GetComponent<RectTransform>(), 16f, dh - 116f, dw - 32f, 104f);
        }

        void LineAt(Transform parent, float w, string k, string v, ref float y, float h, int size, Color vc)
        {
            var l = Txt(parent, k, size, UiTheme.Dim);
            UiKit.At(l.rectTransform, 16f, y, w * 0.45f, h);
            var r = Txt(parent, v, size, vc, TextAnchor.MiddleRight);
            UiKit.At(r.rectTransform, 16f + w * 0.45f, y, w - 32f - w * 0.45f, h);
            y += h + 2f;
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

        string UsageHint(string id)
        {
            var sb = new System.Text.StringBuilder();

            var recipes = _b.Crafting.AllRecipes;
            for (int i = 0; i < recipes.Count; i++)
                if (Uses(recipes[i].Cost, id)) sb.Append("合成「" + recipes[i].Name + "」　");

            var builds = _b.Building.AllBuildings;
            for (int i = 0; i < builds.Count; i++)
                if (Uses(builds[i].Cost, id)) sb.Append("建造「" + builds[i].Name + "」　");

            if (_b.CategoryOf(id) == "book") sb.Append("集齐 3 页自动拼成整本");
            if (_b.CategoryOf(id) == "part" && sb.Length == 0) sb.Append("半成品，主要用来造成品");
            return sb.ToString();
        }

        static bool Uses(System.Collections.Generic.List<Game.Core.Config.CostEntry> cost, string id)
        {
            if (cost == null) return false;
            for (int i = 0; i < cost.Count; i++)
                if (cost[i].Id == id) return true;
            return false;
        }
    }
}

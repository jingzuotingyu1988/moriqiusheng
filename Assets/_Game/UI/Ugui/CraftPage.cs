// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.71 UGUI 合成页）
// 职责：手机版合成——每条配方一行，材料够不够一眼看，右边一个大「造」。
// 规矩：能不能造由 CraftingSystem 说了算，界面只显示。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Appearance;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.UI.Ugui;

namespace Game.UI
{
    public class CraftPage : MobilePage
    {
        const float HeadH = 88f;
        const float RowH = 176f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            var list = _b.Crafting.AllRecipes;
            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(list[i].Id).Append(_b.Crafting.CanCraft(_b.Bag, list[i].Id) ? '1' : '0');
                var cost = list[i].Cost;
                if (cost != null)
                    for (int k = 0; k < cost.Count; k++) sb.Append(_b.Bag.Count(cost[k].Id)).Append(',');
            }
            // v1.2.1 C2：缝补倒计时每秒变一次，界面要跟着刷新
            if (_b.Crafting.RepairInProgress) sb.Append("|R").Append(Mathf.CeilToInt(_b.Crafting.RepairRemaining));
            else sb.Append("|R0");
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            var recipes = _b.Crafting.AllRecipes;

            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var t = Txt(bar.transform, "合成台　共 " + recipes.Count + " 条配方", 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 12f, W * 0.5f, 40f);

            var tip = Txt(bar.transform, "先加工半成品，再造成品（最多两层）", 22, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.At(tip.rectTransform, W * 0.5f, 12f, W * 0.5f - 30f, 40f);

            var frame = UiKit.Box(_body, "ListFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, 12f, HeadH, W - 24f, H - HeadH - 12f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 8f, W - 44f, H - HeadH - 28f);

            for (int i = 0; i < recipes.Count; i++) DrawRow(content, recipes[i]);
        }

        void DrawRow(RectTransform parent, RecipeDef r)
        {
            bool isRepair = _b.Crafting.IsRepairRecipe(r.Id);
            bool repairing = isRepair && _b.Crafting.RepairInProgress;
            bool can = _b.Crafting.CanCraft(_b.Bag, r.Id);

            var row = UiKit.Box(parent, "R_" + r.Id, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = W - 44f;

            // 图标：类别色块 + 首字
            string outName = isRepair ? "衣服" : _b.DisplayName(r.OutputId);
            var icon = UiKit.Box(row.transform, "Icon", isRepair ? UiTheme.CategoryColor("consume") : UiTheme.CategoryColor(_b.CategoryOf(r.OutputId)));
            UiKit.At(icon.rectTransform, 14f, 16f, 120f, 120f);
            var ch = Txt(icon.transform, string.IsNullOrEmpty(outName) ? "?" : outName.Substring(0, 1), 44, Color.white, TextAnchor.MiddleCenter);
            UiKit.Stretch(ch.rectTransform);

            var name = Txt(row.transform, isRepair ? r.Name : r.Name + " ×" + r.OutputCount, 26, UiTheme.Text);
            UiKit.At(name.rectTransform, 126f, 14f, 420f, 34f);

            bool isPart = !isRepair && _b.CategoryOf(r.OutputId) == "part";
            if (isPart)
            {
                var tag = Txt(row.transform, "半成品", 20, UiTheme.CategoryColor("part"));
                UiKit.At(tag.rectTransform, 550f, 18f, 120f, 28f);
            }

            var cost = Txt(row.transform, CostText(r), 22, can ? UiTheme.Good : UiTheme.Bad);
            UiKit.At(cost.rectTransform, 126f, 58f, w - 400f, 32f);

            string produceText;
            if (isRepair)
            {
                if (repairing) produceText = "缝补中：还剩 " + Mathf.CeilToInt(_b.Crafting.RepairRemaining) + " 秒（现实时间）";
                else if (PlayerLook.State == PlayerLookState.Clean) produceText = "衣服已经完好干净";
                else produceText = "到点后：衣服修好（完好干净）";
            }
            else produceText = "产出 " + outName + " ×" + r.OutputCount;
            var produce = Txt(row.transform, produceText, 20, repairing ? UiTheme.Accent : UiTheme.Dim);
            UiKit.At(produce.rectTransform, 126f, 94f, w - 400f, 28f);

            string btnText;
            Color btnColor;
            if (isRepair && repairing)
            {
                btnText = "缝补中";
                btnColor = new Color(0.22f, 0.30f, 0.38f, 1f);
            }
            else if (isRepair && PlayerLook.State == PlayerLookState.Clean)
            {
                btnText = "衣服已完好";
                btnColor = new Color(0.20f, 0.20f, 0.22f, 1f);
            }
            else
            {
                btnText = can ? (isRepair ? "缝补" : "造") : "材料不足";
                btnColor = can ? new Color(0.22f, 0.36f, 0.26f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f);
            }

            var btn = Btn(row.transform, btnText, btnColor,
                delegate
                {
                    if (isRepair)
                    {
                        if (_b.Crafting.Craft(_b.Bag, r.Id))
                        {
                            _b.CraftedCount++;
                            ToastLog.Push("开始缝补衣服，" + Mathf.CeilToInt(_b.Crafting.RepairRemaining) + " 秒后修好");
                        }
                        else ToastLog.Push("现在缝补不了：" + r.Name);
                    }
                    else if (_b.Crafting.Craft(_b.Bag, r.Id)) { _b.CraftedCount++; ToastLog.Push("造好了：" + r.Name); }   // v0.80
                    else ToastLog.Push("材料不够，造不了 " + r.Name);
                    MarkDirty();
                }, 30);
            UiKit.At(btn.GetComponent<RectTransform>(), w - 260f, 16f, 244f, 120f);
        }

        string CostText(RecipeDef r)
        {
            if (r.Cost == null || r.Cost.Count == 0) return "无消耗";
            var sb = new System.Text.StringBuilder("材料：");
            for (int i = 0; i < r.Cost.Count; i++)
            {
                if (i > 0) sb.Append("　");
                sb.Append(_b.DisplayName(r.Cost[i].Id) + " " + _b.Bag.Count(r.Cost[i].Id) + "/" + r.Cost[i].Count);
            }
            return sb.ToString();
        }
    }
}

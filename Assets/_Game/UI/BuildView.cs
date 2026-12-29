// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：建造页。上半是能建的，下半是场上已有的（可升级 / 可拆）。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;

namespace Game.UI
{
    public static class BuildView
    {
        const float RowH = 58f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            var list = b.Building.AllBuildings;

            Rect head = new Rect(area.x + 14f, area.y + 10f, area.width - 28f, 20f);
            bool inBase = b.CanBuildHere();
            UiTheme.Label(head, "建造　已建 " + b.Base.Buildings.Count + " 座 / " + b.Base.DistinctBuildingTypes + " 类",
                14, UiTheme.Accent);
            UiTheme.Label(new Rect(head.x, head.y, head.width, 20f),
                inBase ? "● 在据点范围内" : "○ 不在据点范围内，先走回来",
                12, inBase ? UiTheme.Good : UiTheme.Bad, TextAnchor.MiddleRight);

            // 上半：能建什么
            float topH = Mathf.Max(180f, area.height * 0.46f);
            Rect scrollArea = new Rect(area.x + 10f, area.y + 38f, area.width - 20f, topH);
            float contentH = list.Count * RowH + 8f;
            Rect viewRect = new Rect(0f, 0f, scrollArea.width - 20f, contentH);

            root.ListScroll = GUI.BeginScrollView(scrollArea, root.ListScroll, viewRect);

            for (int i = 0; i < list.Count; i++)
            {
                BuildingDef d = list[i];
                Rect row = new Rect(4f, 4f + i * RowH, viewRect.width - 8f, RowH - 6f);
                DrawRow(row, b, d);
            }

            GUI.EndScrollView();

            // 下半：场上建筑，可升级 / 可拆
            float bottomY = scrollArea.yMax + 8f;
            UiTheme.Label(new Rect(area.x + 14f, bottomY, area.width - 28f, 18f),
                "场上建筑（靠近 5 米内可操作　·　拆掉退回一半材料）", 12, UiTheme.Dim);
            bottomY += 20f;

            Rect ownArea = new Rect(area.x + 10f, bottomY, area.width - 20f, area.yMax - bottomY - 6f);
            var own = b.Base.Buildings;
            float ownH = own.Count * OwnRowH + 8f;
            Rect ownView = new Rect(0f, 0f, ownArea.width - 20f, Mathf.Max(ownH, ownArea.height - 6f));

            root.BuildScroll = GUI.BeginScrollView(ownArea, root.BuildScroll, ownView);

            if (own.Count == 0)
                UiTheme.Label(new Rect(8f, 8f, ownView.width - 16f, 20f), "（还没建东西）", 12, UiTheme.Dim);

            for (int i = 0; i < own.Count; i++)
            {
                Rect row = new Rect(4f, 4f + i * OwnRowH, ownView.width - 8f, OwnRowH - 6f);
                DrawOwnRow(row, b, i);
            }

            GUI.EndScrollView();
        }

        const float OwnRowH = 56f;

        static void DrawOwnRow(Rect row, GameBootstrap b, int index)
        {
            var inst = b.Base.Buildings[index];
            var def = b.Building.DefOf(inst.Id);
            string name = def != null ? def.Name : inst.Id;
            int maxLevel = b.Building.MaxLevelOf(inst.Id);
            bool isMax = inst.Level >= maxLevel;
            bool near = b.IsNearBuilding(inst);

            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, near ? UiTheme.Line : new Color(0.20f, 0.20f, 0.22f, 1f));

            UiTheme.Label(new Rect(row.x + 12f, row.y + 6f, 200f, 20f),
                name + "　Lv" + inst.Level + (isMax ? "（满级）" : ""), 14, isMax ? UiTheme.Good : UiTheme.Text);

            string effect;
            bool isWall = b.Upkeep != null && b.Upkeep.Cfg != null && inst.Id == b.Upkeep.Cfg.WallBuildingId;
            bool isStove = b.Upkeep != null && b.Upkeep.Cfg != null && inst.Id == b.Upkeep.Cfg.StoveBuildingId;
            bool isCollector = b.Upkeep != null && b.Upkeep.Cfg != null && inst.Id == b.Upkeep.Cfg.CollectorBuildingId;
            bool isCharger = b.Upkeep != null && b.Upkeep.Cfg != null && inst.Id == b.Upkeep.Cfg.ChargerBuildingId;

            if (isWall)
            {
                float dur = b.Upkeep.DurabilityOf(inst);
                float max = b.Upkeep.MaxDurability;
                effect = "耐久 " + (int)dur + "/" + (int)max + "（每天 -" + b.Upkeep.Cfg.WallDecayPerDay.ToString("0.#") + "，掉光会塌）";
                UiTheme.Label(new Rect(row.x + 12f, row.y + 28f, 240f, 18f), effect, 12,
                    dur < max * 0.5f ? UiTheme.Bad : UiTheme.Dim);
            }
            else if (isStove)
            {
                effect = "每天烧 " + b.Upkeep.Cfg.StoveFuelPerDay + " 份" + b.DisplayName(b.Upkeep.Cfg.StoveFuelItemId) +
                         "，做 " + (def != null ? (def.ProducesPerDay * inst.Level).ToString("0.#") : "?") + " 份" +
                         (def != null ? b.DisplayName(def.ProducesId) : "");
                UiTheme.Label(new Rect(row.x + 12f, row.y + 28f, 240f, 18f), effect, 12, UiTheme.Dim);
            }
            else if (isCollector)
            {
                effect = "每天换 " + b.Upkeep.Cfg.CollectorFilterPerDay + " 块" + b.DisplayName(b.Upkeep.Cfg.CollectorFilterItemId) +
                         "，蓄 " + (def != null ? (def.ProducesPerDay * inst.Level).ToString("0.#") : "?") + " 份" +
                         (def != null ? b.DisplayName(def.ProducesId) : "") + "（没布就断水）";
                UiTheme.Label(new Rect(row.x + 12f, row.y + 28f, 300f, 18f), effect, 12, UiTheme.Dim);
            }
            else if (isCharger)
            {
                effect = "每天烧 " + b.Upkeep.Cfg.ChargerFuelPerDay + " 份" + b.DisplayName(b.Upkeep.Cfg.ChargerFuelItemId) +
                         "，人在据点睡觉时把手电充满";
                UiTheme.Label(new Rect(row.x + 12f, row.y + 28f, 300f, 18f), effect, 12, UiTheme.Dim);
            }
            else
            {
                if (def != null && def.StorageCapacity > 0f)
                    effect = "仓库 +" + (def.StorageCapacity * inst.Level).ToString("0") + " 公斤 / +"
                             + (def.StorageVolume * inst.Level).ToString("0") + " 升 / +" + (def.StorageSlots * inst.Level) + " 格";
                else if (def != null && def.ProducesPerDay > 0f && !string.IsNullOrEmpty(def.ProducesId))
                    effect = "每天 +" + (def.ProducesPerDay * inst.Level) + " " + b.DisplayName(def.ProducesId);
                else
                    effect = "无产出";
                UiTheme.Label(new Rect(row.x + 12f, row.y + 28f, 240f, 18f), effect, 12, UiTheme.Dim);
            }

            // 升级材料
            if (!isMax)
            {
                var cost = b.Building.UpgradeCostOf(inst.Id, inst.Level);
                var sb = new System.Text.StringBuilder("升级：");
                bool ok = true;
                for (int i = 0; i < cost.Count; i++)
                {
                    if (i > 0) sb.Append("　");
                    int have = b.Bag.Count(cost[i].Id);
                    if (have < cost[i].Count) ok = false;
                    sb.Append(b.DisplayName(cost[i].Id) + " " + have + "/" + cost[i].Count);
                }
                UiTheme.Label(new Rect(row.x + 260f, row.y + 28f, row.width - 480f, 18f), sb.ToString(), 12,
                    ok ? UiTheme.Good : UiTheme.Bad);
            }

            // v25：围墙多了个"修"
            if (isWall && b.Upkeep != null)
            {
                float dur = b.Upkeep.DurabilityOf(inst);
                bool canRepair = dur < b.Upkeep.MaxDurability;
                Rect fix = new Rect(row.xMax - 268f, row.y + 14f, 84f, 28f);
                if (UiTheme.Button(fix, canRepair ? "修" : "完好",
                        canRepair ? new Color(0.22f, 0.28f, 0.24f) : new Color(0.20f, 0.20f, 0.22f)))
                {
                    if (canRepair) b.RepairWall(index);
                }
            }

            Rect up = new Rect(row.xMax - 178f, row.y + 14f, 84f, 28f);
            if (isMax)
            {
                UiTheme.Label(up, "满级", 12, UiTheme.Good, TextAnchor.MiddleCenter);
            }
            else
            {
                bool can = near && b.Building.CanUpgrade(b.Bag, b.Base, index);
                if (UiTheme.Button(up, near ? "升级" : "走太远",
                        can ? new Color(0.20f, 0.30f, 0.34f) : new Color(0.20f, 0.20f, 0.22f)))
                {
                    if (!near) ToastLog.Push("走近点再升级");
                    else if (!b.TryUpgrade(index)) { /* 失败原因总装里已经 Toast 过了 */ }
                }
            }

            Rect del = new Rect(row.xMax - 88f, row.y + 14f, 76f, 28f);
            if (UiTheme.Button(del, "拆掉", new Color(0.30f, 0.20f, 0.20f)))
            {
                if (!near) ToastLog.Push("走近点再拆");
                else if (!b.TryDemolish(index)) { /* 同上 */ }
            }
        }

        static void DrawRow(Rect row, GameBootstrap b, BuildingDef d)
        {
            bool enough = b.Building.CanBuild(b.Bag, d.Id);
            bool here = b.CanBuildHere();
            bool can = enough && here;

            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, UiTheme.Line);

            UiTheme.Label(new Rect(row.x + 12f, row.y + 6f, 220f, 20f), d.Name + "（已有 " + b.Base.CountBuilding(d.Id) + " 座）", 14, UiTheme.Text);
            UiTheme.Label(new Rect(row.x + 12f, row.y + 28f, row.width - 220f, 18f), CostText(b, d), 12, can ? UiTheme.Good : UiTheme.Bad);

            string effect;
            var ucfg = b.Upkeep != null ? b.Upkeep.Cfg : null;
            if (ucfg != null && d.Id == ucfg.StoveBuildingId)
                effect = "每天烧 " + ucfg.StoveFuelPerDay + " " + b.DisplayName(ucfg.StoveFuelItemId) +
                         "，做 " + d.ProducesPerDay + " " + b.DisplayName(d.ProducesId);
            else if (ucfg != null && d.Id == ucfg.CollectorBuildingId)
                effect = "每天换 " + ucfg.CollectorFilterPerDay + " " + b.DisplayName(ucfg.CollectorFilterItemId) +
                         "，蓄 " + d.ProducesPerDay + " " + b.DisplayName(d.ProducesId);
            else if (ucfg != null && d.Id == ucfg.ChargerBuildingId)
                effect = "每天烧 " + ucfg.ChargerFuelPerDay + " " + b.DisplayName(ucfg.ChargerFuelItemId) + "，手电充满";
            else if (d.StorageCapacity > 0f)
                effect = "仓库 +" + d.StorageCapacity.ToString("0") + " 公斤 / +" + d.StorageVolume.ToString("0") + " 升（每级翻倍）";
            else if (d.ProducesPerDay > 0f && !string.IsNullOrEmpty(d.ProducesId))
                effect = "每天 +" + d.ProducesPerDay + " " + b.DisplayName(d.ProducesId);
            else
                effect = "无产出";
            UiTheme.Label(new Rect(row.xMax - 300f, row.y + 6f, 190f, 20f), effect, 12, UiTheme.Dim, TextAnchor.MiddleRight);

            Rect btn = new Rect(row.xMax - 96f, row.y + 12f, 84f, 28f);
            string btnText = !here ? "据点外" : (enough ? "建造" : "材料不足");
            if (UiTheme.Button(btn, btnText,
                    can ? new Color(0.20f, 0.30f, 0.34f) : new Color(0.20f, 0.20f, 0.22f)))
            {
                if (b.TryBuild(d.Id))
                    ToastLog.Push("建好了：" + d.Name);
                else if (!here)
                    ToastLog.Push("只能在自己的据点范围内建造");
                else
                    ToastLog.Push("材料不够，建不了 " + d.Name);
            }
        }

        static string CostText(GameBootstrap b, BuildingDef d)
        {
            if (d.Cost == null || d.Cost.Count == 0) return "无消耗";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < d.Cost.Count; i++)
            {
                if (i > 0) sb.Append("　");
                int have = b.Bag.Count(d.Cost[i].Id);
                sb.Append(b.DisplayName(d.Cost[i].Id) + " " + have + "/" + d.Cost[i].Count);
            }
            return sb.ToString();
        }
    }
}

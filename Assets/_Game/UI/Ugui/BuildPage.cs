// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.70 UGUI 建造页）
// 职责：手机版建造——上半能建什么（材料多少），下半场上建筑（修/升级/拆）。
// 规矩：只调 b.Build/TryBuild/TryUpgrade/TryDemolish，不许自己改材料和建筑表。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Data.Runtime;
using Game.UI.Ugui;

namespace Game.UI
{
    public class BuildPage : MobilePage
    {
        const float HeadH = 88f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.Base.Buildings.Count).Append('/').Append(_b.Base.DistinctBuildingTypes).Append('/')
              .Append(_b.CanBuildHere() ? 1 : 0).Append('|');
            for (int i = 0; i < _b.Base.Buildings.Count; i++)
                sb.Append(_b.Base.Buildings[i].Id).Append(_b.Base.Buildings[i].Level).Append(',');
            sb.Append('|');
            var all = _b.Building.AllBuildings;
            for (int i = 0; i < all.Count; i++)
                sb.Append(_b.Base.CountBuilding(all[i].Id)).Append(_b.Building.CanBuild(_b.Bag, all[i].Id) ? '1' : '0');
            if (_b.Water != null) sb.Append('|').Append(_b.Water.StatusVersion);
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            DrawHead();

            float top = HeadH;
            float bodyH = H - top - 10f;
            float listH = bodyH * 0.52f;

            DrawCatalog(12f, top, W - 24f, listH);

            float ownY = top + listH + 8f;
            DrawOwn(12f, ownY, W - 24f, H - ownY - 10f);
        }

        void DrawHead()
        {
            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var t = Txt(bar.transform, "建造　已建 " + _b.Base.Buildings.Count + " 座 / " + _b.Base.DistinctBuildingTypes + " 类",
                28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 12f, W * 0.55f, 40f);

            bool inBase = _b.CanBuildHere();
            var s = Txt(bar.transform, inBase ? "● 在据点范围内" : "○ 不在据点范围内，先走回来", 24,
                inBase ? UiTheme.Good : UiTheme.Bad, TextAnchor.MiddleRight);
            UiKit.At(s.rectTransform, W * 0.55f, 12f, W - W * 0.55f - 30f, 40f);
        }

        void DrawCatalog(float x, float y, float w, float h)
        {
            var frame = UiKit.Box(_body, "CatalogFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var head = Txt(frame.transform, "能建的东西", 24, UiTheme.Accent);
            UiKit.At(head.rectTransform, 14f, 6f, w - 28f, 30f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 40f, w - 20f, h - 48f);

            var list = _b.Building.AllBuildings;
            for (int i = 0; i < list.Count; i++) DrawBuildRow(content, list[i]);
        }

        void DrawBuildRow(RectTransform parent, BuildingDef d)
        {
            const float rowH = 128f;
            bool enough = _b.Building.CanBuild(_b.Bag, d.Id);
            bool here = _b.CanBuildHere();
            bool can = enough && here;

            var row = UiKit.Box(parent, "B_" + d.Id, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = rowH; le.preferredHeight = rowH;

            float w = W - 44f;

            var name = Txt(row.transform, d.Name + "（已有 " + _b.Base.CountBuilding(d.Id) + " 座）", 24, UiTheme.Text);
            UiKit.At(name.rectTransform, 12f, 8f, w - 260f, 32f);

            var cost = Txt(row.transform, CostText(d), 20, can ? UiTheme.Good : UiTheme.Bad);
            UiKit.At(cost.rectTransform, 12f, 44f, w - 260f, 30f);

            var eff = Txt(row.transform, EffectText(d), 18, UiTheme.Dim);
            UiKit.At(eff.rectTransform, 12f, 78f, w - 260f, 30f);

            string btnText = !here ? "据点外" : (enough ? "建造" : "材料不足");
            var btn = Btn(row.transform, btnText,
                can ? new Color(0.22f, 0.32f, 0.36f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (_b.TryBuild(d.Id)) ToastLog.Push("建好了：" + d.Name);
                    else if (!_b.CanBuildHere()) ToastLog.Push("只能在自己的据点范围内建造");
                    else ToastLog.Push("材料不够，建不了 " + d.Name);
                    MarkDirty();
                }, 24);
            UiKit.At(btn.GetComponent<RectTransform>(), w - 264f, 12f, 252f, 120f);
        }

        void DrawOwn(float x, float y, float w, float h)
        {
            var frame = UiKit.Box(_body, "OwnFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var head = Txt(frame.transform, "场上建筑（靠近 5 米内可操作　·　拆掉退回一半材料）", 22, UiTheme.Dim);
            UiKit.At(head.rectTransform, 14f, 6f, w - 28f, 30f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 40f, w - 20f, h - 48f);

            if (_b.Base.Buildings.Count == 0)
            {
                var t = Txt(content, "（还没建东西）", 22, UiTheme.Dim);
                var le0 = t.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 44f; le0.preferredHeight = 44f;
                return;
            }

            for (int i = 0; i < _b.Base.Buildings.Count; i++) DrawOwnRow(content, i);
        }

        void DrawOwnRow(RectTransform parent, int index)
        {
            const float rowH = 172f;
            var inst = _b.Base.Buildings[index];
            var def = _b.Building.DefOf(inst.Id);
            string name = def != null ? def.Name : inst.Id;
            int maxLevel = _b.Building.MaxLevelOf(inst.Id);
            bool isMax = inst.Level >= maxLevel;
            bool near = _b.IsNearBuilding(inst);

            var row = UiKit.Box(parent, "O" + index, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = rowH; le.preferredHeight = rowH;

            float w = W - 44f;

            var t = Txt(row.transform, name + "　Lv" + inst.Level + (isMax ? "（满级）" : ""), 24,
                isMax ? UiTheme.Good : UiTheme.Text);
            UiKit.At(t.rectTransform, 12f, 8f, w - 440f, 32f);

            var eff = Txt(row.transform, EffectOf(inst, def), 18, UiTheme.Dim);
            UiKit.At(eff.rectTransform, 12f, 44f, w - 440f, 30f);

            if (!isMax)
            {
                var cost = Txt(row.transform, UpgradeText(index, inst), 18, UpgradeOk(index) ? UiTheme.Good : UiTheme.Bad);
                UiKit.At(cost.rectTransform, 12f, 78f, w - 440f, 30f);
            }
            else
            {
                var m = Txt(row.transform, "已到最高级", 18, UiTheme.Good);
                UiKit.At(m.rectTransform, 12f, 78f, w - 440f, 30f);
            }

            float bw = 152f, gap = 8f;
            float bx = w - 12f - bw;
            float by = 22f, bh = 120f;

            // 拆掉
            var del = Btn(row.transform, "拆掉", new Color(0.32f, 0.20f, 0.20f, 1f), delegate
            {
                if (!_b.IsNearBuilding(_b.Base.Buildings[index])) { ToastLog.Push("走近点再拆"); return; }
                _b.TryDemolish(index);
                MarkDirty();
            }, 22);
            UiKit.At(del.GetComponent<RectTransform>(), bx, by, bw, bh);
            bx -= bw + gap;

            // 升级
            if (isMax)
            {
                var mx = Txt(row.transform, "满级", 22, UiTheme.Good, TextAnchor.MiddleCenter);
                UiKit.At(mx.rectTransform, bx, by, bw, bh);
            }
            else
            {
                var up = Btn(row.transform, near ? "升级" : "走太远", new Color(0.20f, 0.30f, 0.34f, 1f), delegate
                {
                    if (!_b.IsNearBuilding(_b.Base.Buildings[index])) { ToastLog.Push("走近点再升级"); return; }
                    _b.TryUpgrade(index);
                    MarkDirty();
                }, 22);
                UiKit.At(up.GetComponent<RectTransform>(), bx, by, bw, bh);
            }
            bx -= bw + gap;

            // 围墙才有"修"
            bool isWall = _b.Upkeep != null && _b.Upkeep.Cfg != null && inst.Id == _b.Upkeep.Cfg.WallBuildingId;
            if (isWall)
            {
                float dur = _b.Upkeep.DurabilityOf(inst);
                bool canRepair = dur < _b.Upkeep.MaxDurability;
                var fix = Btn(row.transform, canRepair ? "修" : "完好",
                    canRepair ? new Color(0.22f, 0.30f, 0.24f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                    delegate
                    {
                        if (!_b.IsNearBuilding(_b.Base.Buildings[index])) { ToastLog.Push("走近点再修"); return; }
                        if (_b.Upkeep.DurabilityOf(_b.Base.Buildings[index]) >= _b.Upkeep.MaxDurability) { ToastLog.Push("围墙是好的"); return; }
                        _b.RepairWall(index);
                        MarkDirty();
                    }, 22);
                UiKit.At(fix.GetComponent<RectTransform>(), bx, by, bw, bh);
            }
        }

        // ---------------- 文案 ----------------

        string CostText(BuildingDef d)
        {
            if (d.Cost == null || d.Cost.Count == 0) return "无消耗";
            var sb = new System.Text.StringBuilder("材料：");
            for (int i = 0; i < d.Cost.Count; i++)
            {
                if (i > 0) sb.Append("　");
                sb.Append(_b.DisplayName(d.Cost[i].Id) + " " + _b.Bag.Count(d.Cost[i].Id) + "/" + d.Cost[i].Count);
            }
            return sb.ToString();
        }

        string EffectText(BuildingDef d)
        {
            var ucfg = _b.Upkeep != null ? _b.Upkeep.Cfg : null;
            if (ucfg != null && d.Id == ucfg.StoveBuildingId)
                return "每天烧 " + ucfg.StoveFuelPerDay + " " + _b.DisplayName(ucfg.StoveFuelItemId) + "，做 " + d.ProducesPerDay + " " + _b.DisplayName(d.ProducesId);
            if (ucfg != null && d.Id == ucfg.CollectorBuildingId)
                return "每天换 " + ucfg.CollectorFilterPerDay + " " + _b.DisplayName(ucfg.CollectorFilterItemId) + "，蓄 " + d.ProducesPerDay + " " + _b.DisplayName(d.ProducesId);
            if (ucfg != null && d.Id == ucfg.ChargerBuildingId)
                return "每天烧 " + ucfg.ChargerFuelPerDay + " " + _b.DisplayName(ucfg.ChargerFuelItemId) + "，手电充满";
            if (d.Id == "water_well")
                return "每天抽 2 份地下水（可能带污染，污水需净化）";
            if (d.Id == "water_purifier")
                return "每天耗 1 块布做滤芯，最多净化 2 份污水（污水变净水）";
            if (d.StorageCapacity > 0f)
                return "仓库 +" + d.StorageCapacity.ToString("0") + " 公斤 / +" + d.StorageVolume.ToString("0") + " 升（每级翻倍）";
            if (d.ProducesPerDay > 0f && !string.IsNullOrEmpty(d.ProducesId))
                return "每天 +" + d.ProducesPerDay + " " + _b.DisplayName(d.ProducesId);
            return "无产出";
        }

        string EffectOf(BuildingInstance inst, BuildingDef def)
        {
            var ucfg = _b.Upkeep != null ? _b.Upkeep.Cfg : null;
            if (ucfg != null && inst.Id == ucfg.WallBuildingId)
            {
                float dur = _b.Upkeep.DurabilityOf(inst);
                float max = _b.Upkeep.MaxDurability;
                return "耐久 " + (int)dur + "/" + (int)max + "（每天 -" + ucfg.WallDecayPerDay.ToString("0.#") + "，掉光会塌）";
            }
            if (ucfg != null && inst.Id == ucfg.StoveBuildingId)
                return "每天烧 " + ucfg.StoveFuelPerDay + " 份" + _b.DisplayName(ucfg.StoveFuelItemId)
                     + "，做 " + (def != null ? (def.ProducesPerDay * inst.Level).ToString("0.#") : "?") + " 份"
                     + (def != null ? _b.DisplayName(def.ProducesId) : "");
            if (ucfg != null && inst.Id == ucfg.CollectorBuildingId)
                return "每天换 " + ucfg.CollectorFilterPerDay + " 块" + _b.DisplayName(ucfg.CollectorFilterItemId)
                     + "，蓄 " + (def != null ? (def.ProducesPerDay * inst.Level).ToString("0.#") : "?") + " 份"
                     + (def != null ? _b.DisplayName(def.ProducesId) : "") + "（没布就断水）";
            if (ucfg != null && inst.Id == ucfg.ChargerBuildingId)
                return "每天烧 " + ucfg.ChargerFuelPerDay + " 份" + _b.DisplayName(ucfg.ChargerFuelItemId) + "，人在据点睡觉时把手电充满";
            if (inst.Id == "water_well")
                return WellStatusText(inst);
            if (inst.Id == "water_purifier")
                return PurifierStatusText(inst);
            if (def != null && def.StorageCapacity > 0f)
                return "仓库 +" + (def.StorageCapacity * inst.Level).ToString("0") + " 公斤 / +"
                     + (def.StorageVolume * inst.Level).ToString("0") + " 升 / +" + (def.StorageSlots * inst.Level) + " 格";
            if (def != null && def.ProducesPerDay > 0f && !string.IsNullOrEmpty(def.ProducesId))
                return "每天 +" + (def.ProducesPerDay * inst.Level) + " " + _b.DisplayName(def.ProducesId);
            return "无产出";
        }

        string WellStatusText(BuildingInstance inst)
        {
            var wc = _b.WaterCfg;
            var ws = _b.Water != null ? _b.Water.WellStatusOf(inst) : null;
            int per = wc != null && wc.WellDrawPerDay > 0 ? wc.WellDrawPerDay : 2;
            if (ws == null)
            {
                float rate = wc != null && !float.IsNaN(wc.WellPollutionRate) ? wc.WellPollutionRate : 0.5f;
                if (rate < 0f) rate = 0f;
                else if (rate > 1f) rate = 1f;
                return "今日产量：待结算（每天抽 " + per + " 份，污水率 " + (rate * 100f).ToString("0") + "%）";
            }
            string s = "今日产量：" + ws.Drawn + " 份（净水 " + ws.Clean + " / 污水 " + ws.Dirty + "）";
            if (ws.Full > 0) s += "；仓库满了 " + ws.Full + " 份没装下";
            return s;
        }

        string PurifierStatusText(BuildingInstance inst)
        {
            var wc = _b.WaterCfg;
            string filterId = wc != null && !string.IsNullOrEmpty(wc.PurifierFilterItemId) ? wc.PurifierFilterItemId : "cloth";
            string filterName = _b.DisplayName(filterId);
            string dirtyId = wc != null && !string.IsNullOrEmpty(wc.DirtyWaterId) ? wc.DirtyWaterId : "dirty_water";
            string dirtyName = _b.DisplayName(dirtyId);
            int filterPer = wc != null && wc.PurifierFilterPerDay > 0 ? wc.PurifierFilterPerDay : 1;
            int maxDirty = wc != null && wc.PurifierMaxDirtyPerDay > 0 ? wc.PurifierMaxDirtyPerDay : 2;
            var ps = _b.Water != null ? _b.Water.PurifierStatusOf(inst) : null;
            if (ps == null)
                return "今日产量：待结算（每天耗 " + filterPer + " 块" + filterName
                     + "，最多净化 " + maxDirty + " 份" + dirtyName + "）";
            if (ps.NoFilter)
                return "今日停机：缺" + filterName + "（每天需 " + filterPer + " 块做滤芯）";
            if (ps.NoDirty)
                return "今日停机：缺" + dirtyName + "（没有可净化的污水）";
            if (ps.Full)
                return "今日停机：仓库满了，净水装不下";
            if (ps.Purified > 0)
                return "今日产量：" + ps.Purified + " 份净水（净化 " + ps.Purified + " 份" + dirtyName
                     + "，耗 " + ps.FilterUsed + " 块" + filterName + "）";
            return "今日产量：0 份（未净化）";
        }

        string UpgradeText(int index, BuildingInstance inst)
        {
            var cost = _b.Building.UpgradeCostOf(inst.Id, inst.Level);
            var sb = new System.Text.StringBuilder("升级：");
            for (int i = 0; i < cost.Count; i++)
            {
                if (i > 0) sb.Append("　");
                sb.Append(_b.DisplayName(cost[i].Id) + " " + _b.Bag.Count(cost[i].Id) + "/" + cost[i].Count);
            }
            return sb.ToString();
        }

        bool UpgradeOk(int index)
        {
            return _b.Building.CanUpgrade(_b.Bag, _b.Base, index);
        }
    }
}

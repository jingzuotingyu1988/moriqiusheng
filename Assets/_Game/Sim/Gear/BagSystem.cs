// ============================================================
// 【域】Sim/Gear   【锁】L1 未锁定
// 职责：背包等级 + 手推车。容量 = (基础 + 背包升级 + 推车) × 书加成；体积同理，格位不吃书加成。
// 对外接口：IBagSystem
// 规矩：纯 C#（不许 using UnityEngine）；数值全部来自 bag.json，不在这里写死。
// 设计：升级要材料 + 工作台等级（越往上越难）；手推车多背 12 公斤，代价是跑不动。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Gear
{
    /// 一级背包：加多少容量、要什么料、要工作台几级
    [Serializable]
    public class BagLevelDef
    {
        public int Level = 1;
        public float Bonus = 0f;        // 公斤
        public float BonusVolume = 0f;  // 升
        public int BonusSlots = 0;      // 格
        public int NeedWorkshopLevel = 0;
        public List<CostEntry> Cost = new List<CostEntry>();
    }

    [Serializable]
    public class BagConfig
    {
        public float BaseMaxWeight = 30f;
        public float BaseMaxVolume = 30f;   // 升
        public int BaseMaxSlots = 12;       // 格
        public string WorkshopBuildingId = "workshop";
        public List<BagLevelDef> Levels = new List<BagLevelDef>();

        // 手推车：造出来才能用，推着走能多背，但跑不动
        public float CartBonus = 12f;
        public float CartVolume = 20f;      // 推车加的升
        public int CartSlots = 3;           // 推车加的格
        public int CartNeedWorkshopLevel = 1;
        public List<CostEntry> CartCost = new List<CostEntry>();
        public float CartWalkFactor = 0.85f;
        public bool CartBlocksSprint = true;
    }

    /// 升级报价：界面拿它显示"缺什么、差几级工作台"
    public class BagUpgradeQuote
    {
        public int FromLevel;
        public int ToLevel;
        public float Bonus;              // 升上去后总共加多少容量（不是本级的增量）
        public float BonusVolume;        // 总共加多少升
        public int BonusSlots;           // 总共加几格
        public int NeedWorkshopLevel;
        public int WorkshopLevel;
        public bool WorkshopOk;
        public bool Maxed;
        public List<CostEntry> Cost = new List<CostEntry>();
        public List<string> Missing = new List<string>();   // "布料×2" 这种，给界面直接用
    }

    public interface IBagSystem
    {
        int MaxLevel { get; }
        float CartBonus { get; }
        float CartVolume { get; }
        List<CostEntry> CartCost { get; }
        float BonusOf(int level);
        float CapacityOf(int level, bool cartOut, float bookMultiplier);
        float VolumeOf(int level, bool cartOut, float bookMultiplier);
        int SlotsOf(int level, bool cartOut);
        BagUpgradeQuote Quote(int level, BaseState baseState, Inventory warehouse);
        bool TryUpgrade(int level, BaseState baseState, Inventory warehouse, out int newLevel, out string message);
        bool TryBuildCart(BaseState baseState, Inventory warehouse, out string message);
        bool CanSprint(bool cartOut);
        float WalkFactor(bool cartOut);
    }

    public class BagSystem : IBagSystem
    {
        readonly BagConfig _cfg;
        readonly Func<string, string> _nameOf;

        public BagSystem(BagConfig cfg, Func<string, string> nameOf = null)
        {
            _cfg = cfg != null ? cfg : new BagConfig();
            _nameOf = nameOf;
        }

        string NameOf(string id)
        {
            if (_nameOf != null)
            {
                string n = _nameOf(id);
                if (!string.IsNullOrEmpty(n)) return n;
            }
            return id;
        }

        public float BaseMaxWeight { get { return _cfg.BaseMaxWeight <= 0f ? 30f : _cfg.BaseMaxWeight; } }
        public float CartBonus { get { return _cfg.CartBonus; } }
        public float CartVolume { get { return _cfg.CartVolume; } }
        public float BaseMaxVolume { get { return _cfg.BaseMaxVolume <= 0f ? 30f : _cfg.BaseMaxVolume; } }
        public int BaseMaxSlots { get { return _cfg.BaseMaxSlots <= 0 ? 12 : _cfg.BaseMaxSlots; } }
        public float CartWalkFactor { get { return _cfg.CartWalkFactor <= 0f ? 1f : _cfg.CartWalkFactor; } }
        public List<CostEntry> CartCost { get { return _cfg.CartCost; } }
        public int CartNeedWorkshopLevel { get { return _cfg.CartNeedWorkshopLevel; } }

        public int MaxLevel
        {
            get
            {
                int max = 1;
                for (int i = 0; i < _cfg.Levels.Count; i++)
                    if (_cfg.Levels[i] != null && _cfg.Levels[i].Level > max) max = _cfg.Levels[i].Level;
                return max;
            }
        }

        public BagLevelDef DefOf(int level)
        {
            for (int i = 0; i < _cfg.Levels.Count; i++)
            {
                var d = _cfg.Levels[i];
                if (d != null && d.Level == level) return d;
            }
            return null;
        }

        public float BonusOf(int level)
        {
            float best = 0f;
            for (int i = 0; i < _cfg.Levels.Count; i++)
            {
                var d = _cfg.Levels[i];
                if (d != null && d.Level <= level && d.Bonus > best) best = d.Bonus;
            }
            return best;
        }

        public float BonusVolumeOf(int level)
        {
            float best = 0f;
            for (int i = 0; i < _cfg.Levels.Count; i++)
            {
                var d = _cfg.Levels[i];
                if (d != null && d.Level <= level && d.BonusVolume > best) best = d.BonusVolume;
            }
            return best;
        }

        public int BonusSlotsOf(int level)
        {
            int best = 0;
            for (int i = 0; i < _cfg.Levels.Count; i++)
            {
                var d = _cfg.Levels[i];
                if (d != null && d.Level <= level && d.BonusSlots > best) best = d.BonusSlots;
            }
            return best;
        }

        /// 体积上限（升）：基础 + 升级 + 推车，再乘书加成（书把背包"掏"得更能装，重量体积一起涨）
        public float VolumeOf(int level, bool cartOut, float bookMultiplier)
        {
            float v = BaseMaxVolume + BonusVolumeOf(level);
            if (cartOut) v += _cfg.CartVolume;
            float mul = bookMultiplier <= 0f ? 1f : bookMultiplier;
            return v * mul;
        }

        /// 格位上限（种数）：书加成不管这个——格子数就是布缝出来的口袋数，多读本书也变不出口袋
        public int SlotsOf(int level, bool cartOut)
        {
            int n = BaseMaxSlots + BonusSlotsOf(level);
            if (cartOut) n += _cfg.CartSlots;
            return n;
        }

        public float CapacityOf(int level, bool cartOut, float bookMultiplier)
        {
            float b = BaseMaxWeight + BonusOf(level);
            if (cartOut) b += CartBonus;
            float mul = bookMultiplier <= 0f ? 1f : bookMultiplier;
            return b * mul;
        }

        /// 据点里工作台的最高等级（没建就是 0）
        public int WorkshopLevel(BaseState baseState)
        {
            if (baseState == null || string.IsNullOrEmpty(_cfg.WorkshopBuildingId)) return 0;
            int max = 0;
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var bi = baseState.Buildings[i];
                if (bi == null || bi.Id != _cfg.WorkshopBuildingId) continue;
                if (bi.Level > max) max = bi.Level;
            }
            return max;
        }

        public BagUpgradeQuote Quote(int level, BaseState baseState, Inventory warehouse)
        {
            var q = new BagUpgradeQuote();
            q.FromLevel = level < 1 ? 1 : level;
            q.Maxed = q.FromLevel >= MaxLevel;
            q.WorkshopLevel = WorkshopLevel(baseState);

            var def = DefOf(q.FromLevel + 1);
            if (q.Maxed || def == null)
            {
                q.ToLevel = q.FromLevel;
                q.Bonus = BonusOf(q.FromLevel);
                q.BonusVolume = BonusVolumeOf(q.FromLevel);
                q.BonusSlots = BonusSlotsOf(q.FromLevel);
                q.WorkshopOk = true;
                return q;
            }

            q.ToLevel = def.Level;
            q.Bonus = BonusOf(def.Level);
            q.BonusVolume = BonusVolumeOf(def.Level);
            q.BonusSlots = BonusSlotsOf(def.Level);
            q.NeedWorkshopLevel = def.NeedWorkshopLevel;
            q.WorkshopOk = q.WorkshopLevel >= def.NeedWorkshopLevel;
            if (def.Cost != null)
            {
                for (int i = 0; i < def.Cost.Count; i++)
                {
                    var c = def.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                    q.Cost.Add(c);
                    int have = warehouse != null ? warehouse.Count(c.Id) : 0;
                    if (have < c.Count) q.Missing.Add(NameOf(c.Id) + "×" + (c.Count - have) + "（还差）");
                }
            }
            return q;
        }

        public bool TryUpgrade(int level, BaseState baseState, Inventory warehouse, out int newLevel, out string message)
        {
            newLevel = level < 1 ? 1 : level;
            var q = Quote(level, baseState, warehouse);

            if (q.Maxed) { message = "背包已经到顶了（Lv" + MaxLevel + "）"; return false; }
            if (!q.WorkshopOk)
            {
                message = "要先把工作台升到 Lv" + q.NeedWorkshopLevel + "（现在 Lv" + q.WorkshopLevel + "）";
                return false;
            }
            if (warehouse == null) { message = "材料得先放进据点仓库"; return false; }
            if (q.Missing.Count > 0)
            {
                message = "料不够：" + string.Join("、", q.Missing.ToArray());
                return false;
            }

            for (int i = 0; i < q.Cost.Count; i++)
            {
                var c = q.Cost[i];
                if (!warehouse.TryRemove(c.Id, c.Count)) { message = "扣料失败：" + NameOf(c.Id); return false; }
            }

            newLevel = q.ToLevel;
            message = "";
            return true;
        }

        public bool TryBuildCart(BaseState baseState, Inventory warehouse, out string message)
        {
            int wl = WorkshopLevel(baseState);
            if (wl < _cfg.CartNeedWorkshopLevel)
            {
                message = "要先把工作台升到 Lv" + _cfg.CartNeedWorkshopLevel + "（现在 Lv" + wl + "）";
                return false;
            }
            if (warehouse == null) { message = "材料得先放进据点仓库"; return false; }

            var missing = new List<string>();
            for (int i = 0; i < _cfg.CartCost.Count; i++)
            {
                var c = _cfg.CartCost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                int have = warehouse.Count(c.Id);
                if (have < c.Count) missing.Add(NameOf(c.Id) + "×" + (c.Count - have) + "（还差）");
            }
            if (missing.Count > 0) { message = "料不够：" + string.Join("、", missing.ToArray()); return false; }

            for (int i = 0; i < _cfg.CartCost.Count; i++)
            {
                var c = _cfg.CartCost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                if (!warehouse.TryRemove(c.Id, c.Count)) { message = "扣料失败：" + NameOf(c.Id); return false; }
            }

            message = "";
            return true;
        }

        public bool CanSprint(bool cartOut)
        {
            return !(_cfg.CartBlocksSprint && cartOut);
        }

        public float WalkFactor(bool cartOut)
        {
            return cartOut ? CartWalkFactor : 1f;
        }
    }
}

// ============================================================
// 【域】Sim/Upkeep   【锁】L1 未锁定（v25 新建）
// 职责：据点的每日开销。灶台要烧柴才出货，围墙天天掉耐久，掉光就塌。
// 对外接口：IUpkeepSystem
// 规矩：纯 C#（不许 using UnityEngine）；数字全部来自 upkeep.json；
//       只动传进来的 BaseState 和仓库，钱不归它管。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Upkeep
{
    /// 一天的开销账，交给界面层翻成人话
    public class UpkeepDayResult
    {
        public int StoveFuelUsed;     // 烧掉的柴
        public int StoveProduced;     // 做出来的饭
        public int StoveNoFuel;       // 有几台灶没柴熄火
        public int WarehouseFull;     // 做好了没地方放
        public int WallsDecayed;      // 掉耐久的墙
        public int WallsCollapsed;    // 塌掉的墙
        public string FuelName;       // 界面显示用
        public string ProductName;

        // v26 集水器
        public int CollectorFilterUsed;   // 换掉的滤布
        public int CollectorProduced;     // 蓄到的水
        public int CollectorNoFilter;     // 有几台没滤布停了
        public string FilterName;
        public string CollectorProductName;

        // v26 充电站
        public int ChargerFuelUsed;       // 烧掉的料
        public float ChargerCharged;      // 充进去多少电
        public int ChargerNoFuel;         // 没料，没充上
        public int ChargerAway;           // 人在外面，没充上
        public string ChargerFuelName;

        public bool Any
        {
            get
            {
                return StoveFuelUsed > 0 || StoveProduced > 0 || StoveNoFuel > 0 ||
                       WarehouseFull > 0 || WallsDecayed > 0 || WallsCollapsed > 0 ||
                       CollectorFilterUsed > 0 || CollectorProduced > 0 || CollectorNoFilter > 0 ||
                       ChargerFuelUsed > 0 || ChargerCharged > 0f || ChargerNoFuel > 0 || ChargerAway > 0;
            }
        }
    }

    public interface IUpkeepSystem
    {
        UpkeepConfig Cfg { get; }
        /// 这堵墙现在多少耐久（没算过的按上限补齐）
        float DurabilityOf(BuildingInstance inst);
        float MaxDurability { get; }
        /// 一天的开销：烧柴做饭、换布蓄水、充电、围墙折旧、塌墙清场
        /// playerInBase = 这一天人在不在据点（不在，充电站不给充）
        UpkeepDayResult Day(BaseState baseState, Inventory store, PlayerState player, bool playerInBase);
        /// 修一堵墙（用背包里的材料），返回是否修成
        bool Repair(BaseState baseState, int index, Inventory bag, out string msg);
    }

    public class UpkeepSystem : IUpkeepSystem
    {
        readonly UpkeepConfig _cfg;
        readonly BuildingConfig _buildings;

        public UpkeepSystem(UpkeepConfig cfg, BuildingConfig buildings)
        {
            _cfg = cfg ?? new UpkeepConfig();
            _buildings = buildings ?? new BuildingConfig();
        }

        public UpkeepConfig Cfg { get { return _cfg; } }

        public float MaxDurability
        {
            get { return _cfg.WallMaxDurability > 0f ? _cfg.WallMaxDurability : 100f; }
        }

        public float DurabilityOf(BuildingInstance inst)
        {
            if (inst == null) return 0f;
            if (inst.Durability < 0f) inst.Durability = MaxDurability;
            return inst.Durability;
        }

        BuildingDef DefOf(string id)
        {
            if (_buildings.Buildings == null) return null;
            for (int i = 0; i < _buildings.Buildings.Count; i++)
                if (_buildings.Buildings[i] != null && _buildings.Buildings[i].Id == id) return _buildings.Buildings[i];
            return null;
        }

        /// 一台"烧料才出货"的建筑：扣料 → 出货 → 仓满记账。
        /// 灶台和集水器共用这一套，以后再有类似的（发电机之类）直接复用。
        void RunFueled(BaseState baseState, Inventory store, BuildingInstance inst,
                       string fuelId, int fuelPerDay,
                       ref int fuelUsed, ref int produced, ref int noFuel, ref int warehouseFull,
                       out string productId)
        {
            productId = null;

            bool hasFuel = fuelPerDay <= 0 || (store.Count(fuelId) >= fuelPerDay && store.TryRemove(fuelId, fuelPerDay));
            if (!hasFuel)
            {
                if (fuelPerDay > 0) noFuel++;
                return;
            }
            fuelUsed += fuelPerDay;

            var def = DefOf(inst.Id);
            if (def == null || string.IsNullOrEmpty(def.ProducesId) || def.ProducesPerDay <= 0f) return;

            int level = inst.Level < 1 ? 1 : inst.Level;
            int n = (int)(def.ProducesPerDay * level);
            if (n < 1) n = 1;
            productId = def.ProducesId;

            if (store.TryAdd(def.ProducesId, n)) produced += n;
            else warehouseFull++;
        }

        public UpkeepDayResult Day(BaseState baseState, Inventory store, PlayerState player, bool playerInBase)
        {
            var r = new UpkeepDayResult();
            if (baseState == null || store == null) return r;

            string stoveId = string.IsNullOrEmpty(_cfg.StoveBuildingId) ? "stove" : _cfg.StoveBuildingId;
            string fuelId = string.IsNullOrEmpty(_cfg.StoveFuelItemId) ? "wood" : _cfg.StoveFuelItemId;
            int fuelPerStove = _cfg.StoveFuelPerDay < 0 ? 0 : _cfg.StoveFuelPerDay;
            r.FuelName = fuelId;

            // 1) 灶台：有柴才做饭
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var inst = baseState.Buildings[i];
                if (inst == null || inst.Id != stoveId) continue;
                RunFueled(baseState, store, inst, fuelId, fuelPerStove,
                    ref r.StoveFuelUsed, ref r.StoveProduced, ref r.StoveNoFuel, ref r.WarehouseFull,
                    out r.ProductName);
            }

            // 2) v26 集水器：换布才蓄水（网眼堵死就出水为零）
            string collectorId = string.IsNullOrEmpty(_cfg.CollectorBuildingId) ? "water_collector" : _cfg.CollectorBuildingId;
            string filterId = string.IsNullOrEmpty(_cfg.CollectorFilterItemId) ? "cloth" : _cfg.CollectorFilterItemId;
            int filterPerDay = _cfg.CollectorFilterPerDay < 0 ? 0 : _cfg.CollectorFilterPerDay;
            r.FilterName = filterId;

            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var inst = baseState.Buildings[i];
                if (inst == null || inst.Id != collectorId) continue;
                RunFueled(baseState, store, inst, filterId, filterPerDay,
                    ref r.CollectorFilterUsed, ref r.CollectorProduced, ref r.CollectorNoFilter, ref r.WarehouseFull,
                    out r.CollectorProductName);
            }

            // 3) v26 充电站：人在据点才有电（不在就是插着没人的插座）
            string chargerId = string.IsNullOrEmpty(_cfg.ChargerBuildingId) ? "charger" : _cfg.ChargerBuildingId;
            string chargerFuel = string.IsNullOrEmpty(_cfg.ChargerFuelItemId) ? "plastic" : _cfg.ChargerFuelItemId;
            int chargerFuelPerDay = _cfg.ChargerFuelPerDay < 0 ? 0 : _cfg.ChargerFuelPerDay;
            r.ChargerFuelName = chargerFuel;

            BuildingInstance charger = null;
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var inst = baseState.Buildings[i];
                if (inst != null && inst.Id == chargerId) { charger = inst; break; }
            }

            if (charger != null && player != null)
            {
                if (!playerInBase) r.ChargerAway = 1;
                else if (player.FlashlightCharge >= 100f - 0.5f) { /* 电还满，不烧料 */ }
                else if (chargerFuelPerDay > 0 && (store.Count(chargerFuel) < chargerFuelPerDay || !store.TryRemove(chargerFuel, chargerFuelPerDay)))
                    r.ChargerNoFuel = 1;
                else
                {
                    if (chargerFuelPerDay > 0) r.ChargerFuelUsed += chargerFuelPerDay;
                    float add = _cfg.ChargerChargePerDay <= 0f ? 100f : _cfg.ChargerChargePerDay;
                    float before = player.FlashlightCharge;
                    float after = before + add;
                    if (after > 100f) after = 100f;
                    player.ChargeFlashlight(after);
                    r.ChargerCharged = after - before;
                }
            }

            // 2) 围墙：天天掉耐久，掉光就塌（倒着走，删了不影响下标）
            string wallId = string.IsNullOrEmpty(_cfg.WallBuildingId) ? "wall" : _cfg.WallBuildingId;
            float decay = _cfg.WallDecayPerDay < 0f ? 0f : _cfg.WallDecayPerDay;

            for (int i = baseState.Buildings.Count - 1; i >= 0; i--)
            {
                var inst = baseState.Buildings[i];
                if (inst == null || inst.Id != wallId) continue;

                if (inst.Durability < 0f) { inst.Durability = MaxDurability; continue; }  // 第一天只补齐，不扣

                inst.Durability -= decay;
                r.WallsDecayed++;

                if (inst.Durability <= 0f)
                {
                    inst.Durability = 0f;
                    baseState.Buildings.RemoveAt(i);
                    r.WallsCollapsed++;
                }
            }

            return r;
        }

        public bool Repair(BaseState baseState, int index, Inventory bag, out string msg)
        {
            msg = "";
            if (baseState == null || bag == null || index < 0 || index >= baseState.Buildings.Count)
            {
                msg = "没有这堵墙";
                return false;
            }

            var inst = baseState.Buildings[index];
            string wallId = string.IsNullOrEmpty(_cfg.WallBuildingId) ? "wall" : _cfg.WallBuildingId;
            if (inst == null || inst.Id != wallId) { msg = "这个不用修"; return false; }

            if (DurabilityOf(inst) >= MaxDurability) { msg = "还是好的，不用修"; return false; }

            string itemId = string.IsNullOrEmpty(_cfg.WallRepairItemId) ? "part_metal" : _cfg.WallRepairItemId;
            if (bag.Count(itemId) < 1) { msg = "没有修墙材料"; return false; }
            if (!bag.TryRemove(itemId, 1)) { msg = "没有修墙材料"; return false; }

            float add = _cfg.WallRepairPerUnit <= 0f ? 30f : _cfg.WallRepairPerUnit;
            inst.Durability += add;
            if (inst.Durability > MaxDurability) inst.Durability = MaxDurability;
            msg = "修好了：" + (int)inst.Durability + "/" + (int)MaxDurability;
            return true;
        }
    }
}

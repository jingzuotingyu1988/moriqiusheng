// ============================================================
// 【域】Sim/Storage   【锁】L1 未锁定
// 职责：据点仓库。容量来自储物箱（每座 25 公斤 / 40 升 / 12 格，随等级都翻倍），物品在背包与仓库之间搬。
// 对外接口：IStorageSystem
// 规矩：纯 C#（不许 using UnityEngine）；只看配置 + 状态，不碰 UI。
// 说明：多个储物箱算成一个"据点仓库"——玩家不用挨个箱子翻，拆箱时才需要看容量。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;
using Game.Sim.Home;

namespace Game.Sim.Storage
{
    public interface IStorageSystem
    {
        /// 当前总容量（没建储物箱就是 0）
        float CapacityOf(BaseState baseState);
        /// 当前总体积（升）
        float VolumeOf(BaseState baseState);
        /// 当前总格位（种数）
        int SlotsOf(BaseState baseState);
        /// 把容量同步给仓库背包（建/拆/升级储物箱后调一次）
        void SyncCapacity(BaseState baseState, Inventory warehouse);
        /// 从 from 搬到 to，返回实际搬了几件（容量/数量不够就少搬）
        int Move(Inventory from, Inventory to, string itemId, int count);
    }

    public class StorageSystem : IStorageSystem
    {
        readonly Dictionary<string, BuildingDef> _index = new Dictionary<string, BuildingDef>();
        readonly HomeTypeSystem _homeTypes;   // v1.2.5 G2：自建家额外储物

        public StorageSystem(BuildingConfig cfg, HomeTypeSystem homeTypes = null)
        {
            _homeTypes = homeTypes;
            if (cfg == null || cfg.Buildings == null) return;
            for (int i = 0; i < cfg.Buildings.Count; i++)
            {
                var b = cfg.Buildings[i];
                if (b == null || string.IsNullOrEmpty(b.Id) || _index.ContainsKey(b.Id)) continue;
                _index.Add(b.Id, b);
            }
        }

        public BuildingDef DefOf(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return null;
            return _index.TryGetValue(buildingId, out var def) ? def : null;
        }

        /// 一座建筑贡献的体积（升，升级翻倍）
        public float VolumeOfInstance(BuildingInstance inst)
        {
            if (inst == null) return 0f;
            var def = DefOf(inst.Id);
            if (def == null || def.StorageVolume <= 0f) return 0f;
            int level = inst.Level < 1 ? 1 : inst.Level;
            return def.StorageVolume * level;
        }

        /// 一座建筑贡献的格位（种数，升级翻倍）
        public int SlotsOfInstance(BuildingInstance inst)
        {
            if (inst == null) return 0;
            var def = DefOf(inst.Id);
            if (def == null || def.StorageSlots <= 0) return 0;
            int level = inst.Level < 1 ? 1 : inst.Level;
            return def.StorageSlots * level;
        }

        public float VolumeOf(BaseState baseState)
        {
            if (baseState == null) return 0f;
            float sum = HomeSystem.RoomStorageVolumeOf(baseState);   // v1.2.3 E3：房内自带储物
            var ht = _homeTypes != null ? _homeTypes.BuiltType(baseState) : null;   // v1.2.5 G2：自建家储物叠加
            if (ht != null && ht.StorageVolume > 0f) sum += ht.StorageVolume;
            for (int i = 0; i < baseState.Buildings.Count; i++)
                sum += VolumeOfInstance(baseState.Buildings[i]);
            return sum;
        }

        public int SlotsOf(BaseState baseState)
        {
            if (baseState == null) return 0;
            int sum = HomeSystem.RoomStorageSlotsOf(baseState);   // v1.2.3 E3：房内自带储物
            var ht = _homeTypes != null ? _homeTypes.BuiltType(baseState) : null;   // v1.2.5 G2：自建家储物叠加
            if (ht != null && ht.StorageSlots > 0) sum += ht.StorageSlots;
            for (int i = 0; i < baseState.Buildings.Count; i++)
                sum += SlotsOfInstance(baseState.Buildings[i]);
            return sum;
        }

        /// 一座建筑贡献的仓容量（升级翻倍）
        public float CapacityOfInstance(BuildingInstance inst)
        {
            if (inst == null) return 0f;
            var def = DefOf(inst.Id);
            if (def == null || def.StorageCapacity <= 0f) return 0f;
            int level = inst.Level < 1 ? 1 : inst.Level;
            return def.StorageCapacity * level;
        }

        public float CapacityOf(BaseState baseState)
        {
            if (baseState == null) return 0f;
            float sum = HomeSystem.RoomStorageCapacityOf(baseState);   // v1.2.3 E3：房内自带储物
            var ht = _homeTypes != null ? _homeTypes.BuiltType(baseState) : null;   // v1.2.5 G2：自建家储物叠加
            if (ht != null && ht.StorageWeight > 0f) sum += ht.StorageWeight;
            for (int i = 0; i < baseState.Buildings.Count; i++)
                sum += CapacityOfInstance(baseState.Buildings[i]);
            return sum;
        }

        public void SyncCapacity(BaseState baseState, Inventory warehouse)
        {
            if (warehouse == null) return;
            warehouse.MaxWeight = CapacityOf(baseState);
            warehouse.MaxVolume = VolumeOf(baseState);
            warehouse.MaxSlots = SlotsOf(baseState);
        }

        public int Move(Inventory from, Inventory to, string itemId, int count)
        {
            if (from == null || to == null || string.IsNullOrEmpty(itemId) || count <= 0) return 0;

            int have = from.Count(itemId);
            if (have <= 0) return 0;

            int moved = 0;
            int want = count < have ? count : have;
            for (int i = 0; i < want; i++)
            {
                // v0.43：一件一件试——体积 / 格位可能只差一件就装不下了
                if (!to.CanAdd(itemId, 1)) break;
                if (!from.TryRemove(itemId, 1)) break;
                if (!to.TryAdd(itemId, 1))
                {
                    from.TryAdd(itemId, 1);   // 保险：加不进去就退回来，绝不让东西消失
                    break;
                }
                moved++;
            }
            return moved;
        }
    }
}

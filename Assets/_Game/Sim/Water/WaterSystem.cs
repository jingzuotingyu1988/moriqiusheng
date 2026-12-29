// ============================================================
// 【域】Sim/Water   【锁】新建区，未锁定（v1.3.0 水A1）
// 职责：水系统基础口径——哪件是污水、哪件是净水、污水能不能净化、能不能直饮。
// 规矩：纯 C#（不许 using UnityEngine）；物品 id 与净化开关全部来自 water.json / items.json。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Water
{
    public interface IWaterSystem
    {
        string CleanWaterId { get; }
        string DirtyWaterId { get; }
        /// 这件是不是污水
        bool IsDirtyWater(string itemId);
        /// 这件能不能净化成净水（当前只有污水可以）
        bool CanPurify(string itemId);
        /// 这件能不能直接喝（污水不行，只有带口渴恢复的净水类可以）
        bool CanDrinkDirectly(string itemId);
        /// v1.3.0 水A2：每日保底配给——背包和仓库都没有净水时补 1 份到背包；已有就不补
        int TryDailyRation(Inventory bag, Inventory warehouse);
    }

    public class WaterSystem : IWaterSystem
    {
        readonly WaterConfig _cfg;
        readonly Dictionary<string, ItemDef> _items = new Dictionary<string, ItemDef>();

        public WaterSystem(WaterConfig cfg, ItemConfig items)
        {
            _cfg = cfg;
            if (items != null && items.Items != null)
            {
                for (int i = 0; i < items.Items.Count; i++)
                {
                    var d = items.Items[i];
                    if (d != null && !string.IsNullOrEmpty(d.Id)) _items[d.Id] = d;
                }
            }
        }

        public string CleanWaterId
        {
            get { return _cfg != null && !string.IsNullOrEmpty(_cfg.CleanWaterId) ? _cfg.CleanWaterId : "water"; }
        }

        public string DirtyWaterId
        {
            get { return _cfg != null && !string.IsNullOrEmpty(_cfg.DirtyWaterId) ? _cfg.DirtyWaterId : "dirty_water"; }
        }

        public bool IsDirtyWater(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && itemId == DirtyWaterId;
        }

        public bool CanPurify(string itemId)
        {
            return IsDirtyWater(itemId) &&
                   (_cfg == null || _cfg.DirtyWaterPurifiable) &&
                   !string.IsNullOrEmpty(CleanWaterId);
        }

        public bool CanDrinkDirectly(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || IsDirtyWater(itemId)) return false;
            ItemDef d;
            return _items.TryGetValue(itemId, out d) && d != null && d.ThirstRestore > 0f;
        }

        public int TryDailyRation(Inventory bag, Inventory warehouse)
        {
            if (_cfg == null || _cfg.DailyRation <= 0 || bag == null) return 0;
            string id = CleanWaterId;
            if (bag.Count(id) > 0) return 0;
            if (warehouse != null && warehouse.Count(id) > 0) return 0;
            int added = 0;
            for (int i = 0; i < _cfg.DailyRation; i++)
            {
                if (!bag.TryAdd(id, 1)) break;
                added++;
            }
            return added;
        }
    }
}
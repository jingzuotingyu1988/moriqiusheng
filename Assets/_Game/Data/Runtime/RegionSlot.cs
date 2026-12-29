// ============================================================
// 【域】Data/Runtime   【锁】L1 未锁定
// 职责：一片区域在内存里的全部状态（这块地自己的据点、仓库、是否已稳定）。
// 规矩：纯 C#，不引用 UnityEngine；只装数据，不做规则（规则在 Sim/Region）。
// ============================================================
using System;

namespace Game.Data.Runtime
{
    public class RegionSlot
    {
        public string Id;
        public BaseState Base;
        public Inventory Warehouse;
        public bool Cleared;

        public RegionSlot(string id, BaseState baseState, Inventory warehouse)
        {
            Id = id;
            Base = baseState ?? new BaseState();
            Warehouse = warehouse;
            Cleared = false;
        }
    }
}

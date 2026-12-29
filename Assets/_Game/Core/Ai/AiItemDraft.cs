// ============================================================
// 【域】Core/Ai   【锁】L1 未锁定
// 职责：AI 返回的物品草稿结构（只描述"AI 说了什么"，不代表一定能用）。
// 规矩：字段名 = json 键名；这里不做任何校验，校验在 Sim/AiCraft。
// ============================================================
using System;
using System.Collections.Generic;

namespace Game.Core.Ai
{
    [Serializable]
    public class AiItemCost
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class AiItemDraft
    {
        public string name;
        public string category;
        public float weight;
        public List<AiItemCost> cost = new List<AiItemCost>();
    }
}

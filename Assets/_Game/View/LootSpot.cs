// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：搜刮点标记。挂在一个物体上，填好 SpotId，玩家靠近就能搜。
// 注意：SpotId 必须和 loot.json 里的 Id 一致，写错了搜不到东西。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    public class LootSpot : MonoBehaviour
    {
        /// 场上所有搜刮点，供玩家就近查找
        public static readonly List<LootSpot> All = new List<LootSpot>();

        [Header("对应 loot.json 里的 Id")]
        public string SpotId = "residential";

        [Header("提示条上显示的名字")]
        public string DisplayName = "废弃居民楼";

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }
    }
}

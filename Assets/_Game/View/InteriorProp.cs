// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：楼内可交互物的标记——柜子、房门、楼梯、出口。
// 规矩：只记"这是哪一层的第几间"，不带任何掉落规则（规则在 Sim/Loot）。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    public class InteriorProp : MonoBehaviour
    {
        public static readonly List<InteriorProp> All = new List<InteriorProp>();

        /// cabinet / door / stairs / exit
        public string Kind = "cabinet";
        public int Floor = 1;
        public int Index;
        public string DisplayName = "柜子";
        public bool Open;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
    }
}

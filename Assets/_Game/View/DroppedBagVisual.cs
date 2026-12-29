// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：把"地上掉的包"画出来——一个土黄色的包，玩家看得见才能走回去捡。
// 规矩：只按 GameBootstrap 里的 DroppedBags 摆物件，不改数据。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;

namespace Game.View
{
    public static class DroppedBagVisual
    {
        static readonly List<GameObject> _objs = new List<GameObject>();
        static int _lastCount = -1;
        static string _lastIds = "";

        /// 每帧调一次：数量或身份变了才重建，平时一分钱不花
        public static void Sync(GameBootstrap b)
        {
            if (b == null || b.Base == null) return;

            int n = b.Base.DroppedBags.Count;
            string ids = "";
            for (int i = 0; i < n; i++)
            {
                var bag = b.Base.DroppedBags[i];
                if (bag != null) ids += bag.Id + ";";
            }
            if (n == _lastCount && ids == _lastIds) return;
            _lastCount = n;
            _lastIds = ids;

            for (int i = 0; i < _objs.Count; i++)
                if (_objs[i] != null) Object.Destroy(_objs[i]);
            _objs.Clear();

            GameObject holder = GameObject.Find("掉落包");
            if (holder == null) holder = new GameObject("掉落包");

            for (int i = 0; i < n; i++)
            {
                var bag = b.Base.DroppedBags[i];
                if (bag == null) continue;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "包_" + bag.TotalItems;
                go.transform.SetParent(holder.transform, false);
                go.transform.position = new Vector3(bag.X, 0.25f, bag.Z);
                go.transform.localScale = new Vector3(0.7f, 0.5f, 0.5f);
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);   // 别挡路
                _objs.Add(go);
            }
        }
    }
}

// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.6 性能与合批）
// 职责：把一批静态不动的方块/网格合成一张静态批处理，少发 DrawCall。
// 规矩：只管调引擎的 StaticBatchingUtility；不搬动、不删物体、不改颜色。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public static class Batcher
    {
        /// <summary>合批了几次（离线断言用，也方便日志看有没有真的合）。</summary>
        public static int CombineCount;

        /// <summary>对一个根（根下所有静态子物体一起）做静态合批。根为空返回 false。</summary>
        public static bool Combine(GameObject root)
        {
            if (root == null) return false;
            StaticBatchingUtility.Combine(root);
            CombineCount++;
            return true;
        }
    }
}
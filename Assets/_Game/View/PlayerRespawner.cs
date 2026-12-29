// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：复活时把玩家挪到指定位置（Sim 层不许碰 Unity，位置靠事件带过来）。
// ============================================================
using UnityEngine;
using Game.Core.Events;

namespace Game.View
{
    public class PlayerRespawner : MonoBehaviour
    {
        void OnEnable() { EventBus.Subscribe<PlayerRespawnEvent>(OnRespawn); }
        void OnDisable() { EventBus.Unsubscribe<PlayerRespawnEvent>(OnRespawn); }

        void OnRespawn(PlayerRespawnEvent e)
        {
            transform.position = new Vector3(e.X, e.Y, e.Z);
            Debug.Log("[复活] 挪到 (" + e.X.ToString("0") + ", " + e.Z.ToString("0") + ")");
        }
    }
}

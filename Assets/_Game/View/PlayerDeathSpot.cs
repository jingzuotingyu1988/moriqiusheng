// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：死的那一刻，把"死在哪"告诉 GameBootstrap（掉包要掉在死的地方）。
// 规矩：只上报坐标，不结算任何东西。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Events;

namespace Game.View
{
    public class PlayerDeathSpot : MonoBehaviour
    {
        GameBootstrap _b;

        void OnEnable() { EventBus.Subscribe<PlayerDiedEvent>(OnDied); }
        void OnDisable() { EventBus.Unsubscribe<PlayerDiedEvent>(OnDied); }

        void OnDied(PlayerDiedEvent e)
        {
            if (_b == null) _b = GameBootstrap.I;
            if (_b == null) return;
            _b.NoteDeathSpot(transform.position.x, transform.position.z);
        }
    }
}

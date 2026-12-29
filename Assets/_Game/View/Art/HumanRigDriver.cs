// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.2.0 人物与人物卡）
// 职责：给玩家/同伴的六段人形补走路动画——按这一帧实际挪了多远推 HumanRig.Animate。
// 规矩：只看位置变化，不改移动、不碰数据、不挂碰撞；站着不动时腿就停（move01 = 0）。
// 说明：没挂 Rig 就什么也不做；移动卡顿（顿帧）会自动按实际速度缩放摆幅。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public class HumanRigDriver : MonoBehaviour
    {
        [Header("摆腿满速对应的移动速度（米/秒）")]
        public float FullSpeed = 3.5f;

        [HideInInspector] public HumanRig Rig;

        Vector3 _lastPos;
        bool _hasLast;

        void Update()
        {
            if (Rig == null) return;

            if (!_hasLast)
            {
                _lastPos = transform.position;
                _hasLast = true;
            }

            Vector3 d = transform.position - _lastPos;
            d.y = 0f;
            _lastPos = transform.position;

            float dt = Time.deltaTime;
            float speed = dt > 0.0001f ? d.magnitude / dt : 0f;
            float move01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, FullSpeed));

            Rig.Animate(dt, move01, -1f);
        }
    }
}

// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：跟随摄像机（斜俯视 2.5D）。挂在相机上，指向玩家即可。
// 想换成第一人称：把 Distance 设成 0、Height 设成 1.6、把相机放玩家身上，不用改代码。
// ============================================================
using UnityEngine;

namespace Game.View
{
    public class CameraRig : MonoBehaviour
    {
        public Transform Target;

        [Header("相机离玩家多远")]
        public float Distance = 9f;

        [Header("相机多高")]
        public float Height = 9f;

        [Header("跟随柔和度（越大越跟手）")]
        public float FollowLerp = 8f;

        [Header("绕 Y 轴朝向角度")]
        public float Yaw = 45f;

        void LateUpdate()
        {
            if (Target == null) return;

            Quaternion yaw = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 offset = yaw * new Vector3(0f, Height, -Distance);
            Vector3 want = Target.position + offset;

            transform.position = Vector3.Lerp(transform.position, want, FollowLerp * Time.deltaTime);

            Vector3 look = Target.position - transform.position;
            if (look.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(look);
        }
    }
}

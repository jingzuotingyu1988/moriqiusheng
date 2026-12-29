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

        [Header("俯仰角（向下看的角度，15°–75°）")]
        public float Pitch = 45f;

        public const float MinPitch = 15f;
        public const float MaxPitch = 75f;

        void Awake()
        {
            // 相机建好后自动挂上拖屏转视角（空镜头拖动转 Yaw，上下拖调俯仰）
            if (GetComponent<CameraDrag>() == null) gameObject.AddComponent<CameraDrag>();
        }

        /// <summary>CameraDrag 调这里：左右转镜头、上下调俯仰；俯仰夹在 15°–75°。</summary>
        public void AddOrbit(float yawDelta, float pitchDelta)
        {
            Yaw = ((Yaw + yawDelta) % 360f + 360f) % 360f;
            Pitch = Mathf.Clamp(Pitch + pitchDelta, MinPitch, MaxPitch);
        }

        void LateUpdate()
        {
            if (Target == null) return;

            // 以默认 45° 时的斜俯视距离为半径，调俯仰只换角度不拉近拉远
            float radius = Mathf.Sqrt(Distance * Distance + Height * Height);
            float pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);
            float rad = pitch * (Mathf.PI / 180f);
            float horizontal = Mathf.Cos(rad) * radius;
            float vertical = Mathf.Sin(rad) * radius;

            Quaternion yaw = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 offset = yaw * new Vector3(0f, vertical, -horizontal);
            Vector3 want = Target.position + offset;

            transform.position = Vector3.Lerp(transform.position, want, FollowLerp * Time.deltaTime);

            Vector3 look = Target.position - transform.position;
            if (look.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(look);
        }
    }
}

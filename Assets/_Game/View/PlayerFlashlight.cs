// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：手电的"看得见"部分 —— 一盏聚光灯挂在玩家身上，电量低会闪，没电就灭。
// 规矩：本文件不存任何数值（电量在 PlayerState 里），只读 + 表现。
// 输入：T 开/关，R 换电池 —— 只从 InputReader 取键。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Control;

namespace Game.View
{
    public class PlayerFlashlight : MonoBehaviour
    {
        // v1.1.4：真锥形光——外圈散、内圈亮，照出去是一道光柱不是一团光
        public const float OuterAngle = 58f;
        public const float InnerAngle = 24f;
        public const float LightRange = 22f;
        public const float LightIntensity = 3.0f;

        Light _light;
        float _flickerSeed;

        void Start()
        {
            var go = new GameObject("FlashlightLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.16f, 0.28f, 0.3f);
            go.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);

            _light = go.AddComponent<Light>();
            _light.type = LightType.Spot;
            _light.color = new Color(1f, 0.94f, 0.80f);
            _light.intensity = LightIntensity;
            _light.range = LightRange;
            _light.spotAngle = OuterAngle;
            _light.innerSpotAngle = InnerAngle;
            _light.shadows = LightShadows.None;   // 点光源阴影很吃性能，先关
            _light.enabled = false;

            _flickerSeed = Random.value * 10f;
        }

        void Update()
        {
            var b = GameBootstrap.I;
            if (b == null || _light == null) return;

            if (InputReader.FlashlightDown) b.ToggleFlashlight();
            if (InputReader.BatteryDown) b.SwapBattery();

            float charge = b.Player.FlashlightCharge;
            bool on = b.Player.FlashlightOn && charge > 0f;
            _light.enabled = on;
            if (!on) return;

            // 电量低于 20% 开始闪，越低闪得越狠 —— 玩家能"感觉到"快没电了
            if (charge < 20f)
            {
                float k = 1f - charge / 20f;
                float noise = Mathf.PerlinNoise(Time.time * (6f + 14f * k), _flickerSeed);
                _light.intensity = Mathf.Lerp(0.25f, LightIntensity, noise);
            }
            else
            {
                _light.intensity = LightIntensity;
            }
        }
    }
}

// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：昼夜光照。太阳强度、环境光、天空色、雾，全按一天进度平滑过渡。
// 规矩：只读 Clock，不改任何数值；过渡宽度可在 Inspector 上调。
// 说明：视觉全靠打光和雾，跟模型精度无关——这条对写实风格尤其重要。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;

namespace Game.View
{
    public class DayNightLight : MonoBehaviour
    {
        public Light Sun;
        public Camera Cam;

        [Header("太阳强度")]
        public float DayIntensity = 1.15f;
        public float NightIntensity = 0.10f;

        [Header("太阳颜色")]
        public Color DayLightColor = new Color(1f, 0.96f, 0.88f);
        public Color NightLightColor = new Color(0.45f, 0.56f, 0.85f);

        [Header("环境光")]
        public Color DayAmbient = new Color(0.52f, 0.53f, 0.52f);
        public Color NightAmbient = new Color(0.10f, 0.12f, 0.19f);

        [Header("天空色")]
        public Color DaySky = new Color(0.55f, 0.62f, 0.68f);
        public Color NightSky = new Color(0.04f, 0.05f, 0.09f);

        [Header("雾浓度（白天/夜晚）")]
        public float DayFogDensity = 0.004f;
        public float NightFogDensity = 0.030f;

        [Header("过渡宽度（占一天的比例）")]
        public float FadeWidth = 0.05f;

        // v1.1.4：当天进度与昼夜界，交给 Atmosphere 算四时段雾色
        float _progress = 0.5f;
        float _nightEnd = Game.View.Art.Atmosphere.DefaultNightEnd;
        float _nightStart = Game.View.Art.Atmosphere.DefaultNightStart;

        void Start()
        {
            if (Sun == null) Sun = GetComponent<Light>();
            if (Cam == null) Cam = Camera.main;
        }

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Clock == null) return;

            _progress = b.Clock.DayProgress;
            _nightEnd = b.Clock.NightEnd;
            _nightStart = b.Clock.NightStart;

            float night = NightAmount(b.Clock.DayProgress, b.Clock.NightEnd, b.Clock.NightStart, FadeWidth);

            // v0.65：人在楼里就按"天黑"打光——楼内没有天光，只能靠手电（T）
            if (InteriorWorld.Inside) Apply(1f);
            else Apply(night);
        }

        public void Apply(float night)
        {
            night = Mathf.Clamp01(night);

            if (Sun != null)
            {
                Sun.intensity = Mathf.Lerp(DayIntensity, NightIntensity, night);
                Sun.color = Color.Lerp(DayLightColor, NightLightColor, night);
            }

            RenderSettings.ambientLight = Color.Lerp(DayAmbient, NightAmbient, night);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Mathf.Lerp(DayFogDensity, NightFogDensity, night);
            // v1.1.4：雾色跟一天四时段走（清晨冷蓝 → 正午灰白 → 黄昏橙红 → 夜里墨蓝）
            Color sky = Game.View.Art.Atmosphere.FogAt(_progress, _nightEnd, _nightStart);
            RenderSettings.fogColor = sky;

            if (Cam != null)
            {
                Cam.clearFlags = CameraClearFlags.SolidColor;
                Cam.backgroundColor = sky;
            }
        }

        /// 返回 0（大白天）~1（深夜）。黄昏、拂晓各用 fade 宽度过渡。
        public static float NightAmount(float dayProgress, float nightEnd, float nightStart, float fade)
        {
            float p = dayProgress;

            if (fade <= 0.0001f)
                return (p >= nightStart || p < nightEnd) ? 1f : 0f;

            // 拂晓：由夜转昼
            if (p >= nightEnd - fade && p <= nightEnd + fade)
                return 1f - Mathf.InverseLerp(nightEnd - fade, nightEnd + fade, p);

            // 黄昏：由昼转夜
            if (p >= nightStart - fade && p <= nightStart + fade)
                return Mathf.InverseLerp(nightStart - fade, nightStart + fade, p);

            return (p >= nightStart || p < nightEnd) ? 1f : 0f;
        }
    }
}

// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.4 光照与氛围）
// 职责：一天四时段（清晨 / 正午 / 黄昏 / 夜里）的雾色 + 灶口炉口的暖光参数。
// 规矩：纯静态常量 + 纯函数，离线可验；只在 AddWarmLight 里往场景挂一盏灯。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public enum SkyPeriod
    {
        Dawn = 0,   // 清晨
        Day = 1,    // 正午
        Dusk = 2,   // 黄昏
        Night = 3   // 夜里
    }

    public static class Atmosphere
    {
        // 跟 GameClock 的默认值对齐（NightEnd 0.22 / NightStart 0.78）
        public const float DefaultNightEnd = 0.22f;
        public const float DefaultNightStart = 0.78f;

        // 四时段雾色：清晨冷蓝、正午灰白、黄昏橙红、夜里墨蓝
        public static readonly Color DawnFog = new Color(0.50f, 0.55f, 0.68f);
        public static readonly Color DayFog = Palette.FogDay;
        public static readonly Color DuskFog = new Color(0.64f, 0.41f, 0.26f);
        public static readonly Color NightFog = Palette.FogNight;

        // 暖色火光（灶口 / 炉口）
        public const float FireLightIntensity = 2.2f;
        public const float FireLightRange = 6.5f;
        public const float FireLightHeight = 0.9f;
        public const float DawnDuskBlend = 0.04f;   // 时段交界的过渡宽度

        /// <summary>四时段各是什么雾色。</summary>
        public static Color FogOf(SkyPeriod p)
        {
            switch (p)
            {
                case SkyPeriod.Dawn: return DawnFog;
                case SkyPeriod.Dusk: return DuskFog;
                case SkyPeriod.Night: return NightFog;
                default: return DayFog;
            }
        }

        /// <summary>
        /// 按一天进度（0~1）判当前时段：深夜 → 清晨 → 白天 → 黄昏 → 深夜。
        /// nightEnd 是拂晓（约 0.22），nightStart 是黄昏（约 0.78）。
        /// </summary>
        public static SkyPeriod PeriodAt(float dayProgress, float nightEnd, float nightStart)
        {
            float p = Wrap01(dayProgress);
            float dawnEnd = nightEnd + DawnBand();
            float duskStart = nightStart - DuskBand();

            if (p < nightEnd) return SkyPeriod.Night;
            if (p < dawnEnd) return SkyPeriod.Dawn;
            if (p < duskStart) return SkyPeriod.Day;
            if (p < nightStart) return SkyPeriod.Dusk;
            return SkyPeriod.Night;
        }

        static float DawnBand() { return 0.05f; }
        static float DuskBand() { return 0.05f; }

        /// <summary>雾色：按时段平滑过渡（交界处不再一下子跳色）。</summary>
        public static Color FogAt(float dayProgress, float nightEnd, float nightStart)
        {
            float p = Wrap01(dayProgress);
            float blend = DawnDuskBlend;

            // 拂晓前：夜 → 晨
            if (p < nightEnd - blend)
            {
                // 黄昏过后到拂晓前都是夜（含 0 点前后）
                return NightFog;
            }
            if (p < nightEnd)
            {
                float t = Mathf.InverseLerp(nightEnd - blend, nightEnd, p);
                return Color.Lerp(NightFog, DawnFog, t);
            }
            if (p < nightEnd + blend)
            {
                float t = Mathf.InverseLerp(nightEnd, nightEnd + blend, p);
                return Color.Lerp(DawnFog, DayFog, t);
            }

            if (p < nightStart - blend * 2f)
                return DayFog;

            if (p < nightStart - blend)
            {
                float t = Mathf.InverseLerp(nightStart - blend * 2f, nightStart - blend, p);
                return Color.Lerp(DayFog, DuskFog, t);
            }
            if (p < nightStart)
            {
                float t = Mathf.InverseLerp(nightStart - blend, nightStart, p);
                return Color.Lerp(DuskFog, NightFog, t);
            }
            return NightFog;
        }

        /// <summary>在建筑根下挂一盏暖色点光（灶口、炉口夜里能找着）。</summary>
        public static Light AddWarmLight(GameObject parent, Vector3 localPos, float range, float intensity)
        {
            if (parent == null) return null;

            var go = new GameObject("WarmLight");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;

            var l = go.AddComponent<Light>();
            if (l == null) return null;
            l.type = LightType.Point;
            l.color = Palette.Fire;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;   // 点光阴影太贵，手机不开
            return l;
        }

        static float Wrap01(float v)
        {
            if (v >= 1f) v -= (int)v;
            if (v < 0f) v = 0f;
            return v;
        }
    }
}
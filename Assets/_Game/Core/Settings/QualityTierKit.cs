// ============================================================
// 【域】Core   【锁】新建区，未锁定（v1.1.6 画质档位）
// 职责：画质三档（低 / 中 / 高）的数值表和落点：远处可见距离、阴影、灯光数。
// 规矩：纯静态表 + 纯函数；落点只写 UnityEngine.QualitySettings，不碰任何玩法数据。
// ============================================================
using UnityEngine;

namespace Game.Core.Settings
{
    public static class QualityTierKit
    {
        public const int Low = 0;
        public const int Medium = 1;
        public const int High = 2;
        public const int Count = 3;

        public static int Clamp(int q)
        {
            return q < Low ? Low : (q > High ? High : q);
        }

        public static string NameOf(int q)
        {
            switch (Clamp(q))
            {
                case Low: return "低";
                case High: return "高";
                default: return "中";
            }
        }

        /// <summary>远处物件按距离隐藏的门槛（米）：低 40 / 中 60 / 高 80。</summary>
        public static float ViewDistance(int q)
        {
            switch (Clamp(q))
            {
                case Low: return 40f;
                case High: return 80f;
                default: return 60f;
            }
        }

        /// <summary>阴影最远画到多少米（低档直接关阴影 → 0）。</summary>
        public static float ShadowDistance(int q)
        {
            switch (Clamp(q))
            {
                case Low: return 0f;
                case High: return 40f;
                default: return 25f;
            }
        }

        public static bool ShadowsOn(int q)
        {
            return Clamp(q) >= Medium;
        }

        /// <summary>同时点亮几盏点光：低 1 / 中 2 / 高 4。</summary>
        public static int PixelLights(int q)
        {
            switch (Clamp(q))
            {
                case Low: return 1;
                case High: return 4;
                default: return 2;
            }
        }

        /// <summary>把档位落到引擎全局设置上。重复调用安全。</summary>
        public static void Apply(int q)
        {
            q = Clamp(q);
            QualitySettings.shadows = ShadowsOn(q) ? ShadowQuality.HardOnly : ShadowQuality.Disable;
            QualitySettings.shadowDistance = ShadowDistance(q);
            QualitySettings.pixelLightCount = PixelLights(q);
            QualitySettings.lodBias = q == Low ? 0.7f : (q == Medium ? 1f : 1.5f);
        }
    }
}
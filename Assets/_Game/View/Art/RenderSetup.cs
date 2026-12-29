
// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.0 画面基线）
// 职责：一处设定"画面硬件规矩"——雾、环境光、相机远裁、阴影距离。
// 规矩：只用内置管线能力，不引后处理包（手机 + 4G 机器都扛不住）。
//       1.1.0 只做静态基线；雾色跟昼夜走是 1.1.4 的事。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public static class RenderSetup
    {
        public const float FogStart = 28f;
        public const float FogEnd = 78f;
        public const float FarClip = 120f;

        static bool _applied;

        public static bool Applied { get { return _applied; } }

        /// <summary>开雾、压环境光、定远裁。可以重复调用，幂等。</summary>
        public static void Apply(Camera cam)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.FogDay;
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;
            RenderSettings.ambientLight = Palette.Ambient;

            if (cam != null)
            {
                cam.farClipPlane = FarClip;
                cam.backgroundColor = Palette.FogDay;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            _applied = true;
        }

        /// <summary>夜里把雾和底色换掉（1.1.4 会接昼夜，这里先留口子）</summary>
        public static void Night(Camera cam, bool night)
        {
            var c = night ? Palette.FogNight : Palette.FogDay;
            RenderSettings.fogColor = c;
            if (cam != null) cam.backgroundColor = c;
        }
    }
}

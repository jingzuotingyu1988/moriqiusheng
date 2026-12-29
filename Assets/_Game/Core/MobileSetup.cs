// ============================================================
// 【域】Core   【锁】L1 未锁定
// 职责：手机端运行参数——锁横屏、别黑屏、限帧。挂在 GameRoot 上（一键场景会自动挂）。
// 规矩：只管"设备和屏幕"，不碰玩法。竖屏版要改就改这一个文件。
// 说明：v0.66 定的是"只做手机端、横屏"。
// ============================================================
using UnityEngine;

namespace Game.Core
{
    public class MobileSetup : MonoBehaviour
    {
        [Header("锁横屏（手机/平板统一）")]
        public bool Landscape = true;

        [Header("挂机不黑屏")]
        public bool NeverSleep = true;

        [Header("限帧（手机省电，0 = 不限）")]
        public int TargetFrameRate = 60;

        [Header("允许左右横屏都行（关掉 = 只认左边横）")]
        public bool AllowBothSides = true;

        void Awake()
        {
            if (Landscape)
            {
                // AutoRotation 只留左右横，玩家怎么拿都是横的
                Screen.orientation = AllowBothSides ? ScreenOrientation.AutoRotation : ScreenOrientation.LandscapeLeft;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
            }

            if (NeverSleep) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (TargetFrameRate > 0) Application.targetFrameRate = TargetFrameRate;
        }
    }
}

// ============================================================
// 【域】View   【锁】新建区，未锁定（v0.82 人物表现）
// 职责：岗位 id → 他在据点里该往哪儿走、穿什么颜色、走多快。纯查表，不碰场景。
// 规矩：只认 jobs.json 里的岗位 id；不认识的岗位按"待业"处理，绝不乱跑。
// 说明：改岗位表现只改这张表，ResidentView 一行都不用动。
// ============================================================
using UnityEngine;

namespace Game.View
{
    public enum ActKind
    {
        Idle = 0,      // 待业：在火堆边站着
        Guard = 1,     // 守卫：守大门
        Farm = 2,      // 农民：下地
        Workshop = 3,  // 工人：进车间
        Kitchen = 4,   // 伙夫：灶台边
        Market = 5,    // 店员：储物箱边理货
        Scavenge = 6   // 拾荒/伐木：贴着围墙，等出门
    }

    public static class ResidentBrain
    {
        public static ActKind KindOf(string job)
        {
            switch (job)
            {
                case "guard": return ActKind.Guard;
                case "farmer": return ActKind.Farm;
                case "worker":
                case "factory":
                case "steel": return ActKind.Workshop;
                case "cook":
                case "restaurant": return ActKind.Kitchen;
                case "clerk": return ActKind.Market;
                case "gather":
                case "wood": return ActKind.Scavenge;
                default: return ActKind.Idle;
            }
        }

        /// <summary>该待在哪个建筑旁边（空 = 不靠建筑）。</summary>
        public static string AnchorBuilding(ActKind k)
        {
            switch (k)
            {
                case ActKind.Farm: return "farm";
                case ActKind.Workshop: return "workshop";
                case ActKind.Kitchen: return "stove";
                case ActKind.Market: return "storage";
                default: return "";
            }
        }

        /// <summary>衣服颜色（现在整个小人就是这个色）。</summary>
        public static Color SkinOf(ActKind k)
        {
            switch (k)
            {
                case ActKind.Guard: return new Color(0.30f, 0.36f, 0.46f);
                case ActKind.Farm: return new Color(0.52f, 0.44f, 0.26f);
                case ActKind.Workshop: return new Color(0.38f, 0.40f, 0.42f);
                case ActKind.Kitchen: return new Color(0.56f, 0.36f, 0.24f);
                case ActKind.Market: return new Color(0.34f, 0.46f, 0.34f);
                case ActKind.Scavenge: return new Color(0.44f, 0.36f, 0.32f);
                default: return new Color(0.42f, 0.42f, 0.44f);
            }
        }

        /// <summary>在据点里溜达的速度（米/秒）。守卫走得最慢，拾荒的最急。</summary>
        public static float WalkSpeedOf(ActKind k)
        {
            switch (k)
            {
                case ActKind.Guard: return 0.9f;
                case ActKind.Scavenge: return 1.4f;
                case ActKind.Workshop: return 1.1f;
                default: return 1.0f;
            }
        }

        /// <summary>离自己的点最多晃多远（米）。</summary>
        public static float RoamRadiusOf(ActKind k)
        {
            switch (k)
            {
                case ActKind.Guard: return 2.5f;   // 门口小范围来回
                case ActKind.Farm: return 4.0f;    // 地里来回走
                default: return 3.0f;
            }
        }

        public static string LabelOf(ActKind k)
        {
            switch (k)
            {
                case ActKind.Guard: return "守门";
                case ActKind.Farm: return "下地";
                case ActKind.Workshop: return "上工";
                case ActKind.Kitchen: return "做饭";
                case ActKind.Market: return "理货";
                case ActKind.Scavenge: return "准备出门";
                default: return "闲着";
            }
        }
    }
}

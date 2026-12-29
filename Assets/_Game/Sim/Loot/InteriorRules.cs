// ============================================================
// 【域】Sim/Loot   【锁】L1 未锁定
// 职责：进楼搜刮的规则——一栋楼几层、每层几间、楼道堵不堵、顶层有没有好东西。
//       以前所有搜刮点都是"地上一个方块"，按 E 就出货，等于没有室内。
// 规矩：纯 C#；层数/间数只看这个点多远（近点小卖部两层，远点医院五层）。
// 口径：近点 2 层 3 间、中点 3 层 4 间、远点 5 层 6 间；
//       楼层越高越容易被堵（二楼 18%、五楼 48%），堵住的要清障（花时间、可能要撬棍）；
//       顶层有一口箱子（好东西），撬开才算把这栋楼摸透。
// ============================================================
using System;

namespace Game.Sim.Loot
{
    public static class InteriorRules
    {
        public const int NearFloors = 2;
        public const int MidFloors = 3;
        public const int FarFloors = 5;
        public const int NearRooms = 3;
        public const int MidRooms = 4;
        public const int FarRooms = 6;

        /// 单间产出相对"整点一次"的倍率（室内翻得细，但一间没多少）
        public const float RoomYieldMul = 0.45f;
        /// 清一段被堵的楼道要多久（占一天的比例）
        public const float ClearBlockDayCost = 0.04f;
        /// 顶层的箱子：额外给几件好东西
        public const int TopLootCount = 1;

        public static int FloorsOf(float distanceKm)
        {
            if (distanceKm >= 20f) return FarFloors;
            if (distanceKm >= 6f) return MidFloors;
            return NearFloors;
        }

        public static int RoomsOf(float distanceKm)
        {
            if (distanceKm >= 20f) return FarRooms;
            if (distanceKm >= 6f) return MidRooms;
            return NearRooms;
        }

        /// 上楼时这一段楼道被堵的概率（楼层从 1 开始算，越高越堵）
        public static float BlockChance(int floor)
        {
            if (floor <= 1) return 0f;                    // 一楼门总是通的
            float c = 0.08f + 0.10f * (floor - 1);
            return c > 0.55f ? 0.55f : c;
        }

        /// 顶层有没有那口箱子
        public static bool HasTopLoot(int floor, int floors)
        {
            return floors > 0 && floor == floors;
        }

        /// 一句话：这栋楼多大
        public static string ShapeOf(float distanceKm)
        {
            int f = FloorsOf(distanceKm), r = RoomsOf(distanceKm);
            return f + " 层，每层 " + r + " 间";
        }

        // ---- v0.65：室内走廊与房间的尺寸（米）。View 拿这些坐标去摆，Sim 自己不画 ----
        public const float RoomSpacing = 4f;        // 每间房在走廊上占 4 米
        public const float CorridorHalfWidth = 1.5f;// 走廊宽 3 米
        public const float FloorHeight = 3f;        // 层高 3 米
        public const float RoomDepth = 4f;          // 房间进深 4 米
        public const float WallThick = 0.3f;

        /// 走廊多长
        public static float CorridorLength(int rooms)
        {
            if (rooms <= 0) return 4f;
            return rooms * RoomSpacing;
        }

        /// 第 index 间（从 0 数）房中心在走廊方向上的 x
        public static float RoomCenterX(int rooms, int index)
        {
            return -CorridorLength(rooms) * 0.5f + (index + 0.5f) * RoomSpacing;
        }

        /// 房间中心离走廊中线多远（房间里侧）
        public static float RoomCenterZ
        {
            get { return CorridorHalfWidth + RoomDepth * 0.5f; }
        }

        /// 第 index 间房门在走廊边上的位置
        public static float DoorX(int rooms, int index)
        {
            return RoomCenterX(rooms, index);
        }

        /// 出口门在走廊尽头的 x（比走廊短半间，别贴在墙上）
        public static float ExitX(int rooms)
        {
            return -CorridorLength(rooms) * 0.5f - 1.6f;
        }

        /// 楼梯口在走廊另一头的 x
        public static float StairX(int rooms)
        {
            return CorridorLength(rooms) * 0.5f + 1.4f;
        }
    }
}

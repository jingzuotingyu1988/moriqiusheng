// ============================================================
// 【域】Sim/Loot   【锁】L1 未锁定
// 职责：一栋楼的状态机——进了哪层、这层还剩几间没翻、楼道堵不堵、箱子撬没撬。
//       只记状态，产出由 Bootstrap 按 loot.json 抽。
// 规矩：纯 C#，不碰 UnityEngine；可 JSON 化（存档写位图）。
// ============================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace Game.Sim.Loot
{
    [Serializable]
    public class InteriorRoom
    {
        public int Floor;
        public int Index;
        public bool Searched;
        public bool Blocked;
        public bool TopLoot;
        public bool Opened;
    }

    [Serializable]
    public class InteriorMap
    {
        public string SpotId;
        public float DistanceKm;
        public int Floors;
        public int RoomsPerFloor;
        public int FloorNow = 1;
        public List<InteriorRoom> Rooms = new List<InteriorRoom>();

        public InteriorRoom Room(int floor, int index)
        {
            for (int i = 0; i < Rooms.Count; i++)
                if (Rooms[i].Floor == floor && Rooms[i].Index == index) return Rooms[i];
            return null;
        }

        public int LeftOnFloor(int floor)
        {
            int n = 0;
            for (int i = 0; i < Rooms.Count; i++)
                if (Rooms[i].Floor == floor && !Rooms[i].Searched) n++;
            return n;
        }

        public int TotalLeft
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Rooms.Count; i++) if (!Rooms[i].Searched) n++;
                return n;
            }
        }

        public int TotalRooms { get { return Rooms.Count; } }

        public bool AllDone { get { return TotalLeft == 0; } }
    }

    public class InteriorSystem
    {
        public InteriorMap Build(string spotId, float distanceKm, Func<float> rnd)
        {
            int floors = InteriorRules.FloorsOf(distanceKm);
            int rooms = InteriorRules.RoomsOf(distanceKm);
            var m = new InteriorMap
            {
                SpotId = spotId, DistanceKm = distanceKm,
                Floors = floors, RoomsPerFloor = rooms, FloorNow = 1
            };
            for (int f = 1; f <= floors; f++)
            {
                float pc = InteriorRules.BlockChance(f);
                bool blocked = f > 1 && rnd != null && rnd() < pc;
                for (int r = 0; r < rooms; r++)
                {
                    // 楼道堵了，这一层的门都推不开（要清障）
                    m.Rooms.Add(new InteriorRoom
                    {
                        Floor = f, Index = r, Searched = false,
                        Blocked = blocked,
                        TopLoot = InteriorRules.HasTopLoot(f, floors) && r == rooms - 1
                    });
                }
            }
            return m;
        }

        public bool FloorBlocked(InteriorMap m, int floor)
        {
            if (m == null) return false;
            for (int i = 0; i < m.Rooms.Count; i++)
                if (m.Rooms[i].Floor == floor && m.Rooms[i].Blocked) return true;
            return false;
        }

        public void ClearBlock(InteriorMap m, int floor)
        {
            if (m == null) return;
            for (int i = 0; i < m.Rooms.Count; i++)
                if (m.Rooms[i].Floor == floor) m.Rooms[i].Blocked = false;
        }

        public bool GoFloor(InteriorMap m, int floor)
        {
            if (m == null || floor < 1 || floor > m.Floors) return false;
            if (FloorBlocked(m, floor)) return false;
            m.FloorNow = floor;
            return true;
        }

        public InteriorRoom NextRoom(InteriorMap m)
        {
            if (m == null) return null;
            int f = m.FloorNow;
            for (int i = 0; i < m.Rooms.Count; i++)
            {
                var r = m.Rooms[i];
                if (r.Floor == f && !r.Searched) return r;
            }
            return null;
        }

        public bool MarkSearched(InteriorMap m, InteriorRoom room)
        {
            if (m == null || room == null) return false;
            room.Searched = true;
            if (room.TopLoot) room.Opened = true;
            return true;
        }

        /// 存档：按楼层/房间顺序写 0/1 与 B（堵）
        public string ToBits(InteriorMap m)
        {
            if (m == null) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < m.Rooms.Count; i++)
            {
                sb.Append(m.Rooms[i].Searched ? '1' : '0');
                sb.Append(m.Rooms[i].Blocked ? 'b' : '-');
                sb.Append(m.Rooms[i].Opened ? 'o' : '-');
            }
            return sb.ToString();
        }

        public void LoadBits(InteriorMap m, string bits)
        {
            if (m == null || string.IsNullOrEmpty(bits)) return;
            if (bits.Length != m.Rooms.Count * 3) return;
            for (int i = 0; i < m.Rooms.Count; i++)
            {
                m.Rooms[i].Searched = bits[i * 3] == '1';
                m.Rooms[i].Blocked = bits[i * 3 + 1] == 'b';
                m.Rooms[i].Opened = bits[i * 3 + 2] == 'o';
            }
        }

        /// 一句话：现在在几层、这层还剩几间
        public string Describe(InteriorMap m)
        {
            if (m == null) return "不在楼里";
            int left = m.LeftOnFloor(m.FloorNow);
            string s = m.FloorNow + "/" + m.Floors + " 层，这层还剩 " + left + " 间";
            if (FloorBlocked(m, m.FloorNow)) s += "（楼道被杂物堵死）";
            if (m.AllDone) s += "｜这栋翻干净了";
            return s;
        }
    }
}

// ============================================================
// 【域】Sim/Home   【锁】新建区，未锁定（v1.2.3 E2 前期占楼）
// 职责：从北岸废城 3 栋候选楼里选一栋，占一楼 1 号房并设为据点。
// 规矩：纯 C#，不碰 UnityEngine；只读写 BaseState 里的家状态，不碰存档文件与 UI。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Home
{
    public class HomeSystem
    {
        /// <summary>候选楼列表（没配返回空表）</summary>
        public List<HomeCandidateDef> CandidatesOf(RegionDef region)
        {
            if (region == null || region.HomeCandidates == null) return new List<HomeCandidateDef>();
            return region.HomeCandidates;
        }

        public HomeCandidateDef FindCandidate(RegionDef region, string candidateId)
        {
            if (region == null || region.HomeCandidates == null || string.IsNullOrEmpty(candidateId)) return null;
            for (int i = 0; i < region.HomeCandidates.Count; i++)
            {
                var c = region.HomeCandidates[i];
                if (c != null && c.Id == candidateId) return c;
            }
            return null;
        }

        public RegionSpotDef FindSpot(RegionDef region, string spotId)
        {
            if (region == null || region.Spots == null || string.IsNullOrEmpty(spotId)) return null;
            for (int i = 0; i < region.Spots.Count; i++)
            {
                var s = region.Spots[i];
                if (s != null && s.SpotId == spotId) return s;
            }
            return null;
        }

        /// <summary>能不能占这栋楼（区域、状态、候选是否有效、是否已有家）</summary>
        public bool CanOccupy(RegionDef region, BaseState state, string candidateId, out string why)
        {
            why = "";
            if (region == null || state == null) { why = "没有可用的区域"; return false; }
            if (state.HomeSet) { why = "已经有据点了，不能换"; return false; }
            var c = FindCandidate(region, candidateId);
            if (c == null) { why = "没这栋候选楼"; return false; }
            if (FindSpot(region, c.SpotId) == null) { why = "这栋楼不在这片区域里"; return false; }
            return true;
        }

        /// <summary>选楼 → 占一楼 1 号房 → 设为据点；成功写进 BaseState，返回给玩家的一句话</summary>
        public bool Occupy(RegionDef region, BaseState state, string candidateId, out string message)
        {
            if (!CanOccupy(region, state, candidateId, out message)) return false;
            var c = FindCandidate(region, candidateId);

            state.HomeCandidateId = c.Id;
            state.HomeFloor = 1;
            state.HomeRoom = 0;
            state.HomeSet = true;

            message = "已占下「" + c.Name + "」一楼 1 号房，并设为据点";
            return true;
        }

        /// <summary>当前家的说明（没占楼返回空字符串）</summary>
        public string Describe(RegionDef region, BaseState state)
        {
            if (state == null || !state.HomeSet || string.IsNullOrEmpty(state.HomeCandidateId)) return "";
            var c = FindCandidate(region, state.HomeCandidateId);
            string name = c != null && !string.IsNullOrEmpty(c.Name) ? c.Name : "已占的楼";
            string trait = c != null && !string.IsNullOrEmpty(c.Trait) ? " · " + c.Trait : "";
            int room = state.HomeRoom < 0 ? 0 : state.HomeRoom;
            return name + trait + " · " + state.HomeFloor + " 楼 " + (room + 1) + " 号房（已设为据点）";
        }
    }
}
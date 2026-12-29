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

        // ---------------- v1.2.3 E3：房内功能（睡 / 煤气炉做饭 / 储物） ----------------

        public const float RoomStorageCapacity = 25f;
        public const float RoomStorageVolume = 40f;
        public const int RoomStorageSlots = 12;

        public static float RoomStorageCapacityOf(BaseState state)
        {
            return state != null && state.HomeSet ? RoomStorageCapacity : 0f;
        }

        public static float RoomStorageVolumeOf(BaseState state)
        {
            return state != null && state.HomeSet ? RoomStorageVolume : 0f;
        }

        public static int RoomStorageSlotsOf(BaseState state)
        {
            return state != null && state.HomeSet ? RoomStorageSlots : 0;
        }

        /// <summary>房内有什么、能做什么（没占楼返回空字符串）；bedName 为空按默认地铺</summary>
        public string DescribeRoom(BaseState state, string bedName = null)
        {
            if (state == null || !state.HomeSet) return "";
            string bed = string.IsNullOrEmpty(bedName) ? "地铺" : bedName;
            return "房内：" + bed + "能睡 · 煤气炉（木板×1 → 罐头×1） · 储物 "
                 + RoomStorageCapacity.ToString("0") + " 公斤 / "
                 + RoomStorageVolume.ToString("0") + " 升 / "
                 + RoomStorageSlots + " 格";
        }

        /// <summary>
        /// 煤气炉做一份饭：木板先扣仓库、不够再从背包补，罐头放进仓库。
        /// 没家、缺料、仓库放不下都会回一句人话，且不扣料。
        /// </summary>
        public bool TryCook(BaseState state, Inventory bag, Inventory store,
                            string fuelId, int fuelCost, string foodId, int foodCount, out string message)
        {
            message = "";
            if (state == null || !state.HomeSet) { message = "还没有家，先选楼占间房"; return false; }
            if (store == null) { message = "房内仓库没准备好"; return false; }
            if (string.IsNullOrEmpty(fuelId) || fuelCost <= 0 || string.IsNullOrEmpty(foodId) || foodCount <= 0)
            { message = "煤气炉配置不对"; return false; }

            int inStore = store.Count(fuelId);
            int fromStore = inStore >= fuelCost ? fuelCost : inStore;
            int fromBag = fuelCost - fromStore;
            int inBag = bag != null ? bag.Count(fuelId) : 0;
            if (inBag < fromBag)
            { message = "煤气炉缺料：要木板×" + fuelCost; return false; }

            if (fromStore > 0 && !store.TryRemove(fuelId, fromStore)) { message = "扣料失败"; return false; }
            if (fromBag > 0 && !bag.TryRemove(fuelId, fromBag))
            {
                if (fromStore > 0) store.TryAdd(fuelId, fromStore);
                message = "扣料失败"; return false;
            }

            if (!store.TryAdd(foodId, foodCount))
            {
                if (fromBag > 0) bag.TryAdd(fuelId, fromBag);
                if (fromStore > 0) store.TryAdd(fuelId, fromStore);
                message = "房内仓库满了，做好的罐头没地方放"; return false;
            }

            message = "煤气炉做好了：罐头×" + foodCount + "（放进房内仓库）";
            return true;
        }
    }
}
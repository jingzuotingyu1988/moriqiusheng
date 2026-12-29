// ============================================================
// 【域】Data/Runtime   【锁】L1 未锁定
// 职责：据点状态（建筑、居民）。只存状态，不写规则——规则在 Sim 域。
// 纯 C#，不引用 UnityEngine。
// ============================================================
using System.Collections.Generic;
using Game.Core.Save;

namespace Game.Data.Runtime
{
    public class Resident
    {
        public string Name;
        public string Job;     // 岗位 id，见 jobs.json
        public float Skill;    // 天赋 0.8 / 1.0 / 1.2，收编时抽一次

        // v10：入职考核评出来的岗位等级（1 临时工 / 2 / 3），影响工资与营业额
        public int Tier = 1;

        // v10：怠工倍率。欠薪太久会被 WageSystem 压到 0.5；正常是 1
        public float Efficiency = 1f;

        // v11：工龄天数。干得越久工资越高（有上限），待业不算工龄
        public int DaysWorked;

        // v12：等级与成长
        public int Level = 1;
        public int Exp;                 // 当前等级里攒了多少
        public int SkillPoints;         // 每升一级给 1 点，用来学技能
        public string Trait = "";       // 天生天赋 id（growth.json）
        public readonly List<string> Learned = new List<string>();   // 学过的技能 id

        // v12：算好的乘数（由 GrowthSystem 写，产出/工资/营业额读）
        public float PowerFactor = 1f;   // 产出乘数（等级 + 天赋 + 技能）

        // v29：人心 0–100（-1 = 老档没记过，读档后按起点补）
        public float Morale = -1f;

        // v1.0.4：疲劳 0~100。-1 = 新招进来还没结过账，按 0 算
        public float Fatigue = -1f;

        // v1.0.5：还要放几天假；上次加薪是哪一天（-1 = 没加过）
        public int RestDays = -1;
        public int LastRaiseDay = -1;

        // v1.0.7：是不是区长（同一时间只有一个）
        public bool IsMayor;
        public float MoralePower = 1f;   // 人心折出来的产出乘子（由 MoraleSystem 写，产出读）
        public float IncomeFactor = 1f;  // 营业额乘数
        public float WageFactor = 1f;    // 工资乘数（<1 = 要价低）

        public Resident(string name, string job, float skill, int tier = 1)
        {
            Name = name;
            Job = job;
            Skill = skill <= 0f ? 1f : skill;
            Tier = tier < 1 ? 1 : tier;
            Efficiency = 1f;
            Level = 1;
            PowerFactor = 1f;
            IncomeFactor = 1f;
            WageFactor = 1f;
        }
    }

    /// 场上的一座建筑：什么 + 在哪
    /// 一支在外面跑的采集队（v23）
    public class ExpeditionState
    {
        public string SpotId;
        public string RegionId;
        public int DaysLeft;
        public List<string> Members = new List<string>();

        // v33：用什么车（空 = 步行）、这趟已经带回多少公斤（超载就丢野外）
        public string VehicleId = "";
        public float CarriedWeight;
        // v0.43：这趟已经装了什么（算车斗容积要用：30 块木板 30 公斤但 51 升，塞不进 40 升板车）
        public readonly List<KeyValuePair<string, int>> CarriedItems = new List<KeyValuePair<string, int>>();

        // v34：这趟要跑的公里数（界面显示"这趟要 99 公里"用）
        public float TripKm;

        public bool HasVehicle { get { return !string.IsNullOrEmpty(VehicleId); } }
    }

    /// v39：死在野外掉下来的包。掉在哪里就躺在哪里，走回去能捡。
    public class DroppedBag
    {
        public string Id;
        public float X;
        public float Z;
        public int Day;
        public readonly List<KeyValuePair<string, int>> Items = new List<KeyValuePair<string, int>>();

        public DroppedBag(string id, float x, float z, int day)
        {
            Id = id; X = x; Z = z; Day = day;
        }

        public int TotalItems
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Items.Count; i++) n += Items[i].Value;
                return n;
            }
        }

        public int Kinds { get { return Items.Count; } }
    }

    public class BuildingInstance
    {
        public string Id;
        public float X;
        public float Z;
        public int Level;     // 1 = 刚建成，最高见 buildings.json 的 MaxLevel

        /// v21：农田专用。-1 = 空着没播，>=0 = 播种那天是第几天
        public int FarmDay = -1;

        /// v22：车间专用。正在做的配方 id（空 = 没订单）和还剩几件
        public string WorkRecipe = "";
        public int WorkLeft;

        /// v25：耐久（围墙会烂）。-1 = 还没算过，第一次日结按上限补齐
        public float Durability = -1f;

        public BuildingInstance(string id, float x, float z, int level = 1)
        {
            Id = id; X = x; Z = z;
            Level = level < 1 ? 1 : level;
        }
    }

    public class BaseState
    {
        public readonly List<BuildingInstance> Buildings = new List<BuildingInstance>();
        public readonly List<Resident> Residents = new List<Resident>();
        /// v23：在外面跑采集队的队伍
        public readonly List<ExpeditionState> Expeditions = new List<ExpeditionState>();

        /// v39：死在野外掉的包（掉在哪躺哪）
        public readonly List<DroppedBag> DroppedBags = new List<DroppedBag>();

        /// v1.2.3 E2：前期占楼的家（哪栋候选楼、几楼几号房、是否已设为据点）
        public string HomeCandidateId = "";
        public int HomeFloor = 1;
        public int HomeRoom = -1;
        public bool HomeSet;

        // v1.2.3 E4：楼体修复完成状态（Tier 空 = 未修；Style 是选的外观序号）
        public string HomeDoorTier = "";
        public int HomeDoorStyle;
        public string HomeWindowTier = "";
        public int HomeWindowStyle;
        public string HomeFloorTier = "";
        public int HomeFloorStyle;
        public string HomeLightTier = "";
        public int HomeLightStyle;
        public string HomeBedTier = "";
        public int HomeBedStyle;

        // v1.2.3 E4：正在修的部位（Part 空 = 没在修；Remaining 为现实秒）
        public string HomeRepairPart = "";
        public string HomeRepairTier = "";
        public int HomeRepairStyle;
        public float HomeRepairRemaining;

        // v1.2.3 E5：全修队列表（元素为 "部位|档位|款式序号"，第一条是下一块要修的；当前正在修的不在表里）
        public readonly List<string> HomeRepairQueue = new List<string>();

        // v1.2.5 G2：后期自建家类型（空 = 还没自建；公寓/仓库/医院/加油站/地堡）
        public string HomeTypeId = "";

        /// 这个人是不是在外面（岗位产出要跳过）
        public bool IsAway(string residentName)
        {
            if (string.IsNullOrEmpty(residentName)) return false;
            for (int i = 0; i < Expeditions.Count; i++)
            {
                var e = Expeditions[i];
                if (e == null || e.Members == null) continue;
                for (int k = 0; k < e.Members.Count; k++)
                    if (e.Members[k] == residentName) return true;
            }
            return false;
        }

        public int CountBuilding(string buildingId)
        {
            int n = 0;
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].Id == buildingId) n++;
            return n;
        }

        public int DistinctBuildingTypes
        {
            get
            {
                var set = new HashSet<string>();
                for (int i = 0; i < Buildings.Count; i++) set.Add(Buildings[i].Id);
                return set.Count;
            }
        }

        public void Clear()
        {
            Buildings.Clear();
            Residents.Clear();
            Expeditions.Clear();
            HomeCandidateId = "";
            HomeFloor = 1;
            HomeRoom = -1;
            HomeSet = false;
            HomeDoorTier = "";
            HomeDoorStyle = 0;
            HomeWindowTier = "";
            HomeWindowStyle = 0;
            HomeFloorTier = "";
            HomeFloorStyle = 0;
            HomeLightTier = "";
            HomeLightStyle = 0;
            HomeBedTier = "";
            HomeBedStyle = 0;
            HomeRepairPart = "";
            HomeRepairTier = "";
            HomeRepairStyle = 0;
            HomeRepairRemaining = 0f;
            HomeRepairQueue.Clear();
            HomeTypeId = "";
        }

        public void LoadFrom(SaveData data)
        {
            if (data == null) { Clear(); return; }
            LoadFrom(data.BuildingList, data.Residents, data.Expeditions);
        }

        /// 区域存档用的重载（v9 起每片区域各存各的）
        public void LoadFrom(List<BuildingData> buildingList, List<ResidentData> residents)
        {
            LoadFrom(buildingList, residents, null);
        }

        public void LoadFrom(List<BuildingData> buildingList, List<ResidentData> residents,
                             List<ExpeditionData> expeditions)
        {
            Clear();

            if (buildingList != null)
                for (int i = 0; i < buildingList.Count; i++)
                {
                    var bd = buildingList[i];
                    if (bd == null || string.IsNullOrEmpty(bd.Id)) continue;
                    var inst = new BuildingInstance(bd.Id, bd.X, bd.Z, bd.Level < 1 ? 1 : bd.Level);
                    inst.FarmDay = bd.FarmDay < -1 ? -1 : bd.FarmDay;   // v13 农田
                    inst.WorkRecipe = bd.WorkRecipe ?? "";              // v14 车间订单
                    inst.WorkLeft = bd.WorkLeft < 0 ? 0 : bd.WorkLeft;
                    inst.Durability = bd.Durability;                    // v17 耐久（-1 = 没记过）
                    Buildings.Add(inst);
                }

            if (expeditions != null)
                for (int i = 0; i < expeditions.Count; i++)
                {
                    var ed = expeditions[i];
                    if (ed == null || string.IsNullOrEmpty(ed.SpotId) || ed.Members == null || ed.Members.Count == 0) continue;
                    var one = new ExpeditionState
                    {
                        SpotId = ed.SpotId,
                        RegionId = ed.RegionId ?? "",
                        DaysLeft = ed.DaysLeft < 1 ? 1 : ed.DaysLeft,   // v33：车与已带回重量
                        VehicleId = ed.VehicleId ?? "",
                        CarriedWeight = ed.CarriedWeight < 0f ? 0f : ed.CarriedWeight,
                        TripKm = ed.TripKm < 0f ? 0f : ed.TripKm
                    };
                    // v0.43：老档没有已装清单，空的（重量照旧认，只是体积从头攒）
                    if (ed.CarriedItems != null)
                        for (int k = 0; k < ed.CarriedItems.Count; k++)
                        {
                            var it = ed.CarriedItems[k];
                            if (it != null && !string.IsNullOrEmpty(it.Id) && it.Count > 0)
                                one.CarriedItems.Add(new KeyValuePair<string, int>(it.Id, it.Count));
                        }
                    for (int k = 0; k < ed.Members.Count; k++)
                        if (!string.IsNullOrEmpty(ed.Members[k])) one.Members.Add(ed.Members[k]);
                    Expeditions.Add(one);
                }

            if (residents != null)
                for (int i = 0; i < residents.Count; i++)
                {
                    var r = residents[i];
                    if (r == null) continue;
                    var one = new Resident(r.Name, r.Job, r.Skill <= 0f ? 1f : r.Skill, r.Tier < 1 ? 1 : r.Tier);
                    one.DaysWorked = r.DaysWorked < 0 ? 0 : r.DaysWorked;
                    one.Level = r.Level < 1 ? 1 : r.Level;
                    one.Exp = r.Exp < 0 ? 0 : r.Exp;
                    one.SkillPoints = r.SkillPoints < 0 ? 0 : r.SkillPoints;
                    one.Trait = r.Trait;
                    one.Morale = r.Morale < 0f ? -1f : r.Morale;
                    one.Fatigue = r.Fatigue < 0f ? 0f : r.Fatigue;
                    one.RestDays = r.RestDays < 0 ? 0 : r.RestDays;
                    one.LastRaiseDay = r.LastRaiseDay < 0 ? -1 : r.LastRaiseDay;
                    one.IsMayor = r.IsMayor;
                    if (r.Learned != null)
                        for (int q = 0; q < r.Learned.Count; q++)
                            if (!string.IsNullOrEmpty(r.Learned[q])) one.Learned.Add(r.Learned[q]);
                    Residents.Add(one);
                }
        }
    }
}

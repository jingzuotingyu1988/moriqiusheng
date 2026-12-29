// ============================================================
// 【域】Sim/Colony   【锁】L1 未锁定
// 职责：居民、岗位、居民产出、口粮消耗、区域通关判定。
// 对外接口：IColonySystem
// 说明：建筑按「座 × 等级」产出；居民按「岗位 × 技能」产出。
//       待业的人只吃饭不干活——这是这一版故意留的惩罚。
// 规矩：纯 C#（不许 using UnityEngine）；岗位数值全部来自 jobs.json；
//       这里不知道物品中文名，日报用事件抛给界面层翻译。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Core.Events;
using Game.Data.Runtime;

namespace Game.Sim.Colony
{
    public interface IColonySystem
    {
        bool AddResident(BaseState baseState, string name, string job);
        /// 收编：随机抽一次技能（0.8 / 1.0 / 1.2）
        bool Recruit(BaseState baseState, string name, string defaultJob);
        ResidentJobDef JobDef(string jobId);
        List<ResidentJobDef> AllJobs { get; }
        /// 换下一个岗位
        string NextJob(string jobId);
        /// v30：这个岗位现在几个人
        int CountInJob(BaseState baseState, string jobId);
        /// v30：直接派工（公告板用）。上班岗位要考核，这里不许绕过
        bool AssignJob(BaseState baseState, int index, string jobId);
        /// 一名居民每天干出多少件（产量 >0 时至少 1 件）
        int OutputOf(Resident resident, out string itemId);
        int IdleCount(BaseState baseState);
        int GuardCount(BaseState baseState);
        void Tick(float deltaSeconds, BaseState baseState, Inventory store);
        float FoodDaysLeft(BaseState baseState, Inventory store);
        bool IsRegionCleared(BaseState baseState, Inventory store, int needResidents, int needBuildingTypes, float needFoodDays);
        /// v25：这些建筑不在这里自动产出（灶台要烧柴、集水器要换布，产出归 UpkeepSystem）
        List<string> NoAutoProduceBuildingIds { get; set; }
    }

    public class ColonySystem : IColonySystem
    {
        public const string FoodId = "canned_food";   // 兜底：配置没写粮食清单时只吃罐头
        public const string JobIdle = "idle";
        public const string JobGuard = "guard";

        /// 一天多少秒，由 GameBootstrap 从 GameClock 同步过来
        public float DayLengthSeconds = 1800f;   // v36：跟 GameClock 保持一致（现实 30 分钟一天）

        /// v25/v26：这些建筑不在这里自动产出（灶台要烧柴、集水器要换布，产出归 UpkeepSystem）
        public List<string> NoAutoProduceBuildingIds { get; set; } = new List<string> { "stove", "water_collector" };

        readonly BuildingConfig _buildingCfg;
        readonly List<string> _foodIds = new List<string>();
        readonly List<ResidentJobDef> _jobs = new List<ResidentJobDef>();
        readonly Random _rng = new Random();

        float _dayFraction;

        public ColonySystem(BuildingConfig buildingCfg, ColonyConfig colonyCfg)
        {
            _buildingCfg = buildingCfg ?? new BuildingConfig();
            if (colonyCfg != null && colonyCfg.Jobs != null) _jobs.AddRange(colonyCfg.Jobs);

            // v21：粮食清单来自 jobs.json（FoodIds），没写就退回只吃罐头
            if (colonyCfg != null && colonyCfg.FoodIds != null && colonyCfg.FoodIds.Count > 0)
            {
                for (int i = 0; i < colonyCfg.FoodIds.Count; i++)
                    if (!string.IsNullOrEmpty(colonyCfg.FoodIds[i])) _foodIds.Add(colonyCfg.FoodIds[i]);
            }
            if (_foodIds.Count == 0) _foodIds.Add(FoodId);
        }

        // ---------------- 岗位 ----------------

        public List<ResidentJobDef> AllJobs { get { return _jobs; } }

        public ResidentJobDef JobDef(string jobId)
        {
            if (string.IsNullOrEmpty(jobId)) return null;
            for (int i = 0; i < _jobs.Count; i++)
                if (_jobs[i] != null && _jobs[i].Id == jobId) return _jobs[i];
            return null;
        }

        public string NextJob(string jobId)
        {
            if (_jobs.Count == 0) return JobIdle;

            int cur = -1;
            for (int i = 0; i < _jobs.Count; i++)
                if (_jobs[i].Id == jobId) { cur = i; break; }

            // 只循环"不用考核"的岗位：上班岗位必须去集市页考核上岗，不能白嫖
            for (int step = 1; step <= _jobs.Count; step++)
            {
                var def = _jobs[(cur + step) % _jobs.Count];
                if (def == null) continue;
                if (!string.IsNullOrEmpty(def.TestTag)) continue;
                return def.Id;
            }
            return JobIdle;
        }

        public int CountInJob(BaseState baseState, string jobId)
        {
            if (baseState == null || string.IsNullOrEmpty(jobId)) return 0;
            int n = 0;
            for (int i = 0; i < baseState.Residents.Count; i++)
                if (baseState.Residents[i].Job == jobId) n++;
            return n;
        }

        public bool AssignJob(BaseState baseState, int index, string jobId)
        {
            if (baseState == null || index < 0 || index >= baseState.Residents.Count) return false;
            var def = JobDef(jobId);
            if (def == null) return false;
            // 上班岗位必须先考核通过（JobTestSystem 会改 Job），这里直接派就绕过去了，得挡住
            if (!string.IsNullOrEmpty(def.TestTag)) return false;
            baseState.Residents[index].Job = def.Id;
            return true;
        }

        // ---------------- 居民 ----------------

        public bool AddResident(BaseState baseState, string name, string job)
        {
            if (baseState == null || string.IsNullOrEmpty(name)) return false;
            baseState.Residents.Add(new Resident(name, job, 1f));
            return true;
        }

        public bool Recruit(BaseState baseState, string name, string defaultJob)
        {
            if (baseState == null || string.IsNullOrEmpty(name)) return false;

            // 技能：0.8（30%）/ 1.0（50%）/ 1.2（20%）
            double roll = _rng.NextDouble();
            float skill = roll < 0.3 ? 0.8f : (roll < 0.8 ? 1.0f : 1.2f);

            string job = string.IsNullOrEmpty(defaultJob) ? "gather" : defaultJob;
            baseState.Residents.Add(new Resident(name, job, skill));
            return true;
        }

        public int OutputOf(Resident resident, out string itemId)
        {
            itemId = null;
            if (resident == null) return 0;

            var def = JobDef(resident.Job);
            if (def == null || string.IsNullOrEmpty(def.ProducesId) || def.ProducesPerDay <= 0f) return 0;

            itemId = def.ProducesId;
            float skill = resident.Skill <= 0f ? 1f : resident.Skill;
            float eff = resident.Efficiency <= 0f ? 1f : resident.Efficiency;   // v10：怠工减半
            float power = resident.PowerFactor <= 0f ? 1f : resident.PowerFactor; // v12：等级 / 天赋 / 技能
            float morale = resident.MoralePower <= 0f ? 1f : resident.MoralePower; // v29：人心（没记过按 1 算）
            int n = (int)Math.Round(def.ProducesPerDay * skill * eff * power * morale, MidpointRounding.AwayFromZero);
            return n < 1 ? 1 : n;
        }

        public int IdleCount(BaseState baseState)
        {
            if (baseState == null) return 0;
            int n = 0;
            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                var def = JobDef(baseState.Residents[i].Job);
                if (def == null || def.Id == JobIdle) n++;
            }
            return n;
        }

        public int GuardCount(BaseState baseState)
        {
            if (baseState == null) return 0;
            int n = 0;
            for (int i = 0; i < baseState.Residents.Count; i++)
                if (baseState.Residents[i].Job == JobGuard) n++;
            return n;
        }

        // ---------------- 心跳 ----------------

        BuildingDef FindBuilding(string id)
        {
            if (_buildingCfg.Buildings == null) return null;
            for (int i = 0; i < _buildingCfg.Buildings.Count; i++)
                if (_buildingCfg.Buildings[i].Id == id) return _buildingCfg.Buildings[i];
            return null;
        }

        public void Tick(float deltaSeconds, BaseState baseState, Inventory store)
        {
            if (baseState == null || store == null || baseState.Residents.Count == 0) return;

            if (DayLengthSeconds <= 0f) return;
            _dayFraction += deltaSeconds / DayLengthSeconds;
            while (_dayFraction >= 1f)
            {
                _dayFraction -= 1f;
                OnNewDay(baseState, store);
            }
        }

        void OnNewDay(BaseState baseState, Inventory store)
        {
            int residents = baseState.Residents.Count;

            // 1) 吃饭：每人每天 2 份（v21：先吃罐头，再吃蔬菜）
            int needFood = residents * 2;
            int left = needFood;
            for (int f = 0; f < _foodIds.Count && left > 0; f++)
            {
                int have = store.Count(_foodIds[f]);
                int eat = have < left ? have : left;
                if (eat > 0 && store.TryRemove(_foodIds[f], eat)) left -= eat;
            }

            var gained = new Dictionary<string, int>();
            var order = new List<string>();

            // 2) 建筑干活：ProducesPerDay × 等级
            //    v25：灶台挪走了——它现在要烧柴，产出归 UpkeepSystem 管，这里跳过，别两边都产
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var inst = baseState.Buildings[i];
                if (NoAutoProduceBuildingIds != null && NoAutoProduceBuildingIds.Contains(inst.Id)) continue;

                var def = FindBuilding(inst.Id);
                if (def == null || string.IsNullOrEmpty(def.ProducesId) || def.ProducesPerDay <= 0f) continue;

                int level = inst.Level < 1 ? 1 : inst.Level;
                int n = (int)(def.ProducesPerDay * level);
                if (n < 1) n = 1;

                if (store.TryAdd(def.ProducesId, n)) Acc(gained, order, def.ProducesId, n);
            }

            // 3) 居民干活：岗位 × 技能
            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                // v23：在外面跑采集队的人，这几天不产岗位的东西
                if (baseState.IsAway(baseState.Residents[i].Name)) continue;

                string itemId;
                int n = OutputOf(baseState.Residents[i], out itemId);
                if (n <= 0 || string.IsNullOrEmpty(itemId)) continue;
                if (store.TryAdd(itemId, n)) Acc(gained, order, itemId, n);
            }

            // 4) 日报：交给界面层翻译成中文
            var items = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < order.Count; i++)
                items.Add(new KeyValuePair<string, int>(order[i], gained[order[i]]));

            EventBus.Publish(new DayGainEvent(items, IdleCount(baseState)));
        }

        static void Acc(Dictionary<string, int> map, List<string> order, string id, int n)
        {
            if (map.ContainsKey(id)) map[id] += n;
            else { map[id] = n; order.Add(id); }
        }

        public float FoodDaysLeft(BaseState baseState, Inventory store)
        {
            if (baseState == null || store == null) return 0f;
            int residents = baseState.Residents.Count;
            if (residents <= 0) return 999f;
            float perDay = residents * 2f;
            int total = 0;
            for (int i = 0; i < _foodIds.Count; i++) total += store.Count(_foodIds[i]);
            return total / perDay;
        }

        public bool IsRegionCleared(BaseState baseState, Inventory store, int needResidents, int needBuildingTypes, float needFoodDays)
        {
            if (baseState == null || store == null) return false;
            return baseState.Residents.Count >= needResidents
                && baseState.DistinctBuildingTypes >= needBuildingTypes
                && FoodDaysLeft(baseState, store) >= needFoodDays;
        }
    }
}

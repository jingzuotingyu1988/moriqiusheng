// ============================================================
// 【域】Sim/Farm   【锁】L1 未锁定
// 职责：种菜。土地（农田建筑）→ 播种（扣种子）→ 等 N 天 → 收获（进仓）。
// 对外接口：FarmSystem（只有一个实现，先不抽接口）
// 规矩：纯 C#（不许 using UnityEngine）；天数/产量/作物 id 全部来自 farm.json。
// 一功能一文件：种菜只管种菜，居民其他岗位的产量还是 ColonySystem 的事。
// ============================================================
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Farm
{
    /// 农民一天的活，交给界面层翻译成中文
    public struct FarmDayResult
    {
        public int Harvested;     // 收了多少颗
        public int Sowed;         // 播了几块地
        public int RipeNotTaken;  // 熟了但仓库塞不下的块数
        public int NoSeed;        // 想播但没种子的块数

        public bool Any { get { return Harvested > 0 || Sowed > 0 || RipeNotTaken > 0 || NoSeed > 0; } }
    }

    public class FarmSystem
    {
        readonly FarmConfig _cfg;

        public FarmSystem(FarmConfig cfg)
        {
            _cfg = cfg ?? new FarmConfig();
        }

        public string CropItemId { get { return _cfg.CropItemId; } }
        public string SeedItemId { get { return _cfg.SeedItemId; } }
        public string FarmerJobId { get { return _cfg.FarmerJobId; } }
        public int GrowthDays { get { return _cfg.GrowthDays < 1 ? 1 : _cfg.GrowthDays; } }

        // v1.0.4：疲劳效率（不注入 = 1.0）
        System.Func<float> _effOf;
        float _handCarry;

        /// v1.0.4：疲劳打折的算术，抽成纯函数好测。
        /// 返回今天几个人能干活，left 是攒到明天的零头。
        public static int HandsFor(float carry, int hands, float eff, out float left)
        {
            if (hands < 0) hands = 0;
            if (eff < 0f) eff = 0f;
            if (eff > 1f) eff = 1f;

            float sum = carry + hands * eff;
            int use = (int)sum;
            if (use > hands) use = hands;
            if (use < 0) use = 0;
            left = sum - use;
            if (left < 0f) left = 0f;
            return use;
        }

        /// <summary>注入"当前农民的平均产出系数"。不调就是满效率。</summary>
        public void SetEfficiency(System.Func<float> effOf) { _effOf = effOf; }
        public int SeedsPerSow { get { return _cfg.SeedsPerSow < 1 ? 1 : _cfg.SeedsPerSow; } }

        public bool IsFarm(BuildingInstance b)
        {
            return b != null && !string.IsNullOrEmpty(_cfg.BuildingId) && b.Id == _cfg.BuildingId;
        }

        /// 这块地空着吗（没播）
        public bool IsEmpty(BuildingInstance b)
        {
            return IsFarm(b) && b.FarmDay < 0;
        }

        /// 熟了吗
        public bool IsRipe(BuildingInstance b, int day)
        {
            return IsFarm(b) && b.FarmDay >= 0 && day - b.FarmDay >= GrowthDays;
        }

        /// 还要几天：0 = 今天能收，-1 = 空着
        public int DaysLeft(BuildingInstance b, int day)
        {
            if (!IsFarm(b) || b.FarmDay < 0) return -1;
            int left = GrowthDays - (day - b.FarmDay);
            return left < 0 ? 0 : left;
        }

        /// 这块地能收多少颗（按等级）
        public int YieldOf(BuildingInstance b)
        {
            if (!IsFarm(b)) return 0;
            int lv = b.Level < 1 ? 1 : b.Level;
            if (_cfg.MaxLevelCap > 0 && lv > _cfg.MaxLevelCap) lv = _cfg.MaxLevelCap;
            int y = _cfg.YieldPerLevel * lv;
            return y < 1 ? 1 : y;
        }

        /// 播种：只给空地播，扣种子
        public bool Sow(BuildingInstance b, Inventory bagOrStore, int day)
        {
            if (!IsEmpty(b) || bagOrStore == null) return false;
            if (bagOrStore.Count(_cfg.SeedItemId) < SeedsPerSow) return false;
            if (!bagOrStore.TryRemove(_cfg.SeedItemId, SeedsPerSow)) return false;
            b.FarmDay = day < 0 ? 0 : day;
            return true;
        }

        /// 收获：收进仓，成功才清空。返回收了几颗（0 = 没收成）
        public int Harvest(BuildingInstance b, Inventory store, int day)
        {
            if (!IsRipe(b, day) || store == null) return 0;

            int n = YieldOf(b);
            if (!store.TryAdd(_cfg.CropItemId, n)) return 0;   // 仓库塞不下就留着，别凭空消失
            b.FarmDay = -1;
            return n;
        }

        /// 据点里有几个农民
        public int FarmerCount(BaseState baseState)
        {
            if (baseState == null || string.IsNullOrEmpty(_cfg.FarmerJobId)) return 0;
            int n = 0;
            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                var r = baseState.Residents[i];
                if (r != null && r.Job == _cfg.FarmerJobId) n++;
            }
            return n;
        }

        /// 农民一天：一个农民干一件事（有熟的就收，没有就播空地），按人数跑 N 次
        /// 没农民就什么都不做——玩家得自己进农田页手动种
        public FarmDayResult FarmerDay(BaseState baseState, Inventory store, int day)
        {
            var res = new FarmDayResult();
            if (baseState == null || store == null) return res;

            int hands = FarmerCount(baseState);

            // v1.0.4：疲劳打折——一天最多干 hands 件事，零头留到明天
            float eff = _effOf != null ? _effOf() : 1f;
            float left;
            int use = HandsFor(_handCarry, hands, eff, out left);
            _handCarry = left;

            for (int h = 0; h < use; h++)
            {
                // ① 先找一块熟的收
                bool did = false;
                for (int i = 0; i < baseState.Buildings.Count; i++)
                {
                    var b = baseState.Buildings[i];
                    if (!IsRipe(b, day)) continue;
                    int n = Harvest(b, store, day);
                    if (n > 0) { res.Harvested += n; did = true; }
                    else res.RipeNotTaken++;
                    break;
                }
                if (did) continue;

                // ② 没熟的就找空地播
                bool sowed = false;
                for (int i = 0; i < baseState.Buildings.Count; i++)
                {
                    var b = baseState.Buildings[i];
                    if (!IsEmpty(b)) continue;
                    if (Sow(b, store, day)) { res.Sowed++; sowed = true; }
                    else res.NoSeed++;
                    break;
                }
                if (!sowed && !did) { /* 这块地没种子，已经记进 NoSeed */ }
            }

            return res;
        }
    }
}

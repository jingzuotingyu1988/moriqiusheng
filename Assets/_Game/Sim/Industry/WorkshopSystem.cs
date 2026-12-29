// ============================================================
// 【域】Sim/Industry   【锁】L1 未锁定
// 职责：车间。下生产单 → 车间工每天按人产出件 → 扣仓库料、成品进仓库。
// 对外接口：WorkshopSystem（只有一个实现，先不抽接口）
// 规矩：纯 C#（不许 using UnityEngine）；件数/岗位/建筑 id 全部来自 industry.json；
//       配方本身还是 recipes.json 的，这里只"按订单跑"，不另外定义配方。
// 一功能一文件：车间只管车间，合成台还是 Sim/Crafting 的事。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Industry
{
    /// 车间一天的活，交给界面层翻译
    public struct WorkshopDayResult
    {
        public List<KeyValuePair<string, int>> Items;   // 今天做出来的东西
        public int NoMaterial;                           // 料不够停了几次
        public int IdleWorkers;                          // 有工人但没车间收

        public bool Any
        {
            get
            {
                if (IdleWorkers > 0 || NoMaterial > 0) return true;
                return Items != null && Items.Count > 0;
            }
        }
    }

    public class WorkshopSystem
    {
        readonly IndustryConfig _cfg;
        readonly RecipeConfig _recipes;
        readonly Inventory _store;

        // v1.0.4：疲劳效率（由 GameBootstrap 注入；不注入 = 1.0，行为跟以前一样）
        System.Func<float> _effOf;
        readonly Dictionary<BuildingInstance, float> _carry = new Dictionary<BuildingInstance, float>();

        /// v1.0.4：疲劳打折的算术，抽成纯函数好测。
        /// 返回今天应该做几件，left 是攒到明天的零头。
        public static int PiecesFor(float carry, int heads, int per, float eff, out float left)
        {
            if (heads < 0) heads = 0;
            if (per < 1) per = 1;
            if (eff < 0f) eff = 0f;
            if (eff > 1f) eff = 1f;

            float sum = carry + heads * per * eff;
            int make = (int)sum;
            if (make < 0) make = 0;
            left = sum - make;
            if (left < 0f) left = 0f;
            return make;
        }

        /// <summary>注入"当前车间工的平均产出系数"。不调就是满效率。</summary>
        public void SetEfficiency(System.Func<float> effOf) { _effOf = effOf; }

        public WorkshopSystem(IndustryConfig cfg, RecipeConfig recipes, Inventory store)
        {
            _cfg = cfg ?? new IndustryConfig();
            _recipes = recipes;
            _store = store;
        }

        public string WorkerJobId { get { return _cfg.WorkerJobId; } }
        public int MaxOrder { get { return _cfg.MaxOrder < 1 ? 1 : _cfg.MaxOrder; } }

        public bool IsWorkshop(BuildingInstance b)
        {
            if (b == null || string.IsNullOrEmpty(b.Id)) return false;
            if (!string.IsNullOrEmpty(_cfg.BuildingId) && b.Id == _cfg.BuildingId) return true;

            // v2.0.0：冶炼炉这类"也是车间"的建筑列在 industry.json 的 ExtraBuildingIds 里
            if (_cfg.ExtraBuildingIds != null)
                for (int i = 0; i < _cfg.ExtraBuildingIds.Count; i++)
                    if (!string.IsNullOrEmpty(_cfg.ExtraBuildingIds[i]) && b.Id == _cfg.ExtraBuildingIds[i]) return true;

            return false;
        }

        /// 车间能塞几个工人（= 等级）
        public int Slots(BuildingInstance b)
        {
            if (!IsWorkshop(b)) return 0;
            return b.Level < 1 ? 1 : b.Level;
        }

        public RecipeDef RecipeOf(string recipeId)
        {
            if (_recipes == null || _recipes.Recipes == null || string.IsNullOrEmpty(recipeId)) return null;
            for (int i = 0; i < _recipes.Recipes.Count; i++)
            {
                var r = _recipes.Recipes[i];
                if (r != null && r.Id == recipeId) return r;
            }
            return null;
        }

        /// 下单：配方 + 件数（超过 MaxOrder 截断）
        public bool SetOrder(BuildingInstance b, string recipeId, int count)
        {
            if (!IsWorkshop(b)) return false;
            var r = RecipeOf(recipeId);
            if (r == null || count <= 0) return false;
            b.WorkRecipe = recipeId;
            b.WorkLeft = count > MaxOrder ? MaxOrder : count;
            return true;
        }

        public void CancelOrder(BuildingInstance b)
        {
            if (!IsWorkshop(b)) return;
            b.WorkRecipe = "";
            b.WorkLeft = 0;
        }

        /// 做一件：从仓库扣料、成品进仓库。料不够 / 仓满 → false
        public bool MakeOne(BuildingInstance b, out string madeItemId)
        {
            int n;
            return MakeOne(b, out madeItemId, out n);
        }

        /// 带产量的版本：madeCount 是这一件实际出了几个（有的配方一次出 2 个）
        public bool MakeOne(BuildingInstance b, out string madeItemId, out int madeCount)
        {
            madeItemId = "";
            madeCount = 0;
            if (!IsWorkshop(b) || _store == null) return false;

            var r = RecipeOf(b.WorkRecipe);
            if (r == null) return false;

            // 先看料够不够（一次看全，别扣一半）
            if (r.Cost != null)
                for (int i = 0; i < r.Cost.Count; i++)
                {
                    var c = r.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id)) continue;
                    if (_store.Count(c.Id) < c.Count) return false;
                }
            if (!_store.CanAdd(r.OutputId, r.OutputCount)) return false;

            if (r.Cost != null)
                for (int i = 0; i < r.Cost.Count; i++)
                {
                    var c = r.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id)) continue;
                    _store.TryRemove(c.Id, c.Count);
                }
            _store.TryAdd(r.OutputId, r.OutputCount);

            if (b.WorkLeft > 0) b.WorkLeft--;
            if (b.WorkLeft <= 0) { b.WorkLeft = 0; b.WorkRecipe = ""; }   // 做完了自动结单

            madeItemId = r.OutputId;
            madeCount = r.OutputCount;
            return true;
        }

        public int WorkerCount(BaseState baseState)
        {
            if (baseState == null || string.IsNullOrEmpty(_cfg.WorkerJobId)) return 0;
            int n = 0;
            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                var r = baseState.Residents[i];
                if (r != null && r.Job == _cfg.WorkerJobId) n++;
            }
            return n;
        }

        /// 车间一天：工人按车间顺序进厂，一个车间最多塞 Slots 人，每人做 PiecesPerWorkerPerDay 件
        public WorkshopDayResult Day(BaseState baseState)
        {
            var res = new WorkshopDayResult { Items = new List<KeyValuePair<string, int>>() };
            if (baseState == null || _store == null) return res;

            int workers = WorkerCount(baseState);
            if (workers <= 0) return res;

            int per = _cfg.PiecesPerWorkerPerDay < 1 ? 1 : _cfg.PiecesPerWorkerPerDay;

            // v1.0.4：疲劳打折。系数乘在"人 × 件数"上，零头攒着明天再用
            float eff = _effOf != null ? _effOf() : 1f;
            if (eff < 0f) eff = 0f;
            if (eff > 1f) eff = 1f;

            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var b = baseState.Buildings[i];
                if (!IsWorkshop(b)) continue;
                if (string.IsNullOrEmpty(b.WorkRecipe) || b.WorkLeft <= 0) continue;   // 没订单的车间不占人
                if (workers <= 0) break;

                int fit = Slots(b);
                int here = workers < fit ? workers : fit;
                workers -= here;

                float carry;
                _carry.TryGetValue(b, out carry);

                float left;
                int make = PiecesFor(carry, here, per, eff, out left);
                _carry[b] = left;

                for (int n = 0; n < make; n++)
                {
                    string made;
                    int madeN;
                    if (!MakeOne(b, out made, out madeN)) { res.NoMaterial++; break; }
                    Acc(res.Items, made, madeN);
                    if (string.IsNullOrEmpty(b.WorkRecipe)) break;   // 单结完了就停
                }
            }

            res.IdleWorkers = workers;   // 有工人却没订单/没空位
            return res;
        }

        static void Acc(List<KeyValuePair<string, int>> list, string id, int n)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Key == id)
                {
                    list[i] = new KeyValuePair<string, int>(id, list[i].Value + n);
                    return;
                }
            list.Add(new KeyValuePair<string, int>(id, n));
        }
    }
}

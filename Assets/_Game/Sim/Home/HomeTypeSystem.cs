// ============================================================
// 【域】Sim/Home   【锁】新建区，未锁定（v1.2.5 G1 后期自选家类型）
// 职责：管理 5 种后期家类型（公寓 / 仓库 / 医院 / 加油站 / 地堡）及各自差异。
// 规矩：纯 C#，不碰 UnityEngine；数据全来自 home_types.json。
//       只读写类型配置，不碰前期占楼（E 组）。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Home
{
    public class HomeTypeSystem
    {
        readonly List<HomeTypeDef> _types = new List<HomeTypeDef>();

        public HomeTypeSystem(HomeTypeConfig cfg)
        {
            if (cfg == null || cfg.Types == null) return;
            for (int i = 0; i < cfg.Types.Count; i++)
            {
                var t = cfg.Types[i];
                if (t == null || string.IsNullOrEmpty(t.Id)) continue;
                bool dup = false;
                for (int k = 0; k < _types.Count; k++) if (_types[k].Id == t.Id) { dup = true; break; }
                if (!dup) _types.Add(t);
            }
        }

        public List<HomeTypeDef> All { get { return _types; } }
        public int Count { get { return _types.Count; } }

        public HomeTypeDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _types.Count; i++)
                if (_types[i].Id == id) return _types[i];
            return null;
        }

        public HomeTypeDef First { get { return _types.Count > 0 ? _types[0] : null; } }

        public List<string> Ids()
        {
            var ids = new List<string>();
            for (int i = 0; i < _types.Count; i++) ids.Add(_types[i].Id);
            return ids;
        }

        /// <summary>做饭一句话：木板×1 → 罐头×2 / 不耗木板 → 罐头×1 等</summary>
        public static string CookText(HomeTypeDef t)
        {
            if (t == null) return "";
            int cost = t.CookFuelCost < 0 ? 0 : t.CookFuelCost;
            int output = t.CookOutput > 0 ? t.CookOutput : 1;
            string fuel = cost == 0 ? "不耗木板" : "木板×" + cost;
            return fuel + " → 罐头×" + output;
        }

        /// <summary>差异一句话：储物 x 公斤 / x 升 / x 格 · 睡觉恢复 ×x · 做饭 …</summary>
        public static string DifferenceText(HomeTypeDef t)
        {
            if (t == null) return "";
            float sleep = t.SleepMultiplier > 0f ? t.SleepMultiplier : 1f;
            return "储物 " + t.StorageWeight.ToString("0.#") + " 公斤 / "
                 + t.StorageVolume.ToString("0.#") + " 升 / " + t.StorageSlots + " 格"
                 + " · 睡觉恢复 ×" + sleep.ToString("0.00")
                 + " · 做饭 " + CookText(t);
        }

        /// <summary>类型卡片说明（没有类型返回空串）</summary>
        public string Describe(HomeTypeDef t)
        {
            if (t == null) return "";
            string trait = string.IsNullOrEmpty(t.Trait) ? "" : " · " + t.Trait;
            string desc = string.IsNullOrEmpty(t.Desc) ? "" : "\n" + t.Desc;
            return t.Name + trait + desc + "\n" + DifferenceText(t);
        }

        // ---------------- v1.2.5 G2：选类型 → 建家 ----------------

        public bool HasBuilt(BaseState state)
        {
            return state != null && state.HomeSet && Find(state.HomeTypeId) != null;
        }

        public HomeTypeDef BuiltType(BaseState state)
        {
            return state == null || !state.HomeSet ? null : Find(state.HomeTypeId);
        }

        /// <summary>自建家的睡觉恢复倍率；没建返回 1</summary>
        public float SleepMultiplierOf(BaseState state)
        {
            var t = BuiltType(state);
            return t != null && t.SleepMultiplier > 0f ? t.SleepMultiplier : 1f;
        }

        public static string BuildCostText(HomeTypeDef t, Func<string, string> nameOf = null)
        {
            if (t == null || t.BuildCost == null || t.BuildCost.Count == 0) return "免建材";
            var parts = new List<string>();
            for (int i = 0; i < t.BuildCost.Count; i++)
            {
                var c = t.BuildCost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                string name = nameOf != null ? nameOf(c.Id) : null;
                if (string.IsNullOrEmpty(name)) name = c.Id;
                parts.Add(name + "×" + c.Count);
            }
            return parts.Count == 0 ? "免建材" : string.Join("、", parts.ToArray());
        }

        /// <summary>能不能开始建（前期据点已占、还没自建过、类型有效）</summary>
        public bool CanBuild(BaseState state, string typeId, out string why)
        {
            why = "";
            if (state == null) { why = "家状态没准备好"; return false; }
            if (!state.HomeSet) { why = "还没有前期据点，先占楼安家再自建家"; return false; }
            var built = BuiltType(state);
            if (built != null) { why = "已经自建过「" + built.Name + "」了，不能重选"; return false; }
            if (Find(typeId) == null) { why = "没有这种家类型"; return false; }
            return true;
        }

        /// <summary>建材够不够（仓库 + 背包合计）；不够时返回缺料清单</summary>
        public bool CanAfford(Inventory bag, Inventory store, HomeTypeDef t,
                              out string lackText, Func<string, string> nameOf = null)
        {
            lackText = "";
            if (t == null || t.BuildCost == null || t.BuildCost.Count == 0) return true;
            var missing = new List<string>();
            for (int i = 0; i < t.BuildCost.Count; i++)
            {
                var c = t.BuildCost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                int have = (store != null ? store.Count(c.Id) : 0) + (bag != null ? bag.Count(c.Id) : 0);
                if (have >= c.Count) continue;
                string name = nameOf != null ? nameOf(c.Id) : null;
                if (string.IsNullOrEmpty(name)) name = c.Id;
                missing.Add(name + "×" + (c.Count - have));
            }
            if (missing.Count == 0) return true;
            lackText = string.Join("、", missing.ToArray());
            return false;
        }

        /// <summary>选家类型 → 扣建材（先仓库后背包）→ 记下自建家；成功返回真</summary>
        public bool Build(BaseState state, Inventory bag, Inventory store, string typeId,
                          Func<string, string> nameOf, out string message)
        {
            message = "";
            if (!CanBuild(state, typeId, out message)) return false;
            var t = Find(typeId);
            string lack;
            if (!CanAfford(bag, store, t, out lack, nameOf))
            {
                message = "建材不够，还缺：" + lack;
                return false;
            }

            var takenInv = new List<Inventory>();
            var takenId = new List<string>();
            var takenCount = new List<int>();
            for (int i = 0; i < t.BuildCost.Count; i++)
            {
                var c = t.BuildCost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                int fromStore = Math.Min(store != null ? store.Count(c.Id) : 0, c.Count);
                int fromBag = c.Count - fromStore;
                if (fromStore > 0)
                {
                    if (!store.TryRemove(c.Id, fromStore)) { RollbackTaken(takenInv, takenId, takenCount); message = "扣建材失败"; return false; }
                    takenInv.Add(store); takenId.Add(c.Id); takenCount.Add(fromStore);
                }
                if (fromBag > 0)
                {
                    if (bag == null || !bag.TryRemove(c.Id, fromBag))
                    {
                        RollbackTaken(takenInv, takenId, takenCount);
                        message = "扣建材失败";
                        return false;
                    }
                    takenInv.Add(bag); takenId.Add(c.Id); takenCount.Add(fromBag);
                }
            }

            state.HomeTypeId = t.Id;
            message = "已建成自建家「" + t.Name + "」：" + DifferenceText(t);
            return true;
        }

        static void RollbackTaken(List<Inventory> invs, List<string> ids, List<int> counts)
        {
            for (int i = invs.Count - 1; i >= 0; i--)
                if (invs[i] != null) invs[i].TryAdd(ids[i], counts[i]);
        }

        /// <summary>自建家的厨房：加油站不耗木板，地堡一次出 2 份；罐头放进仓库</summary>
        public bool TryCookBuilt(BaseState state, Inventory bag, Inventory store, string fuelId, string foodId, out string message)
        {
            message = "";
            var t = BuiltType(state);
            if (t == null) { message = "还没有自建家，先选家类型自建"; return false; }
            if (store == null) { message = "仓库没准备好"; return false; }
            if (string.IsNullOrEmpty(foodId)) { message = "自建厨房配置不对"; return false; }
            int output = t.CookOutput > 0 ? t.CookOutput : 1;
            int fuelCost = t.CookFuelCost < 0 ? 0 : t.CookFuelCost;

            int fromStore = 0, fromBag = 0;
            if (fuelCost > 0)
            {
                if (string.IsNullOrEmpty(fuelId)) { message = "自建厨房配置不对"; return false; }
                int inStore = store.Count(fuelId);
                fromStore = Math.Min(inStore, fuelCost);
                fromBag = fuelCost - fromStore;
                int inBag = bag != null ? bag.Count(fuelId) : 0;
                if (inBag < fromBag) { message = "自建厨房缺料：要木板×" + fuelCost; return false; }
                if (fromStore > 0 && !store.TryRemove(fuelId, fromStore)) { message = "扣料失败"; return false; }
                if (fromBag > 0 && !bag.TryRemove(fuelId, fromBag))
                {
                    if (fromStore > 0) store.TryAdd(fuelId, fromStore);
                    message = "扣料失败";
                    return false;
                }
            }

            if (!store.TryAdd(foodId, output))
            {
                if (fromStore > 0) store.TryAdd(fuelId, fromStore);
                if (fromBag > 0 && bag != null) bag.TryAdd(fuelId, fromBag);
                message = "仓库满了，做好的罐头没地方放";
                return false;
            }

            message = "自建厨房（" + t.Name + "）做好了：罐头×" + output + "（放进仓库）";
            return true;
        }
    }
}

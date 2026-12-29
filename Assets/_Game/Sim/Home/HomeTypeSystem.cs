// ============================================================
// 【域】Sim/Home   【锁】新建区，未锁定（v1.2.5 G1 后期自选家类型）
// 职责：管理 5 种后期家类型（公寓 / 仓库 / 医院 / 加油站 / 地堡）及各自差异。
// 规矩：纯 C#，不碰 UnityEngine；数据全来自 home_types.json。
//       只读写类型配置，不碰前期占楼（E 组）。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;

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
    }
}

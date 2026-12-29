
// ============================================================
// 【域】Sim/Industry   【锁】新建区，未锁定（v2.0.0 矿井开采）
// 职责：矿井按"派了几个矿工 + 矿井平均几级"算出一天挖多少矿石。
// 规矩：纯 C#（不许 using UnityEngine）；数全部来自 mine.json。
// 一功能一文件：冶炼不在这里——冶炼走车间那套（配个 smelter 当车间，跑 r_smelt_iron）。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Industry
{
    /// 矿井一天的账
    public struct MineDayResult
    {
        public int Ore;          // 挖了多少
        public int Mines;        // 几个矿井
        public int Miners;       // 几个矿工
        public bool NoMine;      // 有矿工但没矿井
        public bool NoMiner;     // 有矿井但没矿工
        public bool Full;        // 仓库塞不下，白挖了

        public bool Any { get { return Ore > 0 || NoMine || NoMiner; } }
    }

    public interface IMineSystem
    {
        MineConfig Cfg { get; }
        bool IsMine(BuildingInstance b);
        /// 纯函数：几个人 + 几个井 + 等级合计 → 一天多少矿石
        int OreFor(int miners, int mines, int totalLevel);
        MineDayResult Day(BaseState baseState, int minerCount, Inventory store);
    }

    public class MineSystem : IMineSystem
    {
        readonly MineConfig _cfg;

        public MineSystem(MineConfig cfg)
        {
            _cfg = cfg != null ? cfg : new MineConfig();
        }

        public MineConfig Cfg { get { return _cfg; } }

        public bool IsMine(BuildingInstance b)
        {
            return b != null && !string.IsNullOrEmpty(_cfg.BuildingId) && b.Id == _cfg.BuildingId;
        }

        /// <summary>几个矿工 × 每人每天几块 × (1 + 每级加成 × (平均等级 - 1))</summary>
        public int OreFor(int miners, int mines, int totalLevel)
        {
            if (miners <= 0 || mines <= 0) return 0;

            float avgLevel = totalLevel / (float)mines;
            float mul = 1f + _cfg.LevelBonusStep * (avgLevel - 1f);
            if (mul < 1f) mul = 1f;

            float ore = miners * _cfg.OrePerMinerPerDay * mul;
            int n = (int)(ore + 0.5f);       // 四舍五入，别把 1.6 抹成 1
            return n < 0 ? 0 : n;
        }

        public MineDayResult Day(BaseState baseState, int minerCount, Inventory store)
        {
            var r = new MineDayResult();
            if (baseState == null) return r;

            if (baseState.Buildings != null)
                for (int i = 0; i < baseState.Buildings.Count; i++)
                {
                    var b = baseState.Buildings[i];
                    if (!IsMine(b)) continue;
                    r.Mines++;
                }

            r.Miners = minerCount < 0 ? 0 : minerCount;

            if (r.Mines == 0) { r.NoMine = r.Miners > 0; return r; }
            if (r.Miners == 0) { r.NoMiner = true; return r; }

            int totalLevel = 0;
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var b = baseState.Buildings[i];
                if (!IsMine(b)) continue;
                totalLevel += b.Level < 1 ? 1 : b.Level;
            }

            int ore = OreFor(r.Miners, r.Mines, totalLevel);
            if (ore <= 0) return r;

            if (store != null && !store.TryAdd(_cfg.OreItemId, ore))
            {
                r.Full = true;               // 仓库满了，矿石放不下
                return r;
            }

            r.Ore = ore;
            return r;
        }
    }
}

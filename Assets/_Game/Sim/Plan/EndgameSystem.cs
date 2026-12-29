// ============================================================
// 【域】Sim/Plan   【锁】L1 未锁定
// 职责：通关判定与结算。凑齐"一辆能跑的车 + 够烧的油 + 够吃的粮 + 愿意跟你走的人 + 路费"，就能离开。
// 对外接口：EndgameSystem / EndgameStatus / EndgameResult
// 规矩：纯 C#（不许 using UnityEngine）；所有门槛来自 endgame.json，不在这里写死。
// 说明：主线 13 条是"站住脚"，这一条是"走出去"——不然玩家做完 13 条就没事干了。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Plan
{
    [Serializable]
    public class EndgameDef
    {
        public string Title = "撤离";
        public string LeaveName = "山口公路";
        public List<string> VehicleIds = new List<string>();     // 能开出这片区域的车（皮卡/卡车）
        public string FuelId = "fuel";
        public int NeedFuel = 60;                                // 一箱油 + 备用（开到山口 500 公里）
        public List<string> FoodIds = new List<string>();        // 算口粮的东西
        public int NeedFood = 40;
        public string WaterId = "water";
        public int NeedWater = 40;
        public int NeedResidents = 3;                            // 至少带几个人走
        public float NeedAvgMorale = 55f;                        // 人心低于这个，人会半路跑
        public int NeedCash = 3000;                              // 路费（过卡子、买通、修车）
        public int NeedGoalsDone = 12;                           // 主线至少做完 12 条
        public bool RequireFleetServiced = true;                 // 那辆车的消耗件不能欠保养
    }

    [Serializable]
    public class EndgameConfig
    {
        public EndgameDef Endgame = new EndgameDef();
    }

    /// 一条准备项（界面直接用）
    public class EndgameLine
    {
        public string Name;
        public string Have;
        public string Need;
        public bool Ok;
        public string Hint;
        // v0.49：给"页签角标"用的数值（差多少要能算出来，不能只给一句文案）
        public int HaveNum;
        public int NeedNum;
        public string Unit;       // "份" / "人" / "点" / "元" / "条"；车这项没数值，留空
        public string Id;         // v0.51：vehicle/fuel/food/water/people/morale/cash/goals（建议按这个分派）
        public string GapText;    // 差什么差多少，一句话；齐了就是空
    }

    public class EndgameStatus
    {
        public readonly List<EndgameLine> Lines = new List<EndgameLine>();
        public bool Ready;
        public int OkCount;
        public int Total { get { return Lines.Count; } }
    }

    public class EndgameResult
    {
        public int Day = 1;
        public int Residents;
        public int Cash;
        public int GoalsDone;
        public int GoalsTotal;
        public float AvgMorale;
        public string Grade = "C";
        public bool CarDamaged;      // v0.47：路上车损攒到 4 点以上（评级降了一档）
        public string Text = "";
    }

    /// 判定用的现场：谁有多少东西，全在清单里传，Endgame 自己不去翻别的系统
    public class EndgameContext
    {
        public Inventory Bag;
        public Inventory Warehouse;
        public BaseState Base;
        public int Day = 1;
        public int Cash;
        public int GoalsDone;
        public int GoalsTotal;
        public List<string> VehiclesOwned;
        public Func<string, bool> IsVehicleServiced;   // 这辆车的消耗件是不是都不欠
    }

    public class EndgameSystem
    {
        readonly EndgameDef _cfg;

        public EndgameSystem(EndgameDef cfg)
        {
            _cfg = cfg ?? new EndgameDef();
        }

        public EndgameDef Cfg { get { return _cfg; } }

        int CountOf(Inventory a, Inventory b, string id)
        {
            int n = 0;
            if (a != null) n += a.Count(id);
            if (b != null) n += b.Count(id);
            return n;
        }

        int FoodOf(EndgameContext ctx)
        {
            int n = 0;
            if (_cfg.FoodIds != null)
                for (int i = 0; i < _cfg.FoodIds.Count; i++)
                    n += CountOf(ctx.Bag, ctx.Warehouse, _cfg.FoodIds[i]);
            return n;
        }

        /// 平均人心。老档里可能是 -1（没记过），跳过；一个都没记过就按起点 50 算，别让老档卡在门口
        public float AvgMoraleOf(BaseState b)
        {
            if (b == null || b.Residents.Count == 0) return 0f;
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < b.Residents.Count; i++)
            {
                float m = b.Residents[i].Morale;
                if (m < 0f) continue;
                sum += m;
                n++;
            }
            return n == 0 ? 50f : sum / n;
        }

        /// 有哪辆能开的车（配置里的车型、自己造了、而且保养齐）
        public string UsableVehicleOf(EndgameContext ctx)
        {
            if (ctx.VehiclesOwned == null || _cfg.VehicleIds == null) return "";
            for (int i = 0; i < _cfg.VehicleIds.Count; i++)
            {
                string id = _cfg.VehicleIds[i];
                bool owned = false;
                for (int k = 0; k < ctx.VehiclesOwned.Count; k++)
                    if (ctx.VehiclesOwned[k] == id) { owned = true; break; }
                if (!owned) continue;
                if (_cfg.RequireFleetServiced && ctx.IsVehicleServiced != null && !ctx.IsVehicleServiced(id)) continue;
                return id;
            }
            return "";
        }

        public EndgameStatus Check(EndgameContext ctx)
        {
            var st = new EndgameStatus();
            if (ctx == null) return st;

            // ① 车
            bool anyOwned = false;
            string ownedId = "";
            if (ctx.VehiclesOwned != null && _cfg.VehicleIds != null)
                for (int i = 0; i < _cfg.VehicleIds.Count; i++)
                    for (int k = 0; k < ctx.VehiclesOwned.Count; k++)
                        if (ctx.VehiclesOwned[k] == _cfg.VehicleIds[i]) { anyOwned = true; ownedId = _cfg.VehicleIds[i]; }

            bool serviced = true;
            if (anyOwned && ctx.IsVehicleServiced != null) serviced = ctx.IsVehicleServiced(ownedId);
            st.Lines.Add(new EndgameLine
            {
                Name = "能跑的车", Id = "vehicle",
                Have = !anyOwned ? "还没造" : (serviced ? "保养齐" : "有车没保养"),
                Need = "皮卡/卡车 + 保养齐",
                Ok = anyOwned && serviced,
                Hint = !anyOwned ? "车要先在工作台造出来" : (!serviced ? "去修车铺把机油/轮胎/大修做掉，半路抛锚就走不成" : "")
                ,
                GapText = anyOwned && serviced ? "" : (!anyOwned ? "先在工作台把皮卡或卡车造出来" : "先去修车铺把保养做齐")
            });

            // ② 油
            int fuel = CountOf(ctx.Bag, ctx.Warehouse, _cfg.FuelId);
            st.Lines.Add(new EndgameLine
            {
                Name = "够烧的油", Id = "fuel", Have = fuel + " 份", Need = _cfg.NeedFuel + " 份",
                Ok = fuel >= _cfg.NeedFuel,
                Hint = fuel >= _cfg.NeedFuel ? "" : "一箱油跑不到山口，还得留够路上补给的"
                ,
                HaveNum = fuel, NeedNum = _cfg.NeedFuel, Unit = "份",
                GapText = fuel >= _cfg.NeedFuel ? "" : "油还差 " + (_cfg.NeedFuel - fuel) + " 份"
            });

            // ③ 粮
            int food = FoodOf(ctx);
            st.Lines.Add(new EndgameLine
            {
                Name = "路上的口粮", Id = "food", Have = food + " 份", Need = _cfg.NeedFood + " 份",
                Ok = food >= _cfg.NeedFood,
                Hint = food >= _cfg.NeedFood ? "" : "路上没地方补给，饿着走不远"
                ,
                HaveNum = food, NeedNum = _cfg.NeedFood, Unit = "份",
                GapText = food >= _cfg.NeedFood ? "" : "口粮还差 " + (_cfg.NeedFood - food) + " 份"
            });

            // ④ 水
            int water = CountOf(ctx.Bag, ctx.Warehouse, _cfg.WaterId);
            st.Lines.Add(new EndgameLine
            {
                Name = "饮用水", Id = "water", Have = water + " 份", Need = _cfg.NeedWater + " 份",
                Ok = water >= _cfg.NeedWater,
                Hint = water >= _cfg.NeedWater ? "" : "水比粮还不能省"
                ,
                HaveNum = water, NeedNum = _cfg.NeedWater, Unit = "份",
                GapText = water >= _cfg.NeedWater ? "" : "水还差 " + (_cfg.NeedWater - water) + " 份"
            });

            // ⑤ 人
            int residents = ctx.Base != null ? ctx.Base.Residents.Count : 0;
            st.Lines.Add(new EndgameLine
            {
                Name = "跟你走的人", Id = "people", Have = residents + " 人", Need = _cfg.NeedResidents + " 人",
                Ok = residents >= _cfg.NeedResidents,
                Hint = residents >= _cfg.NeedResidents ? "" : "一个人开车太险，至少带几个人搭手"
                ,
                HaveNum = residents, NeedNum = _cfg.NeedResidents, Unit = "人",
                GapText = residents >= _cfg.NeedResidents ? "" : "人还差 " + (_cfg.NeedResidents - residents) + " 个"
            });

            // ⑥ 人心
            float avg = AvgMoraleOf(ctx.Base);
            st.Lines.Add(new EndgameLine
            {
                Name = "人心", Id = "morale", Have = avg.ToString("0"), Need = "≥" + _cfg.NeedAvgMorale.ToString("0"),
                Ok = avg >= _cfg.NeedAvgMorale,
                Hint = avg >= _cfg.NeedAvgMorale ? "" : "人心太低，路上有人会跑（多发工资、别断粮）"
                ,
                HaveNum = (int)avg, NeedNum = (int)_cfg.NeedAvgMorale, Unit = "点",
                GapText = avg >= _cfg.NeedAvgMorale ? "" : "人心还差 " + ((int)_cfg.NeedAvgMorale - (int)avg) + " 点"
            });

            // ⑦ 路费
            st.Lines.Add(new EndgameLine
            {
                Name = "路费", Id = "cash", Have = ctx.Cash + " 元", Need = _cfg.NeedCash + " 元",
                Ok = ctx.Cash >= _cfg.NeedCash,
                Hint = ctx.Cash >= _cfg.NeedCash ? "" : "过卡子、修车、买通人都要现钱"
                ,
                HaveNum = ctx.Cash, NeedNum = _cfg.NeedCash, Unit = "元",
                GapText = ctx.Cash >= _cfg.NeedCash ? "" : "路费还差 " + (_cfg.NeedCash - ctx.Cash) + " 元"
            });

            // ⑧ 主线
            st.Lines.Add(new EndgameLine
            {
                Name = "站住脚", Id = "goals", Have = ctx.GoalsDone + "/" + ctx.GoalsTotal, Need = "≥" + _cfg.NeedGoalsDone + " 条",
                Ok = ctx.GoalsDone >= _cfg.NeedGoalsDone,
                Hint = ctx.GoalsDone >= _cfg.NeedGoalsDone ? "" : "连据点都稳不住，走了也是白走"
                ,
                HaveNum = ctx.GoalsDone, NeedNum = _cfg.NeedGoalsDone, Unit = "条",
                GapText = ctx.GoalsDone >= _cfg.NeedGoalsDone ? "" : "主线还差 " + (_cfg.NeedGoalsDone - ctx.GoalsDone) + " 条"
            });

            for (int i = 0; i < st.Lines.Count; i++) if (st.Lines[i].Ok) st.OkCount++;
            st.Ready = st.OkCount == st.Lines.Count;
            return st;
        }

        /// 结算：天数、人数、人心、钱决定评级；车损攒多了（路上硬闯太多）降一档
        public EndgameResult Settle(EndgameContext ctx, int carWear = 0)
        {
            var r = new EndgameResult();
            r.Day = ctx.Day <= 0 ? 1 : ctx.Day;
            r.Residents = ctx.Base != null ? ctx.Base.Residents.Count : 0;
            r.Cash = ctx.Cash;
            r.GoalsDone = ctx.GoalsDone;
            r.GoalsTotal = ctx.GoalsTotal;
            r.AvgMorale = AvgMoraleOf(ctx.Base);

            if (r.Day <= 60 && r.Residents >= 6 && r.AvgMorale >= 75f) r.Grade = "S";
            else if (r.Day <= 90 && r.Residents >= 4) r.Grade = "A";
            else if (r.Day <= 150) r.Grade = "B";
            else r.Grade = "C";

            if (carWear >= 4)
            {
                r.Grade = r.Grade == "S" ? "A" : (r.Grade == "A" ? "B" : "C");
                r.CarDamaged = true;
            }

            r.Text = "第 " + r.Day + " 天，" + r.Residents + " 个人挤进那辆" + "车，把据点门锁上。"
                   + (r.AvgMorale >= 70f ? "没人回头。" : "有人回头看了一眼。")
                   + " 山口的风比废墟里干净。"
                   + (r.CarDamaged ? "就是车身上全是新的坑和划痕——这一路你硬闯得太多。" : "");
            return r;
        }
    }
}

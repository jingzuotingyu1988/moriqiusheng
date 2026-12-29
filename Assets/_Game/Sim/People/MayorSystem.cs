// ============================================================
// 【域】Sim/People   【锁】新建区，未锁定（v1.0.7 委任市长）
// 职责：从居民里挑一个人当市长。同一时间只有一个。
//       市长不去干原岗位的活，但他的存在让全营地人心每天多回一点，
//       自己却更累（操心）。
// 规矩：纯 C#（不许 using UnityEngine）；不做任何界面判断，只改 Resident.IsMayor。
// 一功能一文件：人心怎么结算还是 MoraleSystem 的，这里只提供"市长加成"这个数。
// ============================================================
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.People
{
    public interface IMayorSystem
    {
        /// 全营地人心每天额外加多少
        float MoraleBonus { get; }
        /// 市长自己疲劳涨的倍数
        float FatigueMul { get; }

        /// 现在的市长（没有返回 null）
        Resident Mayor(BaseState baseState);
        /// 有没有人当市长
        bool HasMayor(BaseState baseState);

        /// 委任：先把老市长卸了
        bool Appoint(BaseState baseState, Resident r, out string line);
        /// 卸任
        bool Resign(BaseState baseState, out string line);
    }

    public class MayorSystem : IMayorSystem
    {
        readonly MayorConfig _cfg;

        public MayorSystem(MayorConfig cfg)
        {
            _cfg = cfg != null ? cfg : new MayorConfig();
        }

        public float MoraleBonus { get { return _cfg.MoraleBonus; } }
        public float FatigueMul { get { return _cfg.FatigueMul < 1f ? 1f : _cfg.FatigueMul; } }

        public Resident Mayor(BaseState baseState)
        {
            if (baseState == null || baseState.Residents == null) return null;
            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                var r = baseState.Residents[i];
                if (r != null && r.IsMayor) return r;
            }
            return null;
        }

        public bool HasMayor(BaseState baseState)
        {
            return Mayor(baseState) != null;
        }

        public bool Appoint(BaseState baseState, Resident r, out string line)
        {
            line = "";
            if (baseState == null) { line = "据点不可用"; return false; }
            if (r == null) { line = "没这个人"; return false; }

            var old = Mayor(baseState);
            if (old == r) { line = r.Name + " 已经是市长了"; return false; }

            string oldName = old != null ? old.Name : "";
            if (old != null) old.IsMayor = false;   // 同一时间只留一个

            r.IsMayor = true;
            line = old == null
                ? r.Name + " 当上区长（全营地人心每天 +" + _cfg.MoraleBonus.ToString("0") + "，他自己更累）"
                : oldName + " 卸任，" + r.Name + " 接任区长";
            return true;
        }

        public bool Resign(BaseState baseState, out string line)
        {
            line = "";
            var old = Mayor(baseState);
            if (old == null) { line = "本来就没市长"; return false; }

            old.IsMayor = false;
            line = old.Name + " 卸任了，现在群龙无首";
            return true;
        }
    }
}

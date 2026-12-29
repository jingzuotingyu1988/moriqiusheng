// ============================================================
// 【域】Data/Runtime   【锁】L1 未锁定
// 职责：现金、欠薪、欠了几天。只存状态，规则在 Sim/Economy。
// 纯 C#，不引用 UnityEngine。
// ============================================================
namespace Game.Data.Runtime
{
    public class Wallet
    {
        /// 手上的现金（元）
        public int Cash;
        /// 欠着没发的工资（元）
        public int Debt;
        /// 连续欠薪天数（补发了就归零）
        public int ArrearsDays;

        public Wallet(int cash = 0)
        {
            Cash = cash < 0 ? 0 : cash;
        }

        public void Clear(int cash)
        {
            Cash = cash < 0 ? 0 : cash;
            Debt = 0;
            ArrearsDays = 0;
        }

        /// 能不能一次把欠薪补齐
        public bool CanPayDebt { get { return Debt > 0 && Cash >= Debt; } }
    }
}

using System;

namespace Game.Sim.Plan
{
    /// v0.48：撤离八项凑齐了要不要主动喊一声。
    /// 单独拎出来是因为"该不该弹"是个纯判断，能被断言钉住，不用起整个游戏。
    public static class EndgameReminder
    {
        /// 只喊一次；不齐了（路上丢货、修车又欠保养）就重新武装。
        /// 已经在路上、已经结算的，不喊。
        public static bool ShouldNotify(EndgameStatus st, bool alreadyNotified, bool ended, bool endingOpen, bool onRoad)
        {
            if (ended || endingOpen || onRoad) return false;
            if (st == null || !st.Ready) return false;
            return !alreadyNotified;
        }

        /// 弹之前先判断"条件还在不在齐"——不齐就把标记清掉，下次凑齐再喊
        public static bool KeepArmed(EndgameStatus st, bool alreadyNotified)
        {
            if (st == null || !st.Ready) return false;
            return alreadyNotified;
        }

        public static string ToastOf(EndgameStatus st)
        {
            int ok = st != null ? st.OkCount : 0;
            int total = st != null ? st.Total : 0;
            return "撤离条件全齐了（" + ok + "/" + total + "）——清单页右上角「撤离准备」就能出发";
        }
    }
}

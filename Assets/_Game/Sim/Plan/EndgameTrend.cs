using System;
using System.Collections.Generic;

namespace Game.Sim.Plan
{
    /// v0.50：八项每天涨了多少、掉了多少。
    /// 数据全部来自每天真实拍下的快照，不估、不猜——没有两天数据就说"不知道要多久"。
    public class EndgameTrend
    {
        int _lastDay = int.MinValue;
        readonly List<int> _last = new List<int>();
        readonly List<float> _rate = new List<float>();

        bool _hasRate;   // 真拍够两天、算出了速度才算有数据（拍一天不算）
        public bool HasData { get { return _hasRate; } }
        public int LastDay { get { return _lastDay; } }

        /// 每天调一次（内部判断"天数没变就不记"）
        public void Observe(int day, EndgameStatus st)
        {
            if (st == null || st.Lines == null || st.Lines.Count == 0) return;

            if (_last.Count != st.Lines.Count)
            {
                _last.Clear(); _rate.Clear();
                for (int i = 0; i < st.Lines.Count; i++) { _last.Add(st.Lines[i].HaveNum); _rate.Add(0f); }
                _lastDay = day;
                return;
            }
            if (day == _lastDay) return;

            int dd = day - _lastDay;
            if (dd <= 0) { _lastDay = day; return; }   // 读档回退，重来

            for (int i = 0; i < st.Lines.Count; i++)
                _rate[i] = (st.Lines[i].HaveNum - _last[i]) / (float)dd;
            _hasRate = true;
            for (int i = 0; i < st.Lines.Count; i++)
                _last[i] = st.Lines[i].HaveNum;
            _lastDay = day;
        }

        /// 第 i 项每天的变化量（正 = 在涨）
        public float RateOf(int index)
        {
            if (index < 0 || index >= _rate.Count) return 0f;
            return _rate[index];
        }

        /// 第 i 项还有几天能补够；补不上或没数据 → 999
        public float DaysNeeded(int index, EndgameLine line)
        {
            if (line == null || line.Ok) return 0f;
            if (string.IsNullOrEmpty(line.Unit)) return 999f;                 // 动作型（造车/保养），按天算不出来
            if (!HasData || index < 0 || index >= _rate.Count) return 999f;    // 还没攒够两天数据
            int gap = line.NeedNum - line.HaveNum;
            if (gap <= 0) return 0f;
            float r = _rate[index];
            if (r <= 0.0001f) return 500f;                                     // 在掉或不动，比"慢慢涨"更没谱
            return gap / r;
        }
    }
}


// ============================================================
// 【域】Sim/People   【锁】新建区，未锁定（v1.0.4 居民疲劳）
// 职责：干活会累、歇着会恢复；疲劳过高时产出打折。
// 规矩：纯逻辑，不碰 Unity、不碰文件；产出折扣由车间/农田自己来问 AverageEff。
// 说明：为什么不做"按件打折"——车间每人每天本来就是 1 件（industry.json 里
//       PiecesPerWorkerPerDay = 1），1 × 0.55 保底还是 1，等于没效果。
//       所以改成把系数交给车间/农田，让它们用累加器攒够整数才出一件。
//       这样 2 个人一天只有 1.1 件的产出，第二天再补 0.1，长期就是打了 55 折。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.People
{
    public interface IFatigueSystem
    {
        /// <summary>一天一结：在岗的涨疲劳，不在岗的往下恢复。</summary>
        void Day(IList<Resident> rs, IList<string> workingJobs);

        /// <summary>这个人的产出系数 0.55 ~ 1.0。</summary>
        float EffFactor(Resident r);

        /// <summary>某个岗位所有人的平均系数；没这个人返回 1.0（不拖累别人）。</summary>
        float AverageEff(IList<Resident> rs, string jobId);

        /// <summary>"疲劳 62（产出 78%）"给界面用。</summary>
        string Line(Resident r);
    }

    public class FatigueSystem : IFatigueSystem
    {
        public const float Max = 100f;

        readonly FatigueConfig _cfg;

        /// v1.0.7：市长疲劳涨的倍数（由 GameBootstrap 注入；不注入 = 1.0）
        float _mayorMul = 1f;
        public void SetMayorFatigueMul(float mul) { _mayorMul = mul < 1f ? 1f : mul; }

        public FatigueSystem(FatigueConfig cfg)
        {
            _cfg = cfg != null ? cfg : new FatigueConfig();
        }

        public void Day(IList<Resident> rs, IList<string> workingJobs)
        {
            if (rs == null) return;

            for (int i = 0; i < rs.Count; i++)
            {
                Resident r = rs[i];
                if (r == null) continue;

                float f = r.Fatigue < 0f ? 0f : r.Fatigue;

                if (IsWorking(r, workingJobs))
                {
                    if (r.RestDays > 0)
                    {
                        f -= _cfg.RestRecover;   // v1.0.5：放假的这天不涨还回血
                        r.RestDays--;
                        if (r.RestDays < 0) r.RestDays = 0;
                    }
                    else f += _cfg.PerWorkDay * (r.IsMayor && _mayorMul > 1f ? _mayorMul : 1f);
                }
                else f -= _cfg.IdleRecover;

                if (f < 0f) f = 0f;
                if (f > Max) f = Max;
                r.Fatigue = f;
            }
        }

        public float EffFactor(Resident r)
        {
            if (r == null) return 1f;

            float f = r.Fatigue < 0f ? 0f : r.Fatigue;
            float low = _cfg.LowThreshold;
            if (f <= low) return 1f;

            float span = Max - low;
            if (span <= 0f) return 1f;

            float t = (f - low) / span;
            if (t > 1f) t = 1f;

            float eff = 1f - t * (1f - _cfg.MinEfficiency);
            return eff < _cfg.MinEfficiency ? _cfg.MinEfficiency : eff;
        }

        public float AverageEff(IList<Resident> rs, string jobId)
        {
            if (rs == null || string.IsNullOrEmpty(jobId)) return 1f;

            float sum = 0f;
            int n = 0;
            for (int i = 0; i < rs.Count; i++)
            {
                Resident r = rs[i];
                if (r == null || r.Job != jobId) continue;
                sum += EffFactor(r);
                n++;
            }
            return n == 0 ? 1f : sum / n;
        }

        public string Line(Resident r)
        {
            float f = (r == null || r.Fatigue < 0f) ? 0f : r.Fatigue;
            int pct = (int)(EffFactor(r) * 100f + 0.5f);
            return "疲劳 " + (int)f + "（产出 " + pct + "%）";
        }

        static bool IsWorking(Resident r, IList<string> jobs)
        {
            if (r == null || string.IsNullOrEmpty(r.Job)) return false;
            if (jobs == null) return !IsIdleJob(r.Job);   // 没给清单 = 只要不是待业就算在岗

            for (int i = 0; i < jobs.Count; i++)
                if (jobs[i] == r.Job) return true;
            return false;
        }

        /// 待业 / 没岗位的人不算在岗，这天该回血
        static bool IsIdleJob(string job)
        {
            return job == "idle" || job == "none" || job == "unemployed";
        }
    }
}

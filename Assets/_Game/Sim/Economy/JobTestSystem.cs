// ============================================================
// 【域】Sim/Economy   【锁】L1 未锁定
// 职责：入职考核。从题库里按行业抽几道题，按答对率定岗位等级。
// 对外接口：IJobTestSystem
// 规矩：纯 C#（不许 using UnityEngine）；题目全部来自 economy.json，代码里不写题库。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;

namespace Game.Sim.Economy
{
    public interface IJobTestSystem
    {
        /// 抽题：同一份考卷（tag + seed 相同）抽出来的顺序是固定的，界面上重进也一样
        List<QuizQuestionDef> Pick(string tag, int seed);
        /// 答对几题 → 几级（1 级临时工 / 2 级 / 3 级）
        int TierOf(int correct);
        int QuestionCount { get; }
        int PassTier2 { get; }
        int PassTier3 { get; }
    }

    public class JobTestSystem : IJobTestSystem
    {
        readonly EconomyConfig _cfg;
        readonly List<QuizQuestionDef> _bank = new List<QuizQuestionDef>();

        public JobTestSystem(EconomyConfig cfg)
        {
            _cfg = cfg ?? new EconomyConfig();
            if (_cfg.Quiz != null) _bank.AddRange(_cfg.Quiz);
        }

        public int QuestionCount { get { return _cfg.QuestionCount < 1 ? 1 : _cfg.QuestionCount; } }
        public int PassTier2 { get { return _cfg.Tier2MinCorrect; } }
        public int PassTier3 { get { return _cfg.Tier3MinCorrect; } }

        public List<QuizQuestionDef> Pick(string tag, int seed)
        {
            var pool = new List<QuizQuestionDef>();
            for (int i = 0; i < _bank.Count; i++)
            {
                var q = _bank[i];
                if (q == null) continue;
                if (string.IsNullOrEmpty(tag) || q.Tag == tag) pool.Add(q);
            }

            // Fisher-Yates，种子固定 → 同一份卷
            var rng = new Random(seed);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
            }

            int need = QuestionCount;
            if (pool.Count > need) pool.RemoveRange(need, pool.Count - need);
            return pool;
        }

        public int TierOf(int correct)
        {
            if (correct >= PassTier3) return 3;
            if (correct >= PassTier2) return 2;
            return 1;
        }
    }
}

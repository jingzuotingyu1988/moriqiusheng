// ============================================================
// 【域】Sim/Survival   【锁】L1 未锁定
// 职责：饥饿/口渴/体力/体温 的衰减规则。
// 对外接口：ISurvivalSystem
// 规矩：纯 C#（不许 using UnityEngine）；数值全部来自 SurvivalConfig。
// ============================================================
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Survival
{
    public interface ISurvivalSystem
    {
        void Tick(float deltaTime, PlayerState player, bool isNight);
    }

    public class SurvivalSystem : ISurvivalSystem
    {
        readonly SurvivalConfig _cfg;

        /// v36：一天拉长到 30 分钟后，每分钟的数值必须按比例缩，否则一天掉三倍的量。
        /// 规则：配置里的"每分钟"是按 ReferenceDaySeconds（默认 600 秒）调好的，
        /// 实际一天 N 秒 → 现实每分钟只该生效 600/N。
        readonly float _dayScale;

        public SurvivalSystem(SurvivalConfig cfg) : this(cfg, 0f) { }

        public SurvivalSystem(SurvivalConfig cfg, float dayLengthSeconds)
        {
            _cfg = cfg ?? new SurvivalConfig();
            float refDay = _cfg.ReferenceDaySeconds > 0f ? _cfg.ReferenceDaySeconds : 600f;
            float day = dayLengthSeconds > 0f ? dayLengthSeconds : refDay;
            _dayScale = refDay / day;
        }

        /// 这个速率"一天掉多少"（一天 = ReferenceDaySeconds，换算后与真实一天无关，供断言核对）
        public float PerDay(float perMinute) { return perMinute * (_cfg.ReferenceDaySeconds / 60f); }

        public void Tick(float deltaTime, PlayerState player, bool isNight)
        {
            if (player == null || player.IsDead) return;

            float minutes = (deltaTime / 60f) * _dayScale;

            float dHunger = -_cfg.HungerPerMinute * minutes;
            float dThirst = -_cfg.ThirstPerMinute * minutes;
            // 体力：持续消耗 + 持续回流（跑动时的额外消耗在 PlayerMover 里扣）
            float dStamina = (_cfg.StaminaRecoverPerMinute - _cfg.StaminaPerMinute) * minutes;

            // 夜里掉温，白天回温
            float dWarmth = isNight
                ? -_cfg.WarmthPerMinuteNight * minutes
                : _cfg.WarmthRecoverPerMinuteDay * minutes;

            player.Apply(dHunger, dThirst, dWarmth, dStamina);
        }
    }
}

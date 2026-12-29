// ============================================================
// 【域】Core/Clock   【锁】L1 未锁定
// 职责：游戏时钟。负责昼夜推进 + 每 0.2 秒发一次 TickEvent。
// 规矩：其他系统不许自己用 Time.deltaTime 推进逻辑，一律订阅 TickEvent。
// 注意：命名空间不能叫 Game.Core.Time，会跟 UnityEngine.Time 撞名。
// ============================================================
using UnityEngine;
using Game.Core.Events;

namespace Game.Core.Clock
{
    public class GameClock : MonoBehaviour
    {
        [Header("一天等于多少秒真实时间（v36：1800 = 现实 30 分钟过一天）")]
        public float DayLengthSeconds = 1800f;

        [Header("逻辑心跳间隔（秒）")]
        public float TickInterval = 0.2f;

        [Header("夜晚区间（0~1，0 是日出）")]
        public float NightStart = 0.78f;
        public float NightEnd = 0.22f;

        public int Day { get; private set; }
        public float DayProgress { get; private set; }
        public bool IsNight { get { return DayProgress >= NightStart || DayProgress < NightEnd; } }
        public bool Paused { get; set; }

        float _tickTimer;

        void Awake()
        {
            Day = 1;
            DayProgress = 0.3f; // 从白天开局
        }

        void Update()
        {
            if (Paused || DayLengthSeconds <= 0f) return;

            float dt = Time.deltaTime;
            DayProgress += dt / DayLengthSeconds;
            if (DayProgress >= 1f)
            {
                DayProgress -= 1f;
                Day++;
                EventBus.Publish(new DayStartedEvent(Day));
            }

            _tickTimer += dt;
            while (_tickTimer >= TickInterval)
            {
                _tickTimer -= TickInterval;
                EventBus.Publish(new TickEvent(TickInterval, Day, DayProgress, IsNight));
            }
        }

        // 读档用：把时间恢复回去
        public void Restore(int day, float dayProgress)
        {
            Day = day < 1 ? 1 : day;
            DayProgress = Mathf.Clamp01(dayProgress);
        }

        /// v36：跳到一天里的某个时刻（0~1）。返回跳过了"一天的几分之几"，跨了几天由 out 带出。
        /// 睡觉、等天黑都走这里——时间要真走，饥饿/体温才跟着掉。
        public float SkipTo(float targetProgress, out int daysCrossed)
        {
            targetProgress = Mathf.Clamp01(targetProgress);
            float from = Mathf.Clamp01(DayProgress);
            float delta = targetProgress > from ? targetProgress - from : 1f - from + targetProgress;

            daysCrossed = 0;
            float p = from + delta;
            while (p >= 1f) { p -= 1f; daysCrossed++; }
            DayProgress = p >= 1f ? 0f : p;

            if (daysCrossed > 0)
            {
                Day += daysCrossed;
                EventBus.Publish(new DayStartedEvent(Day));
            }
            return delta;
        }

        /// 一天里的第几个小时（0~1 → 0~24）
        public float HourOfDay { get { return DayProgress * 24f; } }

        /// v27：整块时间跳过（跑商在路上）。天数 +1，落到白天 0.30 的位置，
        /// 照常发 DayStartedEvent，让工资/开销/卖货额度跟着结算。
        public void SkipToNextDay()
        {
            Day++;
            DayProgress = 0.30f;
            EventBus.Publish(new DayStartedEvent(Day));
        }
    }
}

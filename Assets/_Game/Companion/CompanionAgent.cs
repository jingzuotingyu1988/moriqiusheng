// ============================================================
// 【域】Companion   【锁】L1 未锁定
// 职责：同伴总控。订阅 TickEvent，每 N 拍决策一次，偶尔说句话。
// 规矩：本文件不许出现任何模型 / API 相关代码，全部藏在 IMouth 后面。
// ============================================================
using UnityEngine;
using Game.Core.Events;

namespace Game.Companion
{
    public class CompanionAgent : MonoBehaviour
    {
        public string DisplayName = "阿岚";
        public float DecideInterval = 1f;      // 多少秒决策一次
        public float SpeakChance = 0.08f;      // 每次决策有多少概率开口

        public IBrain Brain { get; set; }
        public IMouth Mouth { get; set; }
        public IBody Body { get; set; }

        /// <summary>v1.0.3：战斗组件（会打、会挨打）。可能为 null（骨架包里没有）。</summary>
        public CompanionCombat Combat;

        /// 由 GameBootstrap 提供当前上下文
        public System.Func<CompanionContext> ContextProvider;

        float _timer;

        void Awake()
        {
            if (Brain == null) Brain = new SimpleBrain();
            if (Mouth == null) Mouth = new FakeMouth();
            if (Body == null) Body = new BasicBody();
        }

        void OnEnable() { EventBus.Subscribe<TickEvent>(OnTick); }
        void OnDisable() { EventBus.Unsubscribe<TickEvent>(OnTick); }

        void OnTick(TickEvent e)
        {
            _timer += e.DeltaTime;
            if (_timer < DecideInterval) return;
            _timer = 0f;

            var ctx = ContextProvider != null ? ContextProvider() : new CompanionContext();
            var intent = Brain.Decide(ctx);

            if (intent == CompanionIntent.Talk)
            {
                Say("greet");
                return;
            }

            Body.Execute(intent);

            if (Random.value < SpeakChance)
            {
                if (ctx.IsNight) Say("night");
                else if (ctx.PlayerHunger < 30f) Say("hungry");
                else if (ctx.BagNearlyFull) Say("bagfull");
                else if (intent == CompanionIntent.Work) Say("work");
                else Say("idle");
            }
        }

        public void Say(string topic)
        {
            string text = Mouth != null ? Mouth.Say(topic) : "……";
            Debug.Log("[" + DisplayName + "] " + text);
            EventBus.Publish(new CompanionSaidEvent(text));
        }
    }
}

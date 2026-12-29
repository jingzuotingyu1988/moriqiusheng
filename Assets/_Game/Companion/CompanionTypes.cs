// ============================================================
// 【域】Companion   【锁】L1 未锁定
// 职责：AI 同伴的三件套接口：想什么(Brain)、说什么(Mouth)、做什么(Body)。
// ★ Mouth 是适配器：先接 FakeMouth（固定台词），以后换本地模型 / API 只换实现。
// ============================================================
namespace Game.Companion
{
    public enum CompanionIntent
    {
        Idle,    // 待着
        Follow,  // 跟你出门
        Work,    // 在据点干活
        Talk     // 主动找你说话
    }

    public struct CompanionContext
    {
        public int Day;
        public bool IsNight;
        public float PlayerHunger;
        public float PlayerThirst;
        public bool BagNearlyFull;
    }

    public interface IBrain
    {
        CompanionIntent Decide(CompanionContext ctx);
    }

    public interface IMouth
    {
        /// topic: greet / night / hungry / bagfull / idle / work / thanks
        string Say(string topic);
    }

    public interface IBody
    {
        void Execute(CompanionIntent intent);
        CompanionIntent Current { get; }
    }
}

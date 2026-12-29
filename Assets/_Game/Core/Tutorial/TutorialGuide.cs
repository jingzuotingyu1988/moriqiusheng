// ============================================================
// 【域】Core/Tutorial   【锁】新建区，未锁定（v0.80）
// 职责：新手引导的推进逻辑。只吃"走了多远/捡了没/造了没/盖了没/睡了没"，纯函数。
// 规矩：不碰 Unity、不碰存档文件、不自己发提示；谁要显示谁来读 Step。
// 说明：一次 Advance 会连着推进多步——老玩家走过 20 米就可能直接跳完，不用一步步陪跑。
// ============================================================
namespace Game.Core.Tutorial
{
    public class TutorialGuide
    {
        /// <summary>第一步要走够多少米</summary>
        public const float WalkMeters = 20f;

        /// <summary>开局这段时间内的"捡到东西"不算——那是新游戏白送的物资</summary>
        public const float ArmSeconds = 1.5f;

        public TutorialStep Step = TutorialStep.Walk;

        /// <summary>累计走了多少米（只用来判第一步）</summary>
        public float Walked;

        /// <summary>从开局到现在过了多少秒（用来卡 ArmSeconds）</summary>
        public float Elapsed;

        /// <summary>捡到过东西没有</summary>
        public bool Picked;

        public bool Done { get { return Step == TutorialStep.Done; } }

        public void Begin()
        {
            Step = TutorialStep.Walk;
            Walked = 0f;
            Elapsed = 0f;
            Picked = false;
        }

        /// <summary>读档后恢复。步数越界一律夹回合法范围。</summary>
        public void Set(int step, float walked)
        {
            if (step < 0) step = 0;
            if (step > (int)TutorialStep.Done) step = (int)TutorialStep.Done;
            Step = (TutorialStep)step;
            Walked = walked < 0f ? 0f : walked;
            Elapsed = ArmSeconds;   // 读档后立刻可计数，不用再等 1.5 秒
        }

        /// <summary>捡到东西时调。返回 true 表示"这次算数"。</summary>
        public bool NoteItem()
        {
            if (Elapsed < ArmSeconds) return false;
            if (Picked) return false;
            Picked = true;
            return true;
        }

        /// <summary>
        /// 推进一步。dt 是这帧过了多久，moved 是这帧走了多少米。
        /// 返回 true 表示步数变了（界面该刷新）。
        /// </summary>
        public bool Advance(float dt, float moved, bool crafted, bool built, bool slept)
        {
            if (Done) return false;

            if (dt > 0f) Elapsed += dt;
            if (moved > 0f && Step == TutorialStep.Walk) Walked += moved;

            bool changed = false;
            while (!Done)
            {
                bool ok;
                switch (Step)
                {
                    case TutorialStep.Walk: ok = Walked >= WalkMeters; break;
                    case TutorialStep.Pickup: ok = Picked; break;
                    case TutorialStep.Craft: ok = crafted; break;
                    case TutorialStep.Build: ok = built; break;
                    case TutorialStep.Sleep: ok = slept; break;
                    default: ok = false; break;
                }
                if (!ok) break;
                Step = (TutorialStep)((int)Step + 1);
                changed = true;
            }
            return changed;
        }
    }
}

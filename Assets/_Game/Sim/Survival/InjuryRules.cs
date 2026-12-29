// ============================================================
// 【域】Sim/Survival   【锁】L1 未锁定
// 职责：骨折与发烧这两样"拖着你不让你好好干活"的伤，纯规则。
//       骨折来自一次重击（摔、被撞、被怪扑倒），发烧是感染拖久了烧起来。
// 规矩：纯 C#；数字按"游戏内一天"给，界面和 Tick 都来这儿取，别各写一套。
// 口径（真实参考）：骨折卧床 6–8 周、夹板固定 4 周才能负重；发烧 38.5℃ 以上要退烧，
//       亏体力、掉血；伤口感染 3 天不退烧就该用抗生素。这里按"一天"缩到游戏节奏。
// ============================================================
namespace Game.Sim.Survival
{
    public static class InjuryRules
    {
        // —— 骨折 ——
        public const float FractureHealPerDay = 4f;      // 自己长好：一天 4 点，25 天才好（现实 6–8 周）
        public const float FractureCarryMax = 0.30f;     // 最重时负重上限少三成（背不动东西）
        public const float FractureMoveMax = 0.35f;      // 移速少三成半（瘸）
        public const float SplintCut = 40f;              // 一副夹板压 40 点
        public const float FractureHitThreshold = 25f;   // 一次挨 25 点以上的打才可能骨折

        // —— 发烧 ——
        public const float FeverHealPerDay = 15f;        // 不烧了以后一天退 15
        public const float FeverStaminaPerDay = 0.40f;   // 每天掉体力 = 烧的温度 × 0.4
        public const float FeverDamageAbove = 60f;       // 烧过 60 才开始掉血（高烧伤身）
        public const float FeverDamageFactor = 0.30f;
        public const float PillCut = 30f;                // 一片药压 30（配合绷带治感染）
        public const float FeverFromInfection = 40f;     // 感染过 40 就开始发烧
        public const float FeverGainPerDay = 25f;        // 感染拖着的每天烧上去
        public const float FeverishLine = 20f;           // 过 20 就算发烧（界面亮条）

        /// 骨折对负重上限的影响（1 = 没伤）
        public static float CarryMul(float fracture)
        {
            if (fracture <= 0f) return 1f;
            if (fracture > 100f) fracture = 100f;
            return 1f - FractureCarryMax * (fracture / 100f);
        }

        /// 骨折对移速的影响（1 = 没伤）
        public static float MoveMul(float fracture)
        {
            if (fracture <= 0f) return 1f;
            if (fracture > 100f) fracture = 100f;
            return 1f - FractureMoveMax * (fracture / 100f);
        }

        /// 一天之后骨折剩多少（dayFrac = 这一跳占一天的几分之几）
        public static float FractureAfter(float fracture, float dayFrac)
        {
            if (fracture <= 0f) return 0f;
            float v = fracture - FractureHealPerDay * dayFrac;
            return v < 0f ? 0f : v;
        }

        /// 一天之后发烧剩多少（感染压下去了才退；还感染着就继续爬）
        public static float FeverAfter(float fever, float infection, float dayFrac)
        {
            float v = fever;
            if (infection >= FeverFromInfection) v += FeverGainPerDay * dayFrac;   // 伤口没好，烧不退
            else v -= FeverHealPerDay * dayFrac;
            if (v < 0f) return 0f;
            return v > 100f ? 100f : v;
        }

        /// 发烧每天吃掉多少体力
        public static float FeverStaminaDrain(float fever, float dayFrac)
        {
            if (fever <= 0f) return 0f;
            return fever * FeverStaminaPerDay * dayFrac;
        }

        /// 高烧每天掉多少血
        public static float FeverDamage(float fever, float dayFrac)
        {
            if (fever <= FeverDamageAbove) return 0f;
            return (fever - FeverDamageAbove) * FeverDamageFactor * dayFrac;
        }

        /// 一次挨打要不要折（概率由调用方抽，这里只判门槛）
        public static bool MayFracture(float hitAmount)
        {
            return hitAmount >= FractureHitThreshold;
        }

        /// 一句话说清现在什么样（界面 / 提示用）
        public static string Describe(float fracture, float fever)
        {
            if (fracture <= 0.5f && fever <= FeverishLine) return "";
            if (fracture > 0.5f && fever > FeverishLine) return "又瘸又烧";
            if (fracture > 0.5f) return fracture >= 50f ? "腿断了，走不快也背不动" : "骨头没长好，还瘸";
            return fever >= 60f ? "高烧，掉血" : "低烧，浑身没劲";
        }
    }
}

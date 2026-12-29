// ============================================================
// 【域】Sim/Survival   【锁】L1 未锁定
// 职责：外伤与感染——"死不了但拖着你"的那种伤。
//       被咬一口不会立刻死，但伤口不处理会一直掉血，烂下去会感染，感染重了直接要命。
// 对外接口：IInjurySystem
// 规矩：纯 C#（不许 using UnityEngine）；只改 PlayerState 的 Wound / Infection / Health。
// 口径（v39）：「每天」指游戏内一天，跟饥饿口渴一样按"一天总量守恒"换算，
//       所以改 DayLengthSeconds 不会让伤势变快变慢。
// ============================================================
using System;
using Game.Data.Runtime;

namespace Game.Sim.Survival
{
    /// 一次心跳之后要不要给界面报点东西
    public class InjuryTickResult
    {
        public bool Changed;      // 数值动过（界面可以重绘）
        public float Damage;      // 这一跳掉的血
        public bool JustInfected; // 这一跳从"没感染"变成"感染了"（要弹提示）
        public float StaminaDrain; // v0.59：发烧这一跳吃掉多少体力
        public bool JustFeverish;  // v0.59：这一跳烧起来了
    }

    public interface IInjurySystem
    {
        /// 被咬/被打：加外伤，外伤到一定程度开始感染
        void Hurt(PlayerState player, float amount);
        /// 包扎：外伤大减、感染减轻。成功返回说明，失败返回 null
        string Treat(PlayerState player);
        /// v0.59：被打断骨头（骨折 0–100，越重越背不动、走不快）
        void HurtBone(PlayerState player, float amount);
        /// v0.59：发烧往上加（感染拖久了会烧）
        void AddFever(PlayerState player, float amount);
        /// v0.59：上夹板。成功返回说明，没伤/没断骨返回 null
        string Splint(PlayerState player);
        /// v0.59：骨折好了没有（界面 / 负重换算用）
        bool IsBoneBroken(PlayerState player);
        /// 每帧心跳
        InjuryTickResult Tick(float deltaTime, PlayerState player);
        /// 现在是不是带伤（界面用）
        bool IsInjured(PlayerState player);
    }

    public class InjurySystem : IInjurySystem
    {
        // —— 数值（全部按"一个参考日 600 秒"给，运行时再换算）——
        public const float NaturalHealPerDay = 10f;   // 外伤自己愈合的速度（慢，逼你去包）
        public const float BleedAboveWound = 30f;     // 外伤超过这个数才开始流血
        public const float BleedFactor = 0.4f;        // 每天掉血 = 外伤 × 这个数
        public const float InfectAboveWound = 60f;    // 外伤超过这个数、又不包扎，就开始感染
        public const float InfectGainPerDay = 20f;    // 感染每天涨多少
        public const float InfectionBleedFactor = 0.5f; // 感染每天额外掉血 = 感染 × 这个数
        public const float SevereInfection = 80f;     // 重感染线
        public const float SevereExtraPerDay = 10f;   // 重感染每天再多掉的血
        public const float TreatWoundCut = 45f;       // 一包绷带能压下去多少外伤
        public const float TreatInfectionCut = 25f;   // 以及多少感染

        readonly float _referenceDaySeconds;
        readonly float _dayLengthSeconds;

        public InjurySystem() : this(600f, 600f) { }

        public InjurySystem(float dayLengthSeconds, float referenceDaySeconds)
        {
            _dayLengthSeconds = dayLengthSeconds > 1f ? dayLengthSeconds : 600f;
            _referenceDaySeconds = referenceDaySeconds > 1f ? referenceDaySeconds : 600f;
        }

        /// 一天被拉长了几倍（0.333 = 现实 30 分钟一天 vs 基准 10 分钟）
        float DayScale { get { return _referenceDaySeconds / _dayLengthSeconds; } }

        public bool IsInjured(PlayerState player)
        {
            return player != null && (player.Wound > 0.5f || player.Infection > 0.5f
                                      || player.Fracture > 0.5f || player.Fever > 0.5f);
        }

        // ---------------- v0.59：骨折 / 发烧 ----------------

        public void HurtBone(PlayerState player, float amount)
        {
            if (player == null || amount <= 0f || player.IsDead) return;
            float v = player.Fracture + amount;
            player.SetFracture(v > 100f ? 100f : v);
        }

        public void AddFever(PlayerState player, float amount)
        {
            if (player == null || amount <= 0f || player.IsDead) return;
            float v = player.Fever + amount;
            player.SetFever(v > 100f ? 100f : v);
        }

        public bool IsBoneBroken(PlayerState player)
        {
            return player != null && player.Fracture > 0.5f;
        }

        /// 上夹板：压 40 点（现实里是固定 + 静养，这里压一截，剩下的靠时间）
        public string Splint(PlayerState player)
        {
            if (player == null) return null;
            if (player.Fracture <= 0.5f) return "骨头没事，不用夹";

            float f = player.Fracture - InjuryRules.SplintCut;
            player.SetFracture(f < 0f ? 0f : f);
            return "夹板固定好：骨折剩 " + player.Fracture.ToString("0")
                   + (player.Fracture <= 0.5f ? "（接上了）" : "，还得养 " +
                      Math.Ceiling(player.Fracture / InjuryRules.FractureHealPerDay).ToString("0") + " 天");
        }

        public void Hurt(PlayerState player, float amount)
        {
            if (player == null || amount <= 0f || player.IsDead) return;
            float w = player.Wound + amount;
            player.SetWound(w > 100f ? 100f : w);
        }

        public string Treat(PlayerState player)
        {
            if (player == null) return null;
            if (player.Wound <= 0.5f && player.Infection <= 0.5f) return "身上没伤，不用包";

            float w = player.Wound - TreatWoundCut;
            float i = player.Infection - TreatInfectionCut;
            player.SetWound(w < 0f ? 0f : w);
            player.SetInfection(i < 0f ? 0f : i);

            return "包扎完：外伤剩 " + player.Wound.ToString("0") + "，感染剩 " + player.Infection.ToString("0");
        }

        public InjuryTickResult Tick(float deltaTime, PlayerState player)
        {
            var r = new InjuryTickResult();
            if (player == null || player.IsDead || deltaTime <= 0f) return r;
            if (player.Wound <= 0f && player.Infection <= 0f
                && player.Fracture <= 0f && player.Fever <= 0f) return r;   // v0.59：骨折/发烧也得走这一趟

            // 这一跳等于"几分之一天"
            float dayFrac = deltaTime * DayScale / _referenceDaySeconds;

            // 1) 外伤自己慢慢长好
            if (player.Wound > 0f)
            {
                float w = player.Wound - NaturalHealPerDay * dayFrac;
                player.SetWound(w < 0f ? 0f : w);
                r.Changed = true;
            }

            // 2) 外伤重、又没包 → 感染往上爬
            bool hadInfection = player.Infection > 0.5f;
            if (player.Wound >= InfectAboveWound)
            {
                float i = player.Infection + InfectGainPerDay * dayFrac;
                player.SetInfection(i > 100f ? 100f : i);
                r.Changed = true;
            }

            // 3) 流血：外伤 + 感染都算
            float dmg = 0f;
            if (player.Wound > BleedAboveWound)
                dmg += (player.Wound - BleedAboveWound) * BleedFactor * dayFrac;

            if (player.Infection > 0f)
            {
                dmg += player.Infection * InfectionBleedFactor * dayFrac;
                if (player.Infection >= SevereInfection) dmg += SevereExtraPerDay * dayFrac;
            }

            if (dmg > 0f)
            {
                player.Damage(dmg);
                r.Damage = dmg;
            }

            if (!hadInfection && player.Infection > 0.5f)
            {
                r.JustInfected = true;
                r.Changed = true;
            }

            // 4) v0.59 骨折：慢慢自己长，长好之前背不动也走不快
            if (player.Fracture > 0f)
            {
                player.SetFracture(InjuryRules.FractureAfter(player.Fracture, dayFrac));
                r.Changed = true;
            }

            // 5) v0.59 发烧：伤口还感染着就一直烧，感染压下去才退
            bool wasFeverish = player.Fever > InjuryRules.FeverishLine;
            if (player.Fever > 0f || player.Infection >= InjuryRules.FeverFromInfection)
            {
                player.SetFever(InjuryRules.FeverAfter(player.Fever, player.Infection, dayFrac));
                r.Changed = true;
            }
            if (!wasFeverish && player.Fever > InjuryRules.FeverishLine)
            {
                r.JustFeverish = true;
                r.Changed = true;
            }

            // 6) 发烧的代价：每天掉体力，高烧掉血
            float feverStam = InjuryRules.FeverStaminaDrain(player.Fever, dayFrac);
            if (feverStam > 0f)
            {
                player.Apply(0f, 0f, 0f, -feverStam);
                r.StaminaDrain = feverStam;
                r.Changed = true;
            }
            float feverDmg = InjuryRules.FeverDamage(player.Fever, dayFrac);
            if (feverDmg > 0f)
            {
                player.Damage(feverDmg);
                r.Damage += feverDmg;
            }

            return r;
        }
    }
}

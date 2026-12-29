
// ============================================================
// 【域】Companion   【锁】新建区，未锁定（v1.0.3 同伴参战）
// 职责：同伴会打怪、会挨打、快死了会退、倒了自己爬起来。
// 规矩：数值全在本文件顶上（还没进 json）；不接管走路（走路还是 CompanionBody）。
// 说明：为什么同伴比玩家弱——玩家手枪 34 点 / 18 米，同伴 11 点 / 13 米。
//       同伴是"帮手"不是"主角"，玩家站着不动靠同伴清场，那玩家就没意义了。
//       为什么倒了不永久死——第一版只有 1 个同伴，死了玩家会直接骂街。
//       倒地 0.6 秒自己起来，血只剩 30%，等于"你差点把他害死"的惩罚。
// ============================================================
using UnityEngine;
using Game.Core.Audio;
using Game.Core.Bootstrap;
using Game.Core.Events;
using Game.View;

namespace Game.Companion
{
    public class CompanionCombat : MonoBehaviour
    {
        public const float DefaultDamage = 11f;
        public const float DefaultRange = 13f;
        public const float DefaultInterval = 1.3f;
        public const float DefaultMaxHp = 80f;

        /// <summary>倒地后多久自己起来。</summary>
        public const float DownSeconds = 0.6f;

        /// <summary>起来时剩多少血（占上限比例）。</summary>
        public const float ReviveRatio = 0.3f;

        /// <summary>怪这一口改咬同伴的概率。</summary>
        public const float BiteCompanionChance = 0.3f;

        /// <summary>同伴离怪多远算"在嘴边"（攻击距离的倍数）。</summary>
        public const float BiteReachFactor = 1.4f;

        [Header("攻击距离（米）")]
        public float Range = DefaultRange;

        [Header("每下伤害")]
        public float Damage = DefaultDamage;

        [Header("出手间隔（秒）")]
        public float Interval = DefaultInterval;

        [Header("血上限")]
        public float MaxHp = DefaultMaxHp;

        [Header("血量低于这个比例就退（不打了）")]
        public float RetreatHpRatio = 0.3f;

        [Header("后退速度（米/秒）")]
        public float RetreatSpeed = 3.4f;

        /// <summary>当前血。读档/新游戏都通过 ResetHp 设。</summary>
        public float CurrentHp { get; private set; }

        public bool IsAlive { get { return CurrentHp > 0f; } }

        /// <summary>正躺在地上。</summary>
        public bool IsDown { get { return _downT > 0f; } }

        float _cd;
        float _downT;

        /// <summary>血量初始化。hp <= 0（老档/新游戏）按满血。</summary>
        public void ResetHp(float hp)
        {
            CurrentHp = NormalizeHp(hp, MaxHp);
            _downT = 0f;
            _cd = 0f;
        }

        void Start()
        {
            if (CurrentHp <= 0f) CurrentHp = MaxHp;
        }

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Clock == null) return;
            if (b.Clock.Paused || b.Player.IsDead) return;

            // 倒地计时：到点自己爬起来，血只回到三成
            if (_downT > 0f)
            {
                _downT -= Time.deltaTime;
                if (_downT <= 0f) CurrentHp = HpAfterRevive(MaxHp);
                return;
            }

            if (_cd > 0f) _cd -= Time.deltaTime;

            EnemyView near = NearestEnemy();
            if (near == null) return;

            // 快死了就不打了，往反方向退
            if (CurrentHp <= MaxHp * RetreatHpRatio)
            {
                Retreat(near);
                return;
            }

            if (_cd > 0f) return;

            float d = Vector3.Distance(transform.position, near.transform.position);
            if (d > Range) return;

            _cd = Interval;
            near.TakeDamage(Damage);
            EventBus.Publish(new SfxCueEvent(SfxId.Chop));   // 同伴用的是近身打，先借砍的声音
        }

        /// <summary>挨打。血到 0 就倒，不销毁。</summary>
        public void TakeDamage(float dmg)
        {
            if (dmg <= 0f || _downT > 0f || CurrentHp <= 0f) return;

            CurrentHp = ApplyDamage(CurrentHp, dmg);
            if (CurrentHp <= 0f)
            {
                _downT = DownSeconds;
                EventBus.Publish(new ToastEvent("同伴被打倒了"));
            }
        }

        void Retreat(EnemyView threat)
        {
            Vector3 away = transform.position - threat.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) return;
            away = away.normalized * (RetreatSpeed * Time.deltaTime);

            // 有 CharacterController 就交给它推，直接改 position 会跟它打架
            var cc = GetComponent<CharacterController>();
            if (cc != null && cc.enabled) cc.Move(away);
            else transform.position = transform.position + away;
        }

        EnemyView NearestEnemy()
        {
            EnemyView[] all = FindObjectsOfType<EnemyView>();
            if (all == null || all.Length == 0) return null;

            EnemyView best = null;
            float bestD = float.MaxValue;
            Vector3 me = transform.position;

            for (int i = 0; i < all.Length; i++)
            {
                EnemyView e = all[i];
                if (e == null || e.Hp <= 0f) continue;
                float d = Vector3.Distance(me, e.transform.position);
                if (d > Range * 2f) continue;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        // ---------------- 纯函数（断言直接测这几个） ----------------

        /// <summary>这一口咬谁：同伴活着、在嘴边、掷骰过了，才咬同伴。</summary>
        public static bool ShouldBiteCompanion(float roll, bool compAlive, float compDist, float attackRange)
        {
            if (!compAlive) return false;
            if (compDist > attackRange * BiteReachFactor) return false;
            return roll < BiteCompanionChance;
        }

        /// <summary>扣血不会扣成负数。</summary>
        public static float ApplyDamage(float hp, float dmg)
        {
            float left = hp - dmg;
            return left < 0f ? 0f : left;
        }

        /// <summary>读档/新游戏的初血：没记过（<=0）按满血，超上限按上限。</summary>
        public static float NormalizeHp(float hp, float maxHp)
        {
            if (hp <= 0f) return maxHp;
            return hp > maxHp ? maxHp : hp;
        }

        /// <summary>爬起来剩多少血。</summary>
        public static float HpAfterRevive(float maxHp)
        {
            return maxHp * ReviveRatio;
        }
    }
}

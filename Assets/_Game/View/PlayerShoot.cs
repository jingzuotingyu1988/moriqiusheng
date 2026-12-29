
// ============================================================
// 【域】View   【锁】新建区，未锁定（v1.0.2 玩家开枪）
// 职责：Q 键 / 移动端"枪"键 → 找枪 → 查弹 → 扣体力 → 生成子弹 → 到达时扣血。
// 规矩：伤害、射程、射速全部从 RangedSystem 取，这里不写任何数值；
//       不取代近战——F 还是砍，Q 才是开枪，两个键互不抢。
// 说明：打不到东西也照开（空放一枪），因为"扣了子弹却没声音"比"空放"更像 bug。
// ============================================================
using UnityEngine;
using Game.Control;
using Game.Core.Audio;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Core.Events;
using Game.Sim.Water;

namespace Game.View
{
    public class PlayerShoot : MonoBehaviour
    {
        [Header("每次开枪消耗体力")]
        public float StaminaCost = 3f;

        [Header("锥形判定角度（度）")]
        public float ConeDegrees = 60f;

        float _cd;

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Clock == null) return;
            if (b.Clock.Paused || b.Player.IsDead) return;

            if (_cd > 0f) _cd -= Time.deltaTime;
            if (!InputReader.ShootDown || _cd > 0f) return;

            ItemDef gun = b.Ranged.BestGun(b.Bag, b.ItemCfg.Items);
            if (gun == null)
            {
                EventBus.Publish(new ToastEvent("手里没枪，造一把或者去捡"));
                return;
            }

            string why;
            if (!b.Ranged.CanFire(b.Bag, gun, out why))
            {
                EventBus.Publish(new ToastEvent(why));
                return;
            }

            if (b.Player.Stamina < StaminaCost)
            {
                EventBus.Publish(new ToastEvent("没力气了，先歇一下"));
                return;
            }

            _cd = b.Ranged.Interval(gun);
            b.Player.Apply(0f, 0f, 0f, -StaminaCost);
            // v1.3.0 水A3：射击额外扣口渴（数值走 water.json）
            if (b.Water != null) b.Water.ApplyActivityThirst(b.Player, WaterActivity.Shoot, 1f);
            b.Ranged.ConsumeShot(b.Bag, gun);
            EventBus.Publish(new SfxCueEvent(SfxId.Gun));

            float dmg = b.Ranged.Damage(gun);
            float range = b.Ranged.Range(gun);
            EnemyView target = PickTarget(range);

            // 枪口位置：胸口高度、身前一臂
            Vector3 from = transform.position + Vector3.up * 1.1f + transform.forward * 0.4f;
            Vector3 to = target != null ? target.transform.position : from + transform.forward * range;

            BulletView bullet = BulletView.Spawn(from, to, 55f);
            if (bullet != null)
            {
                if (target != null)
                {
                    EnemyView hold = target;
                    bullet.OnArrive = delegate
                    {
                        if (hold == null) return;
                        hold.TakeDamage(dmg);
                    };
                }
            }
            else if (target != null)
            {
                target.TakeDamage(dmg);      // 子弹没生成（极端情况）也别白扣子弹
            }

            if (target == null) EventBus.Publish(new ToastEvent("空放一枪"));
        }

        /// <summary>正前方锥形内最近的活怪；一个都没有返回 null。</summary>
        EnemyView PickTarget(float range)
        {
            EnemyView[] all = FindObjectsOfType<EnemyView>();
            if (all == null || all.Length == 0) return null;

            Vector3 origin = transform.position;
            Vector3 fwd = transform.forward.normalized;
            float halfCos = Mathf.Cos(ConeDegrees * 0.5f * Mathf.PI / 180f);

            EnemyView best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < all.Length; i++)
            {
                EnemyView e = all[i];
                if (e == null || e.Hp <= 0f) continue;

                Vector3 to = e.transform.position - origin;
                to.y = 0f;
                float d = to.magnitude;
                if (d > range || d < 0.1f) continue;
                if (Vector3.Dot(fwd, to.normalized) < halfCos) continue;
                if (d < bestDist) { bestDist = d; best = e; }
            }
            return best;
        }
    }
}

// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：玩家的近战动作。F 键或鼠标左键挥一下，打到身前扇形范围内的敌人。
// 规矩：打多少血由 CombatSystem 算；这里只负责"打到谁"和"看起来打到了"。
// 说明：不做动画（还没有美术），用敌人闪白 + 消息条告诉玩家打中了。
// ============================================================
using UnityEngine;
using Game.Control;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Core.Events;

namespace Game.View
{
    public class PlayerMelee : MonoBehaviour
    {
        [Header("攻击距离（米）")]
        public float Range = 2.4f;

        [Header("两次挥击间隔（秒）")]
        public float Cooldown = 0.65f;

        [Header("每次消耗体力")]
        public float StaminaCost = 8f;

        [Header("攻击扇形角度（度），越大越好打")]
        public float ConeDegrees = 110f;

        float _cd;

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Clock == null) return;
            if (b.Clock.Paused || b.Player.IsDead) return;

            if (_cd > 0f) _cd -= Time.deltaTime;
            if (!InputReader.AttackDown || _cd > 0f) return;

            if (b.Player.Stamina < StaminaCost)
            {
                EventBus.Publish(new ToastEvent("没力气了，先歇一下"));
                return;
            }

            ItemDef weapon = b.Combat.BestWeapon(b.Bag, b.ItemCfg.Items);
            if (weapon == null)
            {
                EventBus.Publish(new ToastEvent("空手打不动，去捡根撬棍或斧头"));
                return;
            }

            _cd = Cooldown;
            b.Player.Apply(0f, 0f, 0f, -StaminaCost);
            Game.Core.Events.EventBus.Publish(
                new Game.Core.Events.SfxCueEvent(Game.Core.Audio.SfxId.Chop));   // v0.79

            float dmg = b.Combat.MeleeDamage(weapon);
            int hit = Strike(dmg);
            if (hit > 0)
                EventBus.Publish(new ToastEvent("挥" + weapon.Name + "命中 " + hit + " 个，每个 " + dmg.ToString("0") + " 点"));
        }

        /// 扇形范围内所有敌人各挨一下，返回命中数量
        int Strike(float damage)
        {
            EnemyView[] enemies = FindObjectsOfType<EnemyView>();
            if (enemies == null || enemies.Length == 0) return 0;

            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            float halfCos = Mathf.Cos(ConeDegrees * 0.5f * Mathf.PI / 180f);

            int count = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyView e = enemies[i];
                if (e == null) continue;

                Vector3 to = e.transform.position - origin;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist > Range) continue;

                if (dist > 0.05f)
                {
                    float dot = Vector3.Dot(forward.normalized, to.normalized);
                    if (dot < halfCos) continue;      // 背后的不打
                }

                e.TakeDamage(damage);
                count++;
            }
            return count;
        }
    }
}

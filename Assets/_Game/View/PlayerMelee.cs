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
using Game.Core.Settings;
using Game.UI;
using Game.Sim.Water;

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
        UiRoot _uiRoot;

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Clock == null) return;
            if (b.Clock.Paused || b.Player.IsDead) return;

            if (_cd > 0f) _cd -= Time.deltaTime;
            if (_cd > 0f) return;

            bool pressed = InputReader.AttackDown;
            bool auto = !pressed && CombatSettingsKit.AutoAttack && !OverlayOpen() && HasTargetInRange();
            if (!pressed && !auto) return;

            if (b.Player.Stamina < StaminaCost)
            {
                // 自动挥没力气时静默等待，不刷屏
                if (pressed) EventBus.Publish(new ToastEvent("没力气了，先歇一下"));
                return;
            }

            // 空手也能打：没武器时 CombatSystem 按空手伤害 1–2 点算
            ItemDef weapon = b.Combat.BestWeapon(b.Bag, b.ItemCfg.Items);

            _cd = Cooldown;
            b.Player.Apply(0f, 0f, 0f, -StaminaCost);
            // v1.3.0 水A3：挥砍额外扣口渴（数值走 water.json）
            if (b.Water != null) b.Water.ApplyActivityThirst(b.Player, WaterActivity.Melee, 1f);
            Game.Core.Events.EventBus.Publish(
                new Game.Core.Events.SfxCueEvent(Game.Core.Audio.SfxId.Chop));   // v0.79

            float dmg = b.Combat.MeleeDamage(weapon);
            int hit = Strike(dmg);
            if (hit > 0)
            {
                string hand = weapon != null ? "挥" + weapon.Name : "空手";
                EventBus.Publish(new ToastEvent(hand + "命中 " + hit + " 个，每个 " + dmg.ToString("0") + " 点"));
            }
        }

        /// <summary>打开背包/设置/自定义按键时自动攻击先停手，避免在界面里空耗体力。</summary>
        bool OverlayOpen()
        {
            if (SettingsSheet.Open || ControlLayoutSheet.Open || LicenseSheet.Open || CharacterCardSheet.Open) return true;
            if (_uiRoot == null) _uiRoot = FindObjectOfType<UiRoot>();
            return _uiRoot != null && _uiRoot.PanelOpen;
        }

        /// <summary>攻击范围（扇形）内是否还有活着的敌人。</summary>
        bool HasTargetInRange()
        {
            EnemyView[] enemies = FindObjectsOfType<EnemyView>();
            if (enemies == null || enemies.Length == 0) return false;

            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            float halfCos = Mathf.Cos(ConeDegrees * 0.5f * Mathf.PI / 180f);
            for (int i = 0; i < enemies.Length; i++)
                if (InAttackArea(enemies[i], origin, forward, halfCos)) return true;
            return false;
        }

        bool InAttackArea(EnemyView e, Vector3 origin, Vector3 forward, float halfCos)
        {
            if (e == null || e.Hp <= 0f) return false;

            Vector3 to = e.transform.position - origin;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist > Range) return false;

            if (dist > 0.05f)
            {
                float dot = Vector3.Dot(forward.normalized, to.normalized);
                if (dot < halfCos) return false;      // 背后的不打
            }
            return true;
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
                if (!InAttackArea(e, origin, forward, halfCos)) continue;
                e.TakeDamage(damage);
                count++;
            }
            return count;
        }
    }
}

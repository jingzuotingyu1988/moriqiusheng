// ============================================================
// 【域】Sim/Combat   【锁】L1 未锁定
// 职责：战斗规则。谁打谁、打多少、有没有打死，全在这里裁决。
// 对外接口：ICombatSystem
// 规矩：纯 C#（不许 using UnityEngine）；表现层只负责"看起来在砍"，不负责扣血。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Combat
{
    public interface ICombatSystem
    {
        /// 一个敌人咬了玩家一口
        void EnemyHitsPlayer(PlayerState player, EnemyDef attacker);

        /// 结算后的伤害数字（给界面/日志用，保证显示的和实际扣的一致）
        float DamageOf(EnemyDef attacker);

        /// 从背包里挑一把最狠的武器，没有就返回 null（空手）
        ItemDef BestWeapon(Inventory bag, IList<ItemDef> items);

        /// 这把武器能打多少；空手时按 1–2 点算
        float MeleeDamage(ItemDef weapon);

        /// 这个敌人有多少血
        float EnemyMaxHp(EnemyDef def);
    }

    public class CombatSystem : ICombatSystem
    {
        /// <summary>空手伤害范围：1–2 点（左右手交替，不依赖随机数）</summary>
        public const float UnarmedDamageMin = 1f;
        public const float UnarmedDamageMax = 2f;
        int _unarmedSwing;

        public void EnemyHitsPlayer(PlayerState player, EnemyDef attacker)
        {
            if (player == null || attacker == null) return;
            player.Damage(DamageOf(attacker));
        }

        public float DamageOf(EnemyDef attacker)
        {
            if (attacker == null) return 0f;
            return attacker.Damage > 0f ? attacker.Damage : 0f;
        }

        public ItemDef BestWeapon(Inventory bag, IList<ItemDef> items)
        {
            if (bag == null || items == null) return null;

            ItemDef best = null;
            float bestDmg = 0f;

            for (int i = 0; i < items.Count; i++)
            {
                ItemDef it = items[i];
                if (it == null || it.Damage <= 0f) continue;
                if (bag.Count(it.Id) <= 0) continue;
                if (it.Damage > bestDmg) { bestDmg = it.Damage; best = it; }
            }
            return best;
        }

        public float MeleeDamage(ItemDef weapon)
        {
            if (weapon != null && weapon.Damage > 0f) return weapon.Damage;
            bool high = (_unarmedSwing & 1) == 1;
            _unarmedSwing++;
            return high ? UnarmedDamageMax : UnarmedDamageMin;
        }

        public float EnemyMaxHp(EnemyDef def)
        {
            if (def == null) return 1f;
            return def.Hp > 0f ? def.Hp : 1f;
        }
    }
}

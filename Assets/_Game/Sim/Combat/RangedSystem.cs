
// ============================================================
// 【域】Sim/Combat   【锁】新建区，未锁定（v1.0.2 远程武器）
// 职责：判断"这是不是枪"、包里哪把最好、还剩几发、能不能开、开完扣一发。
// 规矩：纯逻辑，不碰 Unity、不碰文件、不联网；扣血由调用方做，这里只算数。
// 说明：枪和近战的区别只有两个字段——Damage 和 Range。
//       有 Damage 没 Range = 近战武器（撬棍、斧头）；两个都有 = 枪。
//       所以主手枪不需要新表，往 items.json 里加一条带 Range 的记录就是枪。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Combat
{
    public interface IRangedSystem
    {
        bool IsGun(ItemDef item);
        ItemDef BestGun(Inventory bag, IList<ItemDef> items);
        int AmmoCount(Inventory bag, ItemDef gun);
        bool CanFire(Inventory bag, ItemDef gun, out string why);
        void ConsumeShot(Inventory bag, ItemDef gun);
        float Damage(ItemDef gun);
        float Range(ItemDef gun);
        float Interval(ItemDef gun);
    }

    public class RangedSystem : IRangedSystem
    {
        /// <summary>有伤害又有射程，才叫枪。</summary>
        public bool IsGun(ItemDef item)
        {
            return item != null && item.Damage > 0f && item.Range > 0f;
        }

        /// <summary>包里伤害最高的那把枪；一把都没有返回 null。</summary>
        public ItemDef BestGun(Inventory bag, IList<ItemDef> items)
        {
            if (bag == null || items == null) return null;

            ItemDef best = null;
            for (int i = 0; i < items.Count; i++)
            {
                ItemDef it = items[i];
                if (!IsGun(it)) continue;
                if (bag.Count(it.Id) <= 0) continue;               // 定义表里有，包里没有 = 不算
                if (best == null || it.Damage > best.Damage) best = it;
            }
            return best;
        }

        /// <summary>还剩几发。-1 = 这把枪不吃子弹（比如以后加弓箭）。</summary>
        public int AmmoCount(Inventory bag, ItemDef gun)
        {
            if (gun == null) return 0;
            if (string.IsNullOrEmpty(gun.AmmoId)) return -1;
            if (bag == null) return 0;
            return bag.Count(gun.AmmoId);
        }

        /// <summary>能不能开。不能开时 why 是给玩家看的一句话。</summary>
        public bool CanFire(Inventory bag, ItemDef gun, out string why)
        {
            why = "";
            if (gun == null) { why = "手里没枪"; return false; }
            if (string.IsNullOrEmpty(gun.AmmoId)) return true;     // 不吃子弹的枪永远能开
            if (AmmoCount(bag, gun) <= 0) { why = "没子弹了"; return false; }
            return true;
        }

        /// <summary>开一枪扣一发。</summary>
        public void ConsumeShot(Inventory bag, ItemDef gun)
        {
            if (bag == null || gun == null) return;
            if (string.IsNullOrEmpty(gun.AmmoId)) return;
            if (bag.Count(gun.AmmoId) > 0) bag.TryRemove(gun.AmmoId, 1);
        }

        public float Damage(ItemDef gun) { return gun == null ? 0f : gun.Damage; }

        public float Range(ItemDef gun)
        {
            if (gun == null || gun.Range <= 0f) return 14f;
            return gun.Range;
        }

        public float Interval(ItemDef gun)
        {
            if (gun == null || gun.FireInterval <= 0f) return 0.5f;
            return gun.FireInterval;
        }
    }
}

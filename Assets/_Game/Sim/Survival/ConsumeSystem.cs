// ============================================================
// 【域】Sim/Survival   【锁】L1 未锁定
// 职责：把背包里的东西"用掉"——吃罐头、喝水、吃药、包绷带。以前根本没有这个入口，
//       饥饿口渴只掉不涨，等于必死，这版补上。
// 对外接口：IConsumeSystem
// 规矩：纯 C#（不许 using UnityEngine）；效果数值全部来自 items.json（ItemDef 里的 Restore 系列字段），
//       这里不写死任何数字。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Core.Appearance;
using Game.Data.Runtime;

namespace Game.Sim.Survival
{
    public class ConsumeResult
    {
        public bool Ok;
        public string Message = "";
    }

    public interface IConsumeSystem
    {
        /// 用一件（id）。成功会从背包扣掉 1 个
        ConsumeResult Use(string id, Inventory bag, PlayerState player);
        /// 这件东西现在能不能用（界面上按钮亮不亮）
        bool CanUse(string id);
        /// 这件东西能不能用来洗脸 / 洗衣（只有净水可以）
        bool CanWash(string id);
        /// 洗脸 / 洗衣：花 1 份净水，把玩家外观切到「洗净·仍破」
        ConsumeResult Wash(string id, Inventory bag, PlayerState player);
    }

    public class ConsumeSystem : IConsumeSystem
    {
        public const string WaterId = "water";
        readonly Dictionary<string, ItemDef> _defs = new Dictionary<string, ItemDef>();
        readonly IInjurySystem _injury;

        public ConsumeSystem(ItemConfig cfg, IInjurySystem injury)
        {
            _injury = injury;
            if (cfg != null && cfg.Items != null)
            {
                for (int i = 0; i < cfg.Items.Count; i++)
                {
                    var d = cfg.Items[i];
                    if (d == null || string.IsNullOrEmpty(d.Id)) continue;
                    _defs[d.Id] = d;
                }
            }
        }

        public bool CanUse(string id)
        {
            ItemDef d;
            if (string.IsNullOrEmpty(id) || !_defs.TryGetValue(id, out d) || d == null) return false;
            return d.HungerRestore != 0f || d.ThirstRestore != 0f || d.HealthRestore != 0f
                   || d.WoundCure != 0f || d.InfectionCure != 0f || d.FeverCure != 0f;
        }

        public bool CanWash(string id)
        {
            ItemDef d;
            return id == WaterId && _defs.TryGetValue(id, out d) && d != null;
        }

        public ConsumeResult Wash(string id, Inventory bag, PlayerState player)
        {
            var r = new ConsumeResult();
            if (bag == null || player == null) { r.Message = "用不了"; return r; }

            ItemDef d;
            if (!_defs.TryGetValue(id, out d) || d == null) { r.Message = "没有这件东西"; return r; }
            if (id != WaterId) { r.Message = d.Name + " 不能用来洗脸 / 洗衣（只有净水可以）"; return r; }
            if (bag.Count(id) <= 0) { r.Message = "背包里没有 " + d.Name; return r; }
            if (player.IsDead) { r.Message = "已经倒下了"; return r; }
            if (!bag.TryRemove(id, 1)) { r.Message = "背包里没有 " + d.Name; return r; }

            PlayerLook.Set(PlayerLookState.Washed);
            r.Ok = true;
            r.Message = "用了 " + d.Name + "：洗了脸和衣服（洗净·仍破）";
            return r;
        }

        public ConsumeResult Use(string id, Inventory bag, PlayerState player)
        {
            var r = new ConsumeResult();
            if (bag == null || player == null) { r.Message = "用不了"; return r; }

            ItemDef d;
            if (!_defs.TryGetValue(id, out d) || d == null) { r.Message = "没有这件东西"; return r; }

            if (!CanUse(id)) { r.Message = d.Name + " 不能直接用（是材料或者工具）"; return r; }
            if (bag.Count(id) <= 0) { r.Message = "背包里没有 " + d.Name; return r; }
            if (player.IsDead) { r.Message = "已经倒下了"; return r; }

            // 外伤药要判断"有没有伤"，免得白吃
            if (d.WoundCure != 0f || d.InfectionCure != 0f || d.FeverCure != 0f)
            {
                if (_injury != null && !_injury.IsInjured(player))
                {
                    r.Message = "身上没伤，不用 " + d.Name;
                    return r;
                }
            }

            if (!bag.TryRemove(id, 1)) { r.Message = "背包里没有 " + d.Name; return r; }

            var parts = new List<string>();

            if (d.HungerRestore != 0f)
            {
                float before = player.Hunger;
                player.Apply(d.HungerRestore, 0f, 0f, 0f);
                parts.Add("饥饿 +" + (player.Hunger - before).ToString("0"));
            }
            if (d.ThirstRestore != 0f)
            {
                float before = player.Thirst;
                player.Apply(0f, d.ThirstRestore, 0f, 0f);
                parts.Add("口渴 +" + (player.Thirst - before).ToString("0"));
            }
            if (d.HealthRestore != 0f)
            {
                float before = player.Health;
                player.Heal(d.HealthRestore);
                parts.Add("血 +" + (player.Health - before).ToString("0"));
            }
            if (d.FeverCure != 0f)
            {
                float f0 = player.Fever;
                float fv = f0 - d.FeverCure;
                player.SetFever(fv < 0f ? 0f : fv);
                if (f0 - player.Fever > 0.01f) parts.Add("发烧 -" + (f0 - player.Fever).ToString("0"));
            }
            if (d.WoundCure != 0f || d.InfectionCure != 0f)
            {
                float w0 = player.Wound, i0 = player.Infection;
                float w = w0 - d.WoundCure; if (w < 0f) w = 0f;
                float inf = i0 - d.InfectionCure; if (inf < 0f) inf = 0f;
                player.SetWound(w);
                player.SetInfection(inf);
                if (w0 - w > 0.01f) parts.Add("外伤 -" + (w0 - w).ToString("0"));
                if (i0 - inf > 0.01f) parts.Add("感染 -" + (i0 - inf).ToString("0"));
            }

            r.Ok = true;
            r.Message = "用了 " + d.Name + (parts.Count > 0 ? "：" + string.Join("，", parts.ToArray()) : "");
            return r;
        }
    }
}

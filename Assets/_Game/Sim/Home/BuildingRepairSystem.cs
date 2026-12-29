// ============================================================
// 【域】Sim/Home   【锁】新建区，未锁定（v1.2.3 E4 楼体修复）
// 职责：楼体 4 个部位（门 / 窗 / 墙与地板 / 电灯）+ 床，每部位任选一档和一款外观，
//       扣材料、计时，到点记进 BaseState；床档位给回房睡觉提供恢复倍率。
// 规矩：纯 C#，不碰 UnityEngine；数据全来自 home_repair.json；不碰仓库上限与建筑表。
// ============================================================
using System;
using System.Collections.Generic;
using System.Text;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Home
{
    public class BuildingRepairSystem
    {
        readonly HomeRepairConfig _cfg;
        readonly List<RepairPartDef> _parts = new List<RepairPartDef>();
        readonly Dictionary<string, RepairPartDef> _partIndex = new Dictionary<string, RepairPartDef>();
        readonly Func<string, string> _nameOf;

        public BuildingRepairSystem(HomeRepairConfig cfg, Func<string, string> nameOf = null)
        {
            _cfg = cfg ?? new HomeRepairConfig();
            _nameOf = nameOf;
            if (_cfg.Parts != null)
            {
                for (int i = 0; i < _cfg.Parts.Count; i++)
                {
                    var p = _cfg.Parts[i];
                    if (p == null || string.IsNullOrEmpty(p.Id) || _partIndex.ContainsKey(p.Id)) continue;
                    _parts.Add(p);
                    _partIndex.Add(p.Id, p);
                }
            }
        }

        public HomeRepairConfig Cfg { get { return _cfg; } }
        public List<RepairPartDef> Parts { get { return _parts; } }

        public RepairPartDef FindPart(string partId)
        {
            if (string.IsNullOrEmpty(partId)) return null;
            RepairPartDef p;
            return _partIndex.TryGetValue(partId, out p) ? p : null;
        }

        public RepairTierDef FindTier(string partId, string tierId)
        {
            var p = FindPart(partId);
            if (p == null || p.Tiers == null || string.IsNullOrEmpty(tierId)) return null;
            for (int i = 0; i < p.Tiers.Count; i++)
                if (p.Tiers[i] != null && p.Tiers[i].Id == tierId) return p.Tiers[i];
            return null;
        }

        public string PartName(string partId)
        {
            var p = FindPart(partId);
            return p != null ? p.Name : partId;
        }

        public string TierName(string partId, string tierId)
        {
            var t = FindTier(partId, tierId);
            return t != null ? t.Name : tierId;
        }

        public int StyleCount(string partId, string tierId)
        {
            var t = FindTier(partId, tierId);
            return t != null && t.Sprites != null ? t.Sprites.Count : 0;
        }

        string ItemName(string id)
        {
            return _nameOf != null ? _nameOf(id) : id;
        }

        public static string StyleLabel(int index)
        {
            if (index < 0) index = 0;
            if (index < 26) return ((char)('A' + index)).ToString();
            return (index + 1).ToString();
        }

        // ---------------- 家状态读写 ----------------

        public string TierOf(BaseState state, string partId)
        {
            if (state == null) return "";
            switch (partId)
            {
                case "door": return state.HomeDoorTier ?? "";
                case "window": return state.HomeWindowTier ?? "";
                case "floor": return state.HomeFloorTier ?? "";
                case "light": return state.HomeLightTier ?? "";
                case "bed": return state.HomeBedTier ?? "";
                default: return "";
            }
        }

        public int StyleOf(BaseState state, string partId)
        {
            if (state == null) return 0;
            switch (partId)
            {
                case "door": return state.HomeDoorStyle;
                case "window": return state.HomeWindowStyle;
                case "floor": return state.HomeFloorStyle;
                case "light": return state.HomeLightStyle;
                case "bed": return state.HomeBedStyle;
                default: return 0;
            }
        }

        void SetDone(BaseState state, string partId, string tierId, int style)
        {
            if (state == null) return;
            switch (partId)
            {
                case "door": state.HomeDoorTier = tierId ?? ""; state.HomeDoorStyle = style; break;
                case "window": state.HomeWindowTier = tierId ?? ""; state.HomeWindowStyle = style; break;
                case "floor": state.HomeFloorTier = tierId ?? ""; state.HomeFloorStyle = style; break;
                case "light": state.HomeLightTier = tierId ?? ""; state.HomeLightStyle = style; break;
                case "bed": state.HomeBedTier = tierId ?? ""; state.HomeBedStyle = style; break;
            }
        }

        public bool IsRepaired(BaseState state, string partId)
        {
            return !string.IsNullOrEmpty(TierOf(state, partId));
        }

        /// <summary>当前部位的说明：未修 / 修复中（剩 N 秒）/ 已修（档名 + 款式）</summary>
        public string CurrentLabel(BaseState state, string partId)
        {
            if (state == null) return "未修";
            var part = FindPart(partId);
            if (!string.IsNullOrEmpty(state.HomeRepairPart) && state.HomeRepairPart == partId)
            {
                int left = (int)Math.Ceiling(state.HomeRepairRemaining > 0f ? state.HomeRepairRemaining : 0f);
                return "修复中：" + TierName(partId, state.HomeRepairTier) + "（"
                     + StyleLabel(state.HomeRepairStyle) + " 款，剩 " + left + " 秒）";
            }
            string tier = TierOf(state, partId);
            if (string.IsNullOrEmpty(tier)) return "未修";
            return TierName(partId, tier) + "（" + StyleLabel(StyleOf(state, partId)) + " 款）";
        }

        public string Describe(BaseState state)
        {
            if (state == null || !state.HomeSet) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < _parts.Count; i++)
            {
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(_parts[i].Name).Append("：").Append(CurrentLabel(state, _parts[i].Id));
            }
            return sb.Length > 0 ? "楼体修复：" + sb.ToString() : "";
        }

        public string BedLabel(BaseState state)
        {
            string tier = TierOf(state, "bed");
            if (string.IsNullOrEmpty(tier)) return "地铺";
            return TierName("bed", tier) + "(" + StyleLabel(StyleOf(state, "bed")) + "款)";
        }

        /// <summary>床档位的睡觉恢复倍率；没修床按地铺 ×1.0 算</summary>
        public float BedRecoveryMultiplier(BaseState state)
        {
            string tier = TierOf(state, "bed");
            if (string.IsNullOrEmpty(tier)) return 1f;
            var d = FindTier("bed", tier);
            if (d == null || d.RecoveryMultiplier <= 0f) return 1f;
            return d.RecoveryMultiplier;
        }

        // ---------------- 修复开始 / 计时完成 ----------------

        static int Total(Inventory bag, Inventory warehouse, string id)
        {
            int n = 0;
            if (bag != null) n += bag.Count(id);
            if (warehouse != null) n += warehouse.Count(id);
            return n;
        }

        static bool RemoveTotal(Inventory warehouse, Inventory bag, string id, int count)
        {
            if (count <= 0) return true;
            int fromStore = warehouse != null ? warehouse.Count(id) : 0;
            if (fromStore > count) fromStore = count;
            if (fromStore > 0 && !warehouse.TryRemove(id, fromStore)) return false;
            int left = count - fromStore;
            if (left > 0 && (bag == null || !bag.TryRemove(id, left))) return false;
            return true;
        }

        /// <summary>现在能不能开始修这个部位：有家、没在修、该部位未修、有锤子、材料够</summary>
        public bool CanStart(BaseState state, Inventory bag, Inventory warehouse,
                             string partId, string tierId, int styleIndex, out string why)
        {
            why = "";
            if (state == null || !state.HomeSet) { why = "还没有家，先选楼占间房"; return false; }
            var part = FindPart(partId);
            var tier = FindTier(partId, tierId);
            if (part == null || tier == null) { why = "没这一档修复方案"; return false; }
            if (styleIndex < 0 || styleIndex >= StyleCount(partId, tierId)) { why = "没这款外观"; return false; }
            if (!string.IsNullOrEmpty(TierOf(state, partId)))
            { why = part.Name + "已经修好了（" + CurrentLabel(state, partId) + "），不能重修"; return false; }
            if (!string.IsNullOrEmpty(state.HomeRepairPart))
            {
                why = "正在修「" + PartName(state.HomeRepairPart) + "」，等它修完再修下一块";
                return false;
            }

            int toolCount = _cfg.ToolCount > 0 ? _cfg.ToolCount : 0;
            if (toolCount > 0 && Total(bag, warehouse, _cfg.ToolItemId) < toolCount)
            {
                why = "缺" + ItemName(_cfg.ToolItemId) + "×" + toolCount + "（修复工具不消耗）";
                return false;
            }

            if (tier.Cost != null)
            {
                for (int i = 0; i < tier.Cost.Count; i++)
                {
                    var c = tier.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                    if (Total(bag, warehouse, c.Id) < c.Count)
                    {
                        why = "缺材料：" + ItemName(c.Id) + "×" + c.Count;
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>开始修一个部位：扣材料（仓库先扣、不够再扣背包），锤子不消耗；成功写入正在修状态</summary>
        public bool Start(BaseState state, Inventory bag, Inventory warehouse,
                          string partId, string tierId, int styleIndex, out string message)
        {
            if (!CanStart(state, bag, warehouse, partId, tierId, styleIndex, out message)) return false;
            var part = FindPart(partId);
            var tier = FindTier(partId, tierId);

            if (tier.Cost != null)
                for (int i = 0; i < tier.Cost.Count; i++)
                {
                    var c = tier.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                    if (!RemoveTotal(warehouse, bag, c.Id, c.Count)) { message = "扣材料失败"; return false; }
                }

            state.HomeRepairPart = partId;
            state.HomeRepairTier = tierId;
            state.HomeRepairStyle = styleIndex;
            state.HomeRepairRemaining = tier.Seconds > 0f ? tier.Seconds : 0f;

            if (state.HomeRepairRemaining <= 0f)
            {
                SetDone(state, partId, tierId, styleIndex);
                state.HomeRepairPart = "";
                state.HomeRepairTier = "";
                state.HomeRepairStyle = 0;
                message = "修好了" + part.Name + "：" + tier.Name + "（" + StyleLabel(styleIndex) + " 款）";
                return true;
            }

            message = "开始修" + part.Name + "：" + tier.Name + "（" + StyleLabel(styleIndex) + " 款，"
                    + tier.Seconds.ToString("0") + " 秒）";
            return true;
        }

        /// <summary>走现实时间；到点把档位与款式记进家状态，返回 true（只返回一次）</summary>
        public bool Tick(float dt, BaseState state, out string completedPartId, out string completedTierId)
        {
            completedPartId = "";
            completedTierId = "";
            if (state == null || string.IsNullOrEmpty(state.HomeRepairPart)) return false;
            if (dt > 0f) state.HomeRepairRemaining -= dt;
            if (state.HomeRepairRemaining > 0f) return false;

            string partId = state.HomeRepairPart;
            string tierId = state.HomeRepairTier;
            int style = state.HomeRepairStyle;
            SetDone(state, partId, tierId, style);
            state.HomeRepairPart = "";
            state.HomeRepairTier = "";
            state.HomeRepairStyle = 0;
            state.HomeRepairRemaining = 0f;
            completedPartId = partId;
            completedTierId = tierId;
            return true;
        }

        // ---------------- 外观路径 ----------------

        /// <summary>某一档某一款的外观贴图 Resources 路径；没配返回空</summary>
        public string SpritePathOf(string partId, string tierId, int styleIndex)
        {
            var tier = FindTier(partId, tierId);
            if (tier == null || tier.Sprites == null || styleIndex < 0 || styleIndex >= tier.Sprites.Count) return "";
            string name = tier.Sprites[styleIndex];
            if (string.IsNullOrEmpty(name)) return "";
            return "Art/Sprites/" + name;
        }

        /// <summary>当前已修档位的外观路径；未修返回空</summary>
        public string CurrentSpritePath(BaseState state, string partId)
        {
            string tier = TierOf(state, partId);
            if (string.IsNullOrEmpty(tier)) return "";
            return SpritePathOf(partId, tier, StyleOf(state, partId));
        }
    }
}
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
    /// <summary>v1.2.3 E5：全修排队的一项（哪个部位、修哪档、选哪款）</summary>
    public class RepairRequest
    {
        public string PartId;
        public string TierId;
        public int StyleIndex;
    }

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

        // ---------------- v1.2.3 E5：全修排队 + 整楼贴图 ----------------

        /// <summary>楼体 4 个结构部位（门 / 窗 / 墙与地板 / 电灯）；床不算在「全修」里</summary>
        public static bool IsStructural(string partId)
        {
            return partId == "door" || partId == "window" || partId == "floor" || partId == "light";
        }

        public bool AllStructureDone(BaseState state)
        {
            if (state == null || !state.HomeSet) return false;
            return IsRepaired(state, "door") && IsRepaired(state, "window")
                && IsRepaired(state, "floor") && IsRepaired(state, "light");
        }

        /// <summary>整楼当前该显示的图：4 个结构部位没全修完 = 修复前整图；全修完 = 修复后整图</summary>
        public string BuildingSpritePath(BaseState state)
        {
            if (state == null || !state.HomeSet) return "";
            string name = AllStructureDone(state) ? _cfg.WholeAfterSprite : _cfg.WholeBeforeSprite;
            if (string.IsNullOrEmpty(name)) name = AllStructureDone(state) ? "building_base_after" : "building_base_before";
            return "Art/Sprites/" + name;
        }

        public int QueueCount(BaseState state)
        {
            return state != null && state.HomeRepairQueue != null ? state.HomeRepairQueue.Count : 0;
        }

        static string EncodeEntry(string partId, string tierId, int styleIndex)
        {
            return (partId ?? "") + "|" + (tierId ?? "") + "|" + styleIndex;
        }

        static bool TryDecodeEntry(string entry, out string partId, out string tierId, out int styleIndex)
        {
            partId = ""; tierId = ""; styleIndex = 0;
            if (string.IsNullOrEmpty(entry)) return false;
            string[] a = entry.Split('|');
            if (a.Length < 3) return false;
            partId = a[0];
            tierId = a[1];
            return int.TryParse(a[2], out styleIndex);
        }

        /// <summary>全修队列表的人话摘要（按排队顺序）</summary>
        public string QueueSummary(BaseState state)
        {
            if (state == null || state.HomeRepairQueue == null || state.HomeRepairQueue.Count == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < state.HomeRepairQueue.Count; i++)
            {
                string p, t; int s;
                if (!TryDecodeEntry(state.HomeRepairQueue[i], out p, out t, out s)) continue;
                if (sb.Length > 0) sb.Append(" → ");
                sb.Append(PartName(p)).Append(" ").Append(TierName(p, t)).Append("(").Append(StyleLabel(s)).Append("款)");
            }
            return sb.ToString();
        }

        /// <summary>
        /// 点「全修」：按给定顺序把还没修的结构部位排成队，并立刻开工第一块。
        /// 第一块材料/锤子不够就整单不开始、不扣料；后面某块材料不够时由 ContinueQueue 停下并报原因。
        /// </summary>
        public bool StartAll(BaseState state, Inventory bag, Inventory warehouse,
                             List<RepairRequest> plans, out string message)
        {
            message = "";
            if (state == null || !state.HomeSet) { message = "还没有家，先选楼占间房"; return false; }
            if (!string.IsNullOrEmpty(state.HomeRepairPart))
            {
                message = "正在修「" + PartName(state.HomeRepairPart) + "」，等它修完再全修";
                return false;
            }
            if (plans == null || plans.Count == 0) { message = "没有要全修的楼体部位"; return false; }

            var pending = new List<RepairRequest>();
            for (int i = 0; i < plans.Count; i++)
            {
                var p = plans[i];
                if (p == null || string.IsNullOrEmpty(p.PartId)) continue;
                if (!IsStructural(p.PartId)) { message = "全修只修门 / 窗 / 墙与地板 / 电灯，" + PartName(p.PartId) + "不能排进全修"; return false; }
                var part = FindPart(p.PartId);
                var tier = FindTier(p.PartId, p.TierId);
                if (part == null || tier == null) { message = "全修方案不对：" + p.PartId; return false; }
                if (p.StyleIndex < 0 || p.StyleIndex >= StyleCount(p.PartId, p.TierId))
                { message = "全修方案外观不对：" + part.Name; return false; }
                if (IsRepaired(state, p.PartId)) continue;   // 已修好的部位跳过
                var req = new RepairRequest { PartId = p.PartId, TierId = p.TierId, StyleIndex = p.StyleIndex };
                // 同一部位重复排只留第一条
                bool dup = false;
                for (int k = 0; k < pending.Count; k++)
                    if (pending[k].PartId == req.PartId) { dup = true; break; }
                if (!dup) pending.Add(req);
            }

            if (pending.Count == 0)
            {
                message = AllStructureDone(state) ? "4 个楼体部位都修好了，不用全修" : "没有可修的楼体部位";
                return false;
            }

            string startMsg;
            var first = pending[0];
            if (!Start(state, bag, warehouse, first.PartId, first.TierId, first.StyleIndex, out startMsg))
            {
                message = "全修没开始：" + startMsg;
                return false;
            }

            state.HomeRepairQueue.Clear();
            for (int i = 1; i < pending.Count; i++)
                state.HomeRepairQueue.Add(EncodeEntry(pending[i].PartId, pending[i].TierId, pending[i].StyleIndex));

            message = "开始全修（自动排队）：先修" + PartName(first.PartId) + " " + TierName(first.PartId, first.TierId)
                    + "（" + StyleLabel(first.StyleIndex) + " 款），后面还有 " + state.HomeRepairQueue.Count + " 块";
            return true;
        }

        /// <summary>
        /// 当前这块修完后自动开下一块：成功回「接着修…」；队列空了回空串；
        /// 下一块材料/锤子不够就清空队列并回「全修停在…」。
        /// </summary>
        public string ContinueQueue(BaseState state, Inventory bag, Inventory warehouse)
        {
            if (state == null || state.HomeRepairQueue == null) return "";
            if (!string.IsNullOrEmpty(state.HomeRepairPart)) return "";
            while (state.HomeRepairQueue.Count > 0)
            {
                string entry = state.HomeRepairQueue[0];
                state.HomeRepairQueue.RemoveAt(0);
                string partId, tierId; int style;
                if (!TryDecodeEntry(entry, out partId, out tierId, out style)) continue;
                if (!IsStructural(partId) || IsRepaired(state, partId)) continue;
                string startMsg;
                if (!Start(state, bag, warehouse, partId, tierId, style, out startMsg))
                {
                    state.HomeRepairQueue.Clear();
                    return "全修停在「" + PartName(partId) + "」：" + startMsg;
                }
                return "接着修「" + PartName(partId) + "」：" + TierName(partId, tierId)
                     + "（" + StyleLabel(style) + " 款）";
            }
            return "";
        }
    }
}
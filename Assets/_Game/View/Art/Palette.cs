
// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.0 画面基线）
// 职责：全场景只管一张调色板。想改配色，改这一处，别处别写死颜色。
// 规矩：纯静态常量 + 纯函数，不碰场景、不碰材质对象。
// 风格：末日灰绿打底，锈红/暖黄点题，低饱和，避免花。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public static class Palette
    {
        // ── 地面 ──
        public static readonly Color Ground = new Color(0.22f, 0.23f, 0.20f);   // 荒土
        public static readonly Color Dirt = new Color(0.30f, 0.26f, 0.21f);   // 踩出来的土
        public static readonly Color Asphalt = new Color(0.17f, 0.19f, 0.21f);   // 破柏油
        public static readonly Color Concrete = new Color(0.36f, 0.34f, 0.28f);   // 水泥地
        public static readonly Color Grass = new Color(0.27f, 0.32f, 0.21f);   // v1.1.1 稀疏草地
        public static readonly Color Rubble = new Color(0.36f, 0.35f, 0.32f);   // v1.1.1 碎石

        // ── 角色 ──
        public static readonly Color Player = new Color(0.30f, 0.55f, 0.75f);   // 玩家（蓝，好找）
        public static readonly Color Companion = new Color(0.85f, 0.66f, 0.30f);   // 同伴（黄）
        public static readonly Color Enemy = new Color(0.62f, 0.26f, 0.24f);   // 敌人（暗红）
        public static readonly Color Bullet = new Color(1.00f, 0.86f, 0.35f);   // 子弹（亮黄）
        public static readonly Color BodySkin = new Color(0.72f, 0.60f, 0.50f);   // 皮肤
        public static readonly Color Cloth = new Color(0.42f, 0.42f, 0.38f);   // 粗布
        public static readonly Color Blood = new Color(0.55f, 0.12f, 0.10f);   // 血迹

        // ── 光与雾 ──
        public static readonly Color FogDay = new Color(0.62f, 0.66f, 0.68f);   // 白天雾
        public static readonly Color FogNight = new Color(0.06f, 0.08f, 0.12f);   // 夜里雾
        public static readonly Color Ambient = new Color(0.40f, 0.42f, 0.44f);   // 环境光
        public static readonly Color Fire = new Color(1.00f, 0.62f, 0.28f);   // 火光
        public static readonly Color Moon = new Color(0.55f, 0.62f, 0.85f);   // 月光
        public static readonly Color Sun = new Color(1.00f, 0.95f, 0.84f);   // 日光

        // ── 通用 ──
        public static readonly Color Grey = new Color(0.45f, 0.45f, 0.45f);
        public static readonly Color Rust = new Color(0.45f, 0.30f, 0.24f);

        // ── 界面（v1.1.5：UGUI 页面统一走这套，不再各写各的） ──
        public static readonly Color UiPanel = new Color(0.10f, 0.11f, 0.13f, 0.97f);
        public static readonly Color UiSlot = new Color(0.16f, 0.17f, 0.20f, 1f);
        public static readonly Color UiLine = new Color(0.30f, 0.32f, 0.36f, 1f);
        public static readonly Color UiText = new Color(0.92f, 0.92f, 0.90f, 1f);
        public static readonly Color UiDim = new Color(0.58f, 0.60f, 0.63f, 1f);
        public static readonly Color UiAccent = new Color(0.95f, 0.72f, 0.30f, 1f);
        public static readonly Color UiGood = new Color(0.42f, 0.78f, 0.50f, 1f);
        public static readonly Color UiBad = new Color(0.86f, 0.40f, 0.36f, 1f);
        public static readonly Color UiTabIdle = new Color(0.17f, 0.18f, 0.21f, 0.95f);
        public static readonly Color UiTabActive = new Color(0.32f, 0.34f, 0.40f, 1f);
        public static readonly Color UiBarBack = new Color(0.08f, 0.09f, 0.10f, 1f);

        /// <summary>15 个页签各自的图标色（v1.1.5 页签条图标化）。</summary>
        public static Color UiTab(int i)
        {
            switch (i)
            {
                case 0: return new Color(0.62f, 0.50f, 0.34f);   // 背包：棕
                case 1: return new Color(0.55f, 0.42f, 0.68f);   // 合成：紫
                case 2: return new Color(0.62f, 0.42f, 0.26f);   // 建造：橙棕
                case 3: return new Color(0.30f, 0.45f, 0.55f);   // 据点：蓝灰
                case 4: return new Color(0.36f, 0.62f, 0.40f);   // AI 工坊：绿
                case 5: return new Color(0.50f, 0.44f, 0.28f);   // 仓库：土黄
                case 6: return new Color(0.33f, 0.40f, 0.26f);   // 区域：土绿
                case 7: return new Color(0.95f, 0.72f, 0.30f);   // 集市：黄
                case 8: return new Color(0.56f, 0.58f, 0.56f);   // 公告板：白灰
                case 9: return new Color(0.45f, 0.58f, 0.66f);   // 清单：浅蓝
                case 10: return new Color(0.72f, 0.60f, 0.50f);   // 人口：肤
                case 11: return new Color(0.27f, 0.32f, 0.21f);   // 农田：草绿
                case 12: return new Color(0.38f, 0.40f, 0.42f);   // 车间：铁灰
                case 13: return new Color(0.62f, 0.26f, 0.24f);   // 外出：暗红
                default: return new Color(0.30f, 0.55f, 0.75f);   // 存档：蓝
            }
        }

        /// <summary>建筑配色：十二种楼一栋一个色，低饱和，末日感。</summary>
        public static Color Building(string id)
        {
            switch (id)
            {
                case "bed": return new Color(0.42f, 0.36f, 0.30f);   // 床：木棕
                case "stove": return new Color(0.45f, 0.30f, 0.24f);   // 灶：锈红
                case "water_collector": return new Color(0.30f, 0.45f, 0.55f);   // 集水：蓝灰
                case "storage": return new Color(0.50f, 0.44f, 0.28f);   // 仓库：土黄
                case "wall": return new Color(0.38f, 0.38f, 0.36f);   // 围墙：石灰
                case "farm": return new Color(0.33f, 0.40f, 0.26f);   // 农田：土绿
                case "workshop": return new Color(0.34f, 0.38f, 0.42f);   // 车间：铁灰蓝
                case "charger": return new Color(0.28f, 0.40f, 0.30f);   // 充电站：青绿
                case "repair_shop": return new Color(0.48f, 0.38f, 0.24f);   // 修理铺：黄褐
                case "clinic": return new Color(0.56f, 0.58f, 0.56f);   // 诊所：白灰
                case "mine": return new Color(0.26f, 0.22f, 0.18f);   // 矿井：深褐
                case "smelter": return new Color(0.40f, 0.22f, 0.18f);   // 冶炼炉：暗红
                default: return Grey;
            }
        }

        /// <summary>等级提亮：升过级的楼亮一点，玩家一眼看出来。</summary>
        public static Color Tier(Color c, int level)
        {
            if (level <= 1) return c;
            float k = 1f + 0.06f * (level - 1);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        }
    }
}

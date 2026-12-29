// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.68 手机外壳）
// 职责：手机界面的"几何唯一来源"——面板留边、页签格子、内容区、触摸最小尺寸。
// 规矩：纯函数，只吃屏幕宽高，不碰任何绘制；改版面只改这里。
// ============================================================
using UnityEngine;

namespace Game.UI.Ugui
{
    public static class UiLayout
    {
        /// <summary>设计基准分辨率（和 CanvasScaler 的 referenceResolution 必须一致）。</summary>
        public const float BaseW = 1920f;
        public const float BaseH = 1080f;

        /// <summary>设计稿里 144px ≈ 57.6dp（1080p 手机）。任何可点区域不许小于它。
        /// v0.72：从 120 抬到 144——上一版 38dp 手指按不准，这版按"戴手套也能按"给。</summary>
        public const float TouchDesign = 144f;

        /// <summary>页签格子高（设计稿）。两行放 15 个页签。v0.72：84 → 108。</summary>
        public const float TabCellH = 108f;

        // ---- v0.72：所有页面的可点件尺寸只从这里取，别再写魔数 ----
        /// <summary>标准大按钮高（设计稿，=48dp）。v0.73：112 → 120。</summary>
        public const float BtnH = 120f;
        /// <summary>次要按钮高（设计稿，≈45dp）。v0.73：104 → 112。</summary>
        public const float BtnHSmall = 112f;
        /// <summary>列表行高（设计稿）：一行能塞下"名字 + 一行说明 + 大按钮"。</summary>
        public const float RowH = 164f;
        /// <summary>格子/头像块边长（设计稿）。</summary>
        public const float Cell = 168f;
        public const int TabColumns = 8;
        /// <summary>顶部提示横幅高（设计稿）。v0.80：新手引导横幅。</summary>
        public const float HintH = 132f;
        /// <summary>表单一行高（标签 + 输入框）。v0.81：AI 工坊设置区。</summary>
        public const float FormRowH = 84f;
        /// <summary>多行输入框高（想法/描述）。v0.81。</summary>
        public const float IdeaH = 156f;

        /// <summary>屏幕四周留边（设计稿）。</summary>
        public const float Edge = 20f;

        /// <summary>页签之间的缝（设计稿）。</summary>
        public const float Gap = 8f;

        public static float Scale(int screenH)
        {
            if (screenH <= 0) return 1f;
            return screenH / BaseH;
        }

        /// <summary>设计像素 → 实屏像素。</summary>
        public static float Px(float design, int screenH)
        {
            return design * Scale(screenH);
        }

        /// <summary>可点方块的最小边长（实屏像素），不低于 96px，宁大不小。</summary>
        public static float TouchSize(int screenH)
        {
            float v = Px(TouchDesign, screenH);
            return v < 96f ? 96f : v;
        }

        /// <summary>页签条总高：两行格子 + 缝。</summary>
        public static float TabBarHeight(int screenH)
        {
            return Px(TabCellH, screenH) * 2f + Px(Gap, screenH) + Px(Edge, screenH);
        }

        /// <summary>面板整块：整屏留边（手机上直接铺满）。</summary>
        public static Rect PanelRect(int screenW, int screenH)
        {
            float e = Px(Edge, screenH);
            return new Rect(e, e, screenW - e * 2f, screenH - e * 2f);
        }

        /// <summary>页签条（面板顶部）。</summary>
        public static Rect TabBarRect(int screenW, int screenH)
        {
            Rect p = PanelRect(screenW, screenH);
            return new Rect(p.x, p.y, p.width, TabBarHeight(screenH));
        }

        /// <summary>内容区（页签条以下，给 IMGUI 内容用）。</summary>
        public static Rect ContentRect(int screenW, int screenH)
        {
            Rect p = PanelRect(screenW, screenH);
            Rect t = TabBarRect(screenW, screenH);
            float top = p.y + t.height;
            float bottom = p.yMax;
            return new Rect(p.x, top, p.width, bottom - top);
        }

        /// <summary>第 index 个页签格子（相对面板左上，设计稿→实屏已换算）。</summary>
        public static Rect TabCell(int index, int screenW, int screenH)
        {
            Rect bar = TabBarRect(screenW, screenH);
            int cols = TabColumns;
            if (cols < 1) cols = 1;
            float gap = Px(Gap, screenH);
            float cellW = (bar.width - gap * (cols - 1)) / cols;
            int row = index / cols;
            int col = index % cols;
            float x = bar.x + col * (cellW + gap);
            float y = bar.y + row * (Px(TabCellH, screenH) + gap);
            return new Rect(x, y, cellW, Px(TabCellH, screenH));
        }

        /// <summary>15 个页签需要几行。</summary>
        public static int TabRows(int count)
        {
            if (count <= 0) return 1;
            int cols = TabColumns < 1 ? 1 : TabColumns;
            return (count + cols - 1) / cols;
        }

        /// <summary>触摸方块是否够大（检查用）。</summary>
        public static bool TouchOk(float w, float h, int screenH)
        {
            float min = TouchSize(screenH);
            return w >= min && h >= min;
        }
    }
}

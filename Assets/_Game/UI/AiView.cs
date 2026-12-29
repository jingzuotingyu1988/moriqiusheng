// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：AI 工坊页。填接口设置、写一句想要什么、生成、采纳。
// 规矩：界面只调 b.GenerateCustomItemAsync / b.AdoptAiResult，不自己发请求、不自己改数据。
// 说明：Key 存在 PlayerPrefs，不进存档；这一版是 BYOK（玩家自己的 Key，费用他自己付）。
// ============================================================
using UnityEngine;
using Game.Core.Ai;
using Game.Core.Bootstrap;

namespace Game.UI
{
    public static class AiView
    {
        static AiSettingsData _cfg;
        static string _idea = "";
        static bool _dirty;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            if (_cfg == null) _cfg = AiSettings.Load();

            float x = area.x + 16f;
            float w = area.width - 32f;
            float y = area.y + 12f;

            UiTheme.Label(new Rect(x, y, w, 20f),
                "AI 工坊　用你自己的接口 Key，费用由你自己承担（这一版不联网记账）", 13, UiTheme.Accent);
            y += 22f;
            UiTheme.Label(new Rect(x, y, w, 18f),
                "流程：写在下面一句话 → 生成 → 看配方合理就采纳 → 去「合成」页造出来", 12, UiTheme.Dim);
            y += 26f;

            // ---- 接口设置 ----
            UiTheme.Label(new Rect(x, y, 70f, 20f), "接口地址", 12, UiTheme.Dim);
            string url = UiTheme.InputBox(new Rect(x + 72f, y - 2f, w - 72f, 26f), _cfg.BaseUrl);
            if (url != _cfg.BaseUrl) { _cfg.BaseUrl = url; _dirty = true; }
            y += 30f;

            UiTheme.Label(new Rect(x, y, 70f, 20f), "模型名", 12, UiTheme.Dim);
            string model = UiTheme.InputBox(new Rect(x + 72f, y - 2f, 260f, 26f), _cfg.Model);
            if (model != _cfg.Model) { _cfg.Model = model; _dirty = true; }

            UiTheme.Label(new Rect(x + 348f, y, 60f, 20f), "Key", 12, UiTheme.Dim);
            string key = UiTheme.InputBox(new Rect(x + 388f, y - 2f, w - 388f, 26f), _cfg.ApiKey);
            if (key != _cfg.ApiKey) { _cfg.ApiKey = key; _dirty = true; }

            if (_dirty)
            {
                AiSettings.Save(_cfg);
                _dirty = false;
            }
            y += 34f;

            // ---- 想要什么 ----
            UiTheme.Label(new Rect(x, y, w, 18f), "你想要什么（一句话，越具体越好）", 12, UiTheme.Dim);
            y += 20f;
            _idea = UiTheme.InputArea(new Rect(x, y, w, 54f), _idea);
            y += 60f;

            // ---- 生成按钮 ----
            bool canClick = !b.AiBusy;
            Rect btn = new Rect(x, y, 132f, 30f);
            if (UiTheme.Button(btn, b.AiBusy ? "生成中…" : "生成配方", canClick
                    ? new Color(0.20f, 0.34f, 0.24f)
                    : new Color(0.20f, 0.20f, 0.22f)))
            {
                if (canClick) b.GenerateCustomItemAsync(_idea);
            }

            UiTheme.Label(new Rect(x + 146f, y + 5f, w - 146f, 20f),
                string.IsNullOrEmpty(b.AiStatus) ? "示例：一把能撬开铁门的撬棍" : b.AiStatus,
                12, b.AiBusy ? UiTheme.Accent : UiTheme.Dim);
            y += 40f;

            // ---- 结果 ----
            UiTheme.Fill(new Rect(x, y, w, area.yMax - y - 12f), new Color(0.10f, 0.11f, 0.13f, 1f));
            UiTheme.Frame(new Rect(x, y, w, area.yMax - y - 12f), UiTheme.Line);

            if (b.AiLast == null || !b.AiLast.Ok)
            {
                UiTheme.Label(new Rect(x + 12f, y + 12f, w - 24f, 20f),
                    "生成结果会显示在这里。AI 只出草稿，材料必须是你表里已有的东西，不合规会被直接退回。",
                    12, UiTheme.Dim);
                return;
            }

            var item = b.AiLast.Item;
            var recipe = b.AiLast.Recipe;

            UiTheme.Label(new Rect(x + 12f, y + 10f, w - 24f, 22f),
                item.Name + "　[" + CategoryName(item.Category) + "]", 15, UiTheme.Text);

            UiTheme.Label(new Rect(x + 12f, y + 36f, w - 24f, 18f),
                "重量 " + item.Weight.ToString("0.0") + " 公斤　配方：" + b.AiCraft.CostText(recipe, b.DisplayName),
                12, UiTheme.Dim);

            Rect adopt = new Rect(x + 12f, y + 66f, 96f, 30f);
            if (UiTheme.Button(adopt, "采纳", new Color(0.20f, 0.34f, 0.24f)))
            {
                if (b.AdoptAiResult()) ToastLog.Push("已加入合成台，去「合成」页造它");
            }

            Rect drop = new Rect(x + 116f, y + 66f, 96f, 30f);
            if (UiTheme.Button(drop, "丢弃", new Color(0.32f, 0.20f, 0.20f)))
                b.DiscardAiResult();
        }

        static string CategoryName(string cat)
        {
            switch (cat)
            {
                case "tool": return "工具";
                case "consume": return "消耗品";
                case "material": return "材料";
                default: return cat;
            }
        }
    }
}

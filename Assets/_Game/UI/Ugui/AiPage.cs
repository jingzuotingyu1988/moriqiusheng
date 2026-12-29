// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.81 AI 工坊 UGUI）
// 职责：AI 工坊页——填接口（地址/模型/Key）、写一句想要什么、生成、看草稿、采纳。
// 规矩：只调 b.GenerateCustomItemAsync / b.AdoptAiResult / b.DiscardAiResult，
//       不自己发请求、不自己改配方表；Key 存 PlayerPrefs，不进存档。
// 说明：上半截表单只在第一次建，中途不重建——不然每 0.4 秒重建一次，输入框焦点和光标会丢。
//       下半截结果区随数据变，随便重建。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Ai;
using Game.Core.Bootstrap;
using Game.UI.Ugui;

namespace Game.UI
{
    public class AiPage : MobilePage
    {
        AiSettingsData _cfg;

        InputField _url;
        InputField _model;
        InputField _key;
        InputField _idea;

        Text _status;
        RectTransform _result;
        bool _formBuilt;

        protected override string Signature()
        {
            if (_b == null) return "";
            var r = _b.AiLast;
            string tail;
            if (r == null) tail = "none";
            else if (!r.Ok) tail = "err:" + r.Error;
            else tail = "ok:" + (r.Item != null ? r.Item.Name : "?") + ":" + (r.Recipe != null ? r.Recipe.Cost.Count : 0);
            return (_b.AiBusy ? "busy|" : "idle|") + (_b.AiStatus ?? "") + "|" + tail;
        }

        protected override void Rebuild()
        {
            if (_b == null) return;
            if (!_formBuilt) { BuildForm(); _formBuilt = true; }
            RefreshDynamic();
        }

        // ---------------- 上半截：表单（只建一次） ----------------

        void BuildForm()
        {
            _cfg = AiSettings.Load();
            if (_cfg == null) _cfg = new AiSettingsData();

            float pad = UiLayout.Edge;
            float w = W - pad * 2f;
            float y = 8f;

            var t1 = Txt(_body, "AI 工坊　用你自己的接口 Key，费用你自己承担（这版不联网记账）", 28, UiTheme.Accent);
            UiKit.At(t1.rectTransform, pad, y, w, 40f);
            y += 40f;

            var t2 = Txt(_body, "流程：写一句话 → 生成配方 → 看着合理就采纳 → 去「合成」页造出来", 22, UiTheme.Dim);
            UiKit.At(t2.rectTransform, pad, y, w, 34f);
            y += 40f;

            // 第一行：接口地址
            float lab = 132f;
            var u1 = Txt(_body, "接口地址", 24, UiTheme.Dim);
            UiKit.At(u1.rectTransform, pad, y + 20f, lab, 40f);
            _url = UiKit.Input(_body, "Url", "https://…/v1/chat/completions", _cfg.BaseUrl, false, 24);
            UiKit.At(_url.GetComponent<RectTransform>(), pad + lab, y, w - lab, UiLayout.FormRowH);
            _url.onEndEdit.AddListener(delegate (string v) { _cfg.BaseUrl = v; AiSettings.Save(_cfg); });
            y += UiLayout.FormRowH + UiLayout.Gap;

            // 第二行：模型名 + Key
            float modelW = (w - lab - UiLayout.Gap) * 0.42f;
            var u2 = Txt(_body, "模型名", 24, UiTheme.Dim);
            UiKit.At(u2.rectTransform, pad, y + 20f, lab, 40f);
            _model = UiKit.Input(_body, "Model", "例如 gpt-4o-mini", _cfg.Model, false, 24);
            UiKit.At(_model.GetComponent<RectTransform>(), pad + lab, y, modelW, UiLayout.FormRowH);
            _model.onEndEdit.AddListener(delegate (string v) { _cfg.Model = v; AiSettings.Save(_cfg); });

            float kx = pad + lab + modelW + UiLayout.Gap * 2f;
            var u3 = Txt(_body, "Key", 24, UiTheme.Dim);
            UiKit.At(u3.rectTransform, kx, y + 20f, 64f, 40f);
            _key = UiKit.Input(_body, "Key", "sk-…", _cfg.ApiKey, false, 24);
            UiKit.At(_key.GetComponent<RectTransform>(), kx + 64f, y, w - (kx + 64f - pad), UiLayout.FormRowH);
            _key.onEndEdit.AddListener(delegate (string v) { _cfg.ApiKey = v; AiSettings.Save(_cfg); });
            y += UiLayout.FormRowH + UiLayout.Gap;

            // 第三行：想要什么
            var u4 = Txt(_body, "你想要什么（一句话，越具体越好）", 24, UiTheme.Dim);
            UiKit.At(u4.rectTransform, pad, y, w, 36f);
            y += 38f;

            _idea = UiKit.Input(_body, "Idea", "示例：一把能撬开铁门的撬棍", "", true, 26);
            UiKit.At(_idea.GetComponent<RectTransform>(), pad, y, w, UiLayout.IdeaH);
            y += UiLayout.IdeaH + UiLayout.Gap * 2f;

            // 第四行：生成按钮 + 状态
            var gen = Btn(_body, "生成配方", new Color(0.20f, 0.34f, 0.24f), OnGenerate, 28);
            UiKit.At(gen.GetComponent<RectTransform>(), pad, y, 300f, UiLayout.BtnH);

            _status = Txt(_body, "", 24, UiTheme.Dim);
            UiKit.At(_status.rectTransform, pad + 320f, y + 38f, w - 320f, 46f);
            y += UiLayout.BtnH + UiLayout.Gap * 2f;

            // 下半截：结果区（这里只建框，内容每次重画）
            var box = UiKit.Box(_body, "Result", new Color(0.10f, 0.11f, 0.13f, 1f));
            _result = box.rectTransform;
            float rh = H - y - 10f;
            if (rh < 120f) rh = 120f;
            UiKit.At(_result, pad, y, w, rh);
        }

        void OnGenerate()
        {
            if (_b == null || _b.AiBusy) return;
            _cfg.BaseUrl = _url != null ? _url.text : _cfg.BaseUrl;
            _cfg.Model = _model != null ? _model.text : _cfg.Model;
            _cfg.ApiKey = _key != null ? _key.text : _cfg.ApiKey;
            AiSettings.Save(_cfg);
            _b.GenerateCustomItemAsync(_idea != null ? _idea.text : "");
        }

        // ---------------- 下半截：结果（随数据重画） ----------------

        void RefreshDynamic()
        {
            if (_status != null)
            {
                _status.text = _b.AiBusy ? "正在想…（这步要连网，稍等）"
                    : (string.IsNullOrEmpty(_b.AiStatus) ? "示例：一把能撬开铁门的撬棍" : _b.AiStatus);
                _status.color = _b.AiBusy ? UiTheme.Accent : UiTheme.Dim;
            }

            if (_result == null) return;
            for (int i = _result.childCount - 1; i >= 0; i--)
            {
                var c = _result.GetChild(i);
                if (c != null) Object.Destroy(c.gameObject);
            }

            var r = _b.AiLast;
            if (r == null)
            {
                var hint = Txt(_result, "生成结果会显示在这里。AI 只出草稿，材料必须是你表里已有的东西，不合规会被直接退回。", 22, UiTheme.Dim);
                UiKit.At(hint.rectTransform, 16f, 16f, _result.rect.width - 32f, 60f);
                return;
            }

            if (!r.Ok)
            {
                var err = Txt(_result, "没成：" + (r.Error ?? "原因不明"), 24, UiTheme.Bad);
                UiKit.At(err.rectTransform, 16f, 16f, _result.rect.width - 32f, 44f);
                return;
            }

            var item = r.Item;
            var recipe = r.Recipe;

            var name = Txt(_result, item.Name + "　[" + CategoryName(item.Category) + "]", 30, UiTheme.Text);
            UiKit.At(name.rectTransform, 16f, 14f, _result.rect.width - 32f, 44f);

            var info = Txt(_result, "重量 " + item.Weight.ToString("0.0") + " 公斤　配方："
                + _b.AiCraft.CostText(recipe, _b.DisplayName), 24, UiTheme.Dim);
            UiKit.At(info.rectTransform, 16f, 62f, _result.rect.width - 32f, 40f);

            var adopt = Btn(_result, "采纳", new Color(0.20f, 0.34f, 0.24f), OnAdopt, 26);
            UiKit.At(adopt.GetComponent<RectTransform>(), 16f, 112f, 180f, UiLayout.BtnHSmall);

            var drop = Btn(_result, "丢弃", new Color(0.32f, 0.20f, 0.20f), OnDrop, 26);
            UiKit.At(drop.GetComponent<RectTransform>(), 208f, 112f, 180f, UiLayout.BtnHSmall);

            var tip = Txt(_result, "采纳后去「合成」页，它就在配方列表里。", 22, UiTheme.Dim);
            UiKit.At(tip.rectTransform, 16f, 240f, _result.rect.width - 32f, 36f);
        }

        void OnAdopt()
        {
            if (_b == null) return;
            if (_b.AdoptAiResult()) ToastLog.Push("已加入合成台，去「合成」页造它");
        }

        void OnDrop()
        {
            if (_b == null) return;
            _b.DiscardAiResult();
        }

        static string CategoryName(string cat)
        {
            switch (cat)
            {
                case "tool": return "工具";
                case "consume": return "消耗品";
                case "material": return "材料";
                default: return cat ?? "";
            }
        }
    }
}

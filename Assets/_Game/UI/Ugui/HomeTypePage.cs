// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.2.5 G2 后期自建家）
// 职责：后期自选家类型（公寓 / 仓库 / 医院 / 加油站 / 地堡）并付建材建家。
// 规矩：只读 GameBootstrap 的家类型配置与背包/仓库，建家只调 b.BuildHome；
//       不改前期占楼（E 组）的 HomePickPage / 修楼流程；层级 162。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Sim.Home;
using Game.UI.Ugui;

namespace Game.UI
{
    public class HomeTypePage : MonoBehaviour
    {
        public static HomeTypePage I;
        public static bool Open;

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;
        readonly List<Sprite> _sprites = new List<Sprite>();

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            Open = false;
            ClearSprites();
            if (I == this) I = null;
        }

        public static void Show()
        {
            if (StartPage.Open) return;
            var b = GameBootstrap.I;
            if (b == null) return;
            if (I == null) I = b.gameObject.AddComponent<HomeTypePage>();
            I.OpenIt();
        }

        public static void Hide()
        {
            Open = false;
            if (I != null && I._layer != null) I._layer.gameObject.SetActive(false);
            var b = GameBootstrap.I;
            if (b != null && b.Clock != null && !StartPage.Open) b.Clock.Paused = false;
        }

        void OpenIt()
        {
            UiKit.Ensure();
            if (_layer == null) Build();
            Open = true;
            _layer.gameObject.SetActive(true);
            var b = GameBootstrap.I;
            if (b != null && b.Clock != null) b.Clock.Paused = true;
            Redraw();
        }

        void Build()
        {
            var go = new GameObject("HomeTypeLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 162;
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            var dim = UiKit.Box(_layer, "Dim", new Color(0f, 0f, 0f, 0.76f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = UiKit.Box(_layer, "Card", new Color(0.10f, 0.11f, 0.13f, 1f));
            UiKit.At(card.rectTransform, 340f, 70f, 1240f, 920f);
            card.raycastTarget = true;

            _body = UiKit.Node("Body", card.transform);
            UiKit.At(_body, 0f, 0f, 1240f, 920f);

            _layer.gameObject.SetActive(false);
        }

        void ClearSprites()
        {
            for (int i = 0; i < _sprites.Count; i++)
                if (_sprites[i] != null) Object.Destroy(_sprites[i]);
            _sprites.Clear();
        }

        void Redraw()
        {
            ClearSprites();
            for (int i = _body.childCount - 1; i >= 0; i--)
                Object.Destroy(_body.GetChild(i).gameObject);

            var b = GameBootstrap.I;
            if (b == null) return;

            var title = UiKit.Label(_body, "Title", "自建家", 40, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 34f, 14f, 320f, 58f);

            var hint = UiKit.Label(_body, "Hint", "后期自选家类型，付建材建成（只能建一次）", 20,
                new Color(0.52f, 0.55f, 0.58f, 1f), TextAnchor.MiddleRight);
            UiKit.At(hint.rectTransform, 380f, 20f, 826f, 46f);

            if (b.Base == null || b.HomeTypes == null || b.HomeTypes.Count == 0)
            {
                var none = UiKit.Label(_body, "None", "家类型配置没载进来（home_types.json）", 26, UiTheme.Dim, TextAnchor.MiddleLeft);
                UiKit.At(none.rectTransform, 34f, 150f, 1150f, 80f);
                CloseButton("关 闭");
                return;
            }

            if (!b.Base.HomeSet)
            {
                var none = UiKit.Label(_body, "None", "还没有前期据点——先回「我的家」占楼安家，后期再来自建家。", 26, UiTheme.Dim, TextAnchor.MiddleLeft);
                UiKit.At(none.rectTransform, 34f, 150f, 1150f, 80f);
                CloseButton("关 闭");
                return;
            }

            var built = b.HomeTypes.BuiltType(b.Base);
            if (built != null)
            {
                ShowBuilt(b, built);
                return;
            }

            var list = b.HomeTypes.All;
            for (int i = 0; i < list.Count && i < 5; i++)
            {
                var t = list[i];
                if (t == null) continue;
                float y = 84f + i * 146f;

                var row = UiKit.Box(_body, "Row" + i, new Color(0.14f, 0.15f, 0.18f, 1f));
                UiKit.At(row.rectTransform, 16f, y, 1208f, 134f);

                var frame = UiKit.Box(row.transform, "ImgFrame", new Color(0.07f, 0.08f, 0.09f, 1f));
                UiKit.At(frame.rectTransform, 12f, 14f, 110f, 106f);
                var icon = UiKit.Box(frame.transform, "Img", new Color(0.07f, 0.08f, 0.09f, 1f));
                UiKit.At(icon.rectTransform, 0f, 0f, 110f, 106f);
                icon.preserveAspect = true;
                SetSprite(icon, "Art/Sprites/" + t.Sprite);

                string name = t.Name + (string.IsNullOrEmpty(t.Trait) ? "" : "　【" + t.Trait + "】");
                var nameLabel = UiKit.Label(row.transform, "Name", name, 26, UiTheme.Text, TextAnchor.MiddleLeft);
                UiKit.At(nameLabel.rectTransform, 136f, 4f, 800f, 34f);

                var desc = UiKit.Label(row.transform, "Desc", t.Desc ?? "", 18,
                    new Color(0.68f, 0.70f, 0.73f, 1f), TextAnchor.MiddleLeft);
                UiKit.At(desc.rectTransform, 136f, 38f, 800f, 28f);

                var diff = UiKit.Label(row.transform, "Diff", HomeTypeSystem.DifferenceText(t), 17,
                    new Color(0.56f, 0.74f, 0.88f, 1f), TextAnchor.MiddleLeft);
                UiKit.At(diff.rectTransform, 136f, 66f, 800f, 26f);

                bool afford = b.HomeTypes.CanAfford(b.Bag, b.Warehouse, t, out _);
                var cost = UiKit.Label(row.transform, "Cost",
                    "建材：" + HomeTypeSystem.BuildCostText(t, b.DisplayName), 17,
                    afford ? new Color(0.80f, 0.76f, 0.54f, 1f) : new Color(0.84f, 0.50f, 0.46f, 1f),
                    TextAnchor.MiddleLeft);
                UiKit.At(cost.rectTransform, 136f, 94f, 800f, 26f);

                string id = t.Id;
                var btn = UiKit.Btn(row.transform, "Build" + i, "建家",
                    afford ? new Color(0.24f, 0.38f, 0.30f, 1f) : new Color(0.28f, 0.28f, 0.30f, 1f),
                    UiTheme.Text, 24, delegate
                    {
                        string msg = b.BuildHome(id);
                        ToastLog.Push(msg);
                        Redraw();
                    });
                UiKit.At(btn.GetComponent<RectTransform>(), 976f, 26f, 212f, 82f);
            }

            CloseButton("稍后再建");
        }

        void ShowBuilt(GameBootstrap b, HomeTypeDef t)
        {
            var frame = UiKit.Box(_body, "BuiltFrame", new Color(0.07f, 0.08f, 0.09f, 1f));
            UiKit.At(frame.rectTransform, 46f, 120f, 400f, 330f);
            var img = UiKit.Box(frame.transform, "BuiltImg", new Color(0.07f, 0.08f, 0.09f, 1f));
            UiKit.At(img.rectTransform, 4f, 4f, 392f, 322f);
            img.preserveAspect = true;
            SetSprite(img, "Art/Sprites/" + t.Sprite);

            var name = UiKit.Label(_body, "BuiltName", "已建成：" + t.Name
                + (string.IsNullOrEmpty(t.Trait) ? "" : " · " + t.Trait), 34, UiTheme.Good, TextAnchor.MiddleLeft);
            UiKit.At(name.rectTransform, 490f, 116f, 700f, 54f);

            var desc = UiKit.Label(_body, "BuiltDesc", t.Desc ?? "", 22, UiTheme.Text, TextAnchor.UpperLeft);
            UiKit.At(desc.rectTransform, 490f, 178f, 700f, 70f);

            var diff = UiKit.Label(_body, "BuiltDiff", HomeTypeSystem.DifferenceText(t), 21,
                new Color(0.56f, 0.74f, 0.88f, 1f), TextAnchor.UpperLeft);
            UiKit.At(diff.rectTransform, 490f, 258f, 700f, 100f);

            var note = UiKit.Label(_body, "BuiltNote",
                "储物已叠加进据点仓库，睡觉恢复倍率已生效，做饭按自建家厨房规则。\n自建家只能选一次，不能重选。",
                19, new Color(0.62f, 0.65f, 0.68f, 1f), TextAnchor.UpperLeft);
            UiKit.At(note.rectTransform, 490f, 380f, 700f, 80f);

            var total = UiKit.Label(_body, "BuiltTotal",
                "当前仓库占用：" + b.Warehouse.CurrentWeight.ToString("0") + " / " + b.Warehouse.MaxWeight.ToString("0") + " 公斤",
                19, new Color(0.78f, 0.76f, 0.60f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(total.rectTransform, 490f, 470f, 700f, 34f);

            CloseButton("关 闭");
        }

        void SetSprite(Image img, string path)
        {
            var tex = string.IsNullOrEmpty(path) ? null : Resources.Load<Texture2D>(path);
            if (tex == null) { img.sprite = null; return; }
            var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            _sprites.Add(sp);
            img.sprite = sp;
            img.color = Color.white;
        }

        void CloseButton(string caption)
        {
            var close = UiKit.Btn(_body, "Close", caption, new Color(0.22f, 0.25f, 0.30f, 1f), UiTheme.Text, 26,
                delegate { Hide(); });
            UiKit.At(close.GetComponent<RectTransform>(), 870f, 824f, 330f, 72f);
        }
    }
}

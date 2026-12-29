// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.2.3 E2 占楼弹层）
// 职责：开局/据点页弹出的选楼界面——三栋候选楼各有取舍，点一下占一间房并设为据点。
// 规矩：只读 GameBootstrap 的候选楼列表，选楼动作只调 b.PickHome；关掉就整层隐藏。
// 说明：不占页签，做成盖在面板上的弹层；层级 160（低于开场层 200，高于设置层 150）。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.UI.Ugui;

namespace Game.UI
{
    public class HomePickPage : MonoBehaviour
    {
        public static HomePickPage I;
        public static bool Open;

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            Open = false;
            if (I == this) I = null;
        }

        public static void Show()
        {
            if (StartPage.Open) return;
            var b = GameBootstrap.I;
            if (b == null) return;
            if (I == null) I = b.gameObject.AddComponent<HomePickPage>();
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
            var go = new GameObject("HomePickLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 160;
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            var dim = UiKit.Box(_layer, "Dim", new Color(0f, 0f, 0f, 0.76f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = UiKit.Box(_layer, "Card", new Color(0.10f, 0.11f, 0.13f, 1f));
            UiKit.At(card.rectTransform, 340f, 130f, 1240f, 820f);
            card.raycastTarget = true;

            _body = UiKit.Node("Body", card.transform);
            UiKit.At(_body, 0f, 0f, 1240f, 820f);

            _layer.gameObject.SetActive(false);
        }

        void Redraw()
        {
            for (int i = _body.childCount - 1; i >= 0; i--)
                Object.Destroy(_body.GetChild(i).gameObject);

            var b = GameBootstrap.I;
            if (b == null) return;

            var title = UiKit.Label(_body, "Title", "占楼安家", 40, UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 34f, 18f, 480f, 62f);

            var hint = UiKit.Label(_body, "Hint", "选一栋楼，占一楼 1 号房并设为据点", 20,
                new Color(0.52f, 0.55f, 0.58f, 1f), TextAnchor.MiddleRight);
            UiKit.At(hint.rectTransform, 560f, 26f, 646f, 48f);

            if (b.Base != null && b.Base.HomeSet)
            {
                var cur = UiKit.Label(_body, "Current", "我的家：" + b.HomeSummary(), 26, UiTheme.Good, TextAnchor.MiddleLeft);
                UiKit.At(cur.rectTransform, 34f, 150f, 1150f, 80f);
                CloseButton("关 闭");
                return;
            }

            var list = b.CurrentRegion != null ? b.CurrentRegion.HomeCandidates : null;
            if (list == null || list.Count == 0)
            {
                var none = UiKit.Label(_body, "None", "这里没有可占的候选楼", 26, UiTheme.Dim, TextAnchor.MiddleLeft);
                UiKit.At(none.rectTransform, 34f, 150f, 1150f, 80f);
                CloseButton("关 闭");
                return;
            }

            for (int i = 0; i < list.Count && i < 3; i++)
            {
                var c = list[i];
                if (c == null) continue;
                float y = 104f + i * 190f;

                var rowBox = UiKit.Box(_body, "Row" + i, new Color(0.14f, 0.15f, 0.18f, 1f));
                UiKit.At(rowBox.rectTransform, 28f, y, 1184f, 172f);

                var name = UiKit.Label(rowBox.transform, "Name", c.Name + "　【" + c.Trait + "】", 30,
                    UiTheme.Text, TextAnchor.MiddleLeft);
                UiKit.At(name.rectTransform, 20f, 14f, 840f, 46f);

                var desc = UiKit.Label(rowBox.transform, "Desc", c.Desc, 20,
                    new Color(0.68f, 0.70f, 0.73f, 1f), TextAnchor.UpperLeft);
                UiKit.At(desc.rectTransform, 20f, 66f, 840f, 86f);

                string id = c.Id;
                var btn = UiKit.Btn(rowBox.transform, "Pick" + i, "占这间房", new Color(0.24f, 0.38f, 0.30f, 1f),
                    UiTheme.Text, 24, delegate
                    {
                        string msg = b.PickHome(id);
                        ToastLog.Push(msg);
                        if (b.Base != null && b.Base.HomeSet) Hide();
                        else Redraw();
                    });
                UiKit.At(btn.GetComponent<RectTransform>(), 900f, 44f, 252f, 84f);
            }

            CloseButton("稍后再选");
        }

        void CloseButton(string caption)
        {
            var close = UiKit.Btn(_body, "Close", caption, new Color(0.22f, 0.25f, 0.30f, 1f), UiTheme.Text, 26,
                delegate { Hide(); });
            UiKit.At(close.GetComponent<RectTransform>(), 870f, 696f, 330f, 88f);
        }
    }
}
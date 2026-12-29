
// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.0.1 激活弹层）
// 职责：一个能填激活码的弹层——状态、输入框、激活、解绑、"先用着"。
// 规矩：只调 LicenseStore，不自己算码、不读写文件。
// 说明：免费版不拦启动，所以这层平时只有从设置里点"激活码"才出现；
//       以后 StartupGate.RequireLicense 改成 true，开场时就会先弹它，且没有"先用着"。
//       层级 210，比开场层（200）高——必须在开场层上面，不然开场时弹不出来。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Licensing;
using Game.UI.Ugui;

namespace Game.UI
{
    public class LicenseSheet : MonoBehaviour
    {
        public static LicenseSheet I;
        public static bool Open;

        /// <summary>关不掉（启动闸门拦着的时候）。</summary>
        bool _locked;

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;
        InputField _input;

        void Awake() { I = this; }

        void OnDestroy()
        {
            Open = false;
            if (I == this) I = null;
        }

        /// <summary>从设置里点开：可以关。</summary>
        public static void Toggle()
        {
            if (Open) { Hide(); return; }
            Show(false);
        }

        /// <summary>
        /// 弹出来。lockedByGate = true 时没有"先用着"、也没有关闭按钮，只能激活。
        /// </summary>
        public static void Show(bool lockedByGate)
        {
            UiKit.Ensure();
            if (I == null)
            {
                var root = GameBootstrap.I;
                var parent = root != null ? root.gameObject : null;
                var go = parent != null ? parent : new GameObject("LicenseSheet");
                I = go.AddComponent<LicenseSheet>();
            }
            I._locked = lockedByGate;
            I.OpenIt();
        }

        void OpenIt()
        {
            if (_layer == null) Build();
            Open = true;
            _layer.gameObject.SetActive(true);
            Redraw();
        }

        public static void Hide()
        {
            if (I == null) return;
            if (I._locked) return;            // 闸门拦着时不许关
            Open = false;
            if (I._layer != null) I._layer.gameObject.SetActive(false);
        }

        void Build()
        {
            var go = new GameObject("LicenseLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 210;
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            var dim = UiKit.Box(_layer, "Dim", new Color(0f, 0f, 0f, 0.80f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = UiKit.Box(_layer, "Card", new Color(0.10f, 0.11f, 0.13f, 1f));
            UiKit.At(card.rectTransform, 400f, 300f, 1120f, 480f);
            card.raycastTarget = true;

            _body = UiKit.Node("Body", card.transform);
            UiKit.At(_body, 0f, 0f, 1120f, 480f);

            // 输入框只建一次，后面重画不重建（不然打一半的字会丢）
            _input = UiKit.Input(_body, "Code", "LG-XXXX-XXXX-XXXX-XXXX", "", false, 30);
            UiKit.At(_input.GetComponent<RectTransform>(), 40f, 176f, 1040f, 92f);

            _layer.gameObject.SetActive(false);
        }

        void Redraw()
        {
            // 只清掉除输入框以外的子节点
            for (int i = _body.childCount - 1; i >= 0; i--)
            {
                var c = _body.GetChild(i).gameObject;
                if (c == _input.gameObject) continue;
                Object.Destroy(c);
            }

            var title = UiKit.Label(_body, "Title", _locked ? StartupGate.Headline : "激活码", 40,
                UiTheme.Accent, TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 40f, 24f, 700f, 60f);

            var reason = UiKit.Label(_body, "Reason", StartupGate.Reason, 22,
                new Color(0.56f, 0.58f, 0.61f, 1f), TextAnchor.UpperLeft);
            UiKit.At(reason.rectTransform, 40f, 88f, 1040f, 76f);

            var state = UiKit.Label(_body, "State", StartupGate.StatusText, 24,
                new Color(0.62f, 0.68f, 0.62f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(state.rectTransform, 40f, 288f, 1040f, 52f);

            // 激活
            var go = UiKit.Btn(_body, "Go", "激 活", new Color(0.24f, 0.38f, 0.30f, 1f), UiTheme.Text, 32,
                delegate
                {
                    string code = _input != null ? _input.text : "";
                    string msg = LicenseStore.Activate(code);
                    ToastLog.Push(msg);
                    // 成功了就放行
                    if (LicenseStore.ActivatedOnThisDevice)
                    {
                        if (_locked) { _locked = false; Hide(); }
                        else Redraw();
                    }
                    else Redraw();
                });
            UiKit.At(go.GetComponent<RectTransform>(), 40f, 356f, 480f, 96f);

            if (_locked)
            {
                // 闸门拦着：只有激活一条路，救急给一个"去网盘买/问客服"的说明
                var tip = UiKit.Label(_body, "Tip", "没有码？去网盘那个链接里看说明", 22,
                    new Color(0.48f, 0.50f, 0.53f, 1f), TextAnchor.MiddleLeft);
                UiKit.At(tip.rectTransform, 548f, 380f, 532f, 48f);
            }
            else
            {
                var un = UiKit.Btn(_body, "Unbind", "解绑本机", new Color(0.22f, 0.20f, 0.20f, 1f), UiTheme.Text, 28,
                    delegate
                    {
                        ToastLog.Push(LicenseStore.UnbindThis());
                        Redraw();
                    });
                UiKit.At(un.GetComponent<RectTransform>(), 548f, 356f, 240f, 96f);

                var close = UiKit.Btn(_body, "Close", "关 闭", new Color(0.22f, 0.28f, 0.34f, 1f), UiTheme.Text, 28,
                    delegate { Hide(); });
                UiKit.At(close.GetComponent<RectTransform>(), 820f, 356f, 260f, 96f);
            }
        }
    }
}

// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.77 开场层）
// 职责：进游戏第一屏——游戏名 + 三个存档槽 + 新游戏。选完才放开时钟。
// 规矩：只调 b.LoadGame / b.NewGame / b.Clock.Paused，不自己动存档文件。
// 说明：盖在 MobileShell 上面（自己的 Canvas，sortingOrder 200），
//       所以开场时正个游戏世界被挡在后面，玩家看不见也动不了。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Licensing;
using Game.Core.Update;
using Game.UI.Ugui;

namespace Game.UI
{
    public class StartPage : MonoBehaviour
    {
        /// <summary>开场层开着没有（别的模块要判断，别在开场时弹提示）</summary>
        public static bool Open;

        Canvas _canvas;
        RectTransform _layer;
        int _lastW = -1, _lastH = -1;

        void Start()
        {
            UiKit.Ensure();
            Build();
            Show();
        }

        void OnDestroy()
        {
            Open = false;
        }

        void Update()
        {
            if (_layer == null) return;
            int w = Screen.width, h = Screen.height;
            if (w != _lastW || h != _lastH) { _lastW = w; _lastH = h; Layout(w, h); }
        }

        void Show()
        {
            Open = true;
            _layer.gameObject.SetActive(true);
            var b = GameBootstrap.I;
            // 开场时世界先别跑：饿、渴、天黑全停住
            if (b != null && b.Clock != null) b.Clock.Paused = true;

            // ① 启动闸门：免费版 RequireLicense=false，永远不拦；收费版改那一个常量即可
            if (StartupGate.Blocked) LicenseSheet.Show(true);

            // ② 顺手静默查一次有没有新版（地址没配就什么都不发，失败也不打扰）
            UpdateChecker.Check(delegate(string msg)
            {
                if (UpdateChecker.HasNew) ToastLog.Push("有新版本 " + UpdateChecker.Latest + "，去网盘看看");
            });
        }

        void Close()
        {
            Open = false;
            _layer.gameObject.SetActive(false);
            var b = GameBootstrap.I;
            if (b != null && b.Clock != null) b.Clock.Paused = false;
        }

        void Build()
        {
            var go = new GameObject("StartLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 200;           // 比外壳（默认 0）高，盖住一切
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            var bg = UiKit.Box(_layer, "Bg", new Color(0.045f, 0.05f, 0.058f, 1f));
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;   // 必须挡手指：不然开场时下面的摇杆/攻击键还能点

            // 一条压暗的顶带，跟下面的槽卡分开
            var band = UiKit.Box(_layer, "Band", new Color(0.09f, 0.07f, 0.06f, 1f));
            UiKit.At(band.rectTransform, 0f, 0f, 1920f, 300f);

            var title = UiKit.Label(band.transform, "Title", "末日求生", 88, new Color(0.88f, 0.80f, 0.62f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(title.rectTransform, 120f, 70f, 1000f, 110f);

            var sub = UiKit.Label(band.transform, "Sub", "单机 · 斜俯视 · 一天 = 现实 " + DefaultDayText(), 28,
                new Color(0.55f, 0.57f, 0.60f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(sub.rectTransform, 124f, 182f, 1200f, 44f);

            // 三个槽
            float cardW = 480f, cardH = 320f, gap = 40f;
            float totalW = cardW * 3f + gap * 2f;
            float x0 = (1920f - totalW) * 0.5f;

            for (int i = 0; i < SaveSlotCount; i++) DrawSlot(i + 1, x0 + (cardW + gap) * i, 360f, cardW, cardH);

            // 新游戏
            var neu = UiKit.Btn(_layer, "New", "新 游 戏", new Color(0.20f, 0.34f, 0.26f, 1f), UiTheme.Text, 40, delegate
            {
                var b = GameBootstrap.I;
                if (b == null) return;
                b.NewGame();
                Close();
                ToastLog.Push("新的一天开始了：先选一栋楼占间房安家");
                HomePickPage.Show();   // v1.2.3 E2：开局弹选楼
            });
            UiKit.At(neu.GetComponent<RectTransform>(), (1920f - 620f) * 0.5f, 760f, 620f, 140f);

            var tip = UiKit.Label(_layer, "Tip", "点存档槽就是接着玩，点新游戏从头开始", 24,
                new Color(0.45f, 0.47f, 0.50f, 1f), TextAnchor.MiddleCenter);
            UiKit.At(tip.rectTransform, 660f, 916f, 600f, 40f);

            var ver = UiKit.Label(_layer, "Ver", "v" + UpdateConfig.Version, 22, new Color(0.38f, 0.40f, 0.43f, 1f), TextAnchor.MiddleRight);
            UiKit.At(ver.rectTransform, 1560f, 1020f, 320f, 36f);
        }

        const int SaveSlotCount = 3;

        static string DefaultDayText()
        {
            var b = GameBootstrap.I;
            return (b != null ? b.DayMinutes : 30) + " 分钟";
        }

        void DrawSlot(int slot, float x, float y, float w, float h)
        {
            var b = GameBootstrap.I;
            bool has = b != null && b.SlotHasData(slot);

            var card = UiKit.Box(_layer, "Slot" + slot, has ? new Color(0.13f, 0.14f, 0.16f, 1f) : new Color(0.085f, 0.09f, 0.10f, 1f));
            UiKit.At(card.rectTransform, x, y, w, h);

            var head = UiKit.Label(card.transform, "Head", "存档 " + slot, 30,
                has ? new Color(0.85f, 0.83f, 0.75f, 1f) : new Color(0.42f, 0.44f, 0.47f, 1f), TextAnchor.MiddleLeft);
            UiKit.At(head.rectTransform, 26f, 20f, w - 52f, 48f);

            var body = UiKit.Label(card.transform, "Body", has ? b.SlotSummary(slot) : "空格子", 24,
                has ? new Color(0.66f, 0.68f, 0.70f, 1f) : new Color(0.36f, 0.38f, 0.41f, 1f), TextAnchor.UpperLeft);
            UiKit.At(body.rectTransform, 26f, 84f, w - 52f, 140f);

            int s = slot;
            var btn = UiKit.Btn(card.transform, "Go" + slot, has ? "接着玩" : "空着",
                has ? new Color(0.24f, 0.36f, 0.42f, 1f) : new Color(0.14f, 0.15f, 0.17f, 1f), UiTheme.Text, 30,
                delegate
                {
                    var boot = GameBootstrap.I;
                    if (boot == null) return;
                    if (!boot.SlotHasData(s)) { ToastLog.Push("这个槽还是空的，点下面「新游戏」"); return; }
                    boot.LoadGame(s);
                    Close();
                    ToastLog.Push("读档：" + boot.SlotSummary(s));
                });
            UiKit.At(btn.GetComponent<RectTransform>(), 26f, h - 108f, w - 52f, 84f);
        }

        void Layout(int w, int h)
        {
            // CanvasScaler 已经按 1920x1080 等比缩放，这里不用再算，只要保证整层铺满
            if (_layer != null) UiKit.Stretch(_layer);
        }
    }
}

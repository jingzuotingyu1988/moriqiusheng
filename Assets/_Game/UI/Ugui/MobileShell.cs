// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.68 手机外壳）
// 职责：手机主界面外壳——UGUI 的顶部页签条、关闭键、摇杆显示、右下动作键。
//       面板里的正文仍由各 View 用 IMGUI 画（v0.69 起逐页换掉）。
// 规矩：只负责"壳"和把点击转成 TouchState / UiRoot 状态；不许碰游戏数据。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Control;
using Game.Core.Bootstrap;
using Game.Core.Settings;
using Game.UI.Ugui;

namespace Game.UI
{
    public class MobileShell : MonoBehaviour
    {
        public static bool Active;
        public static MobileShell I;

        /// <summary>v0.69：这一页已经换成 UGUI，IMGUI 就别再画了。</summary>
        public static bool PageIsUgui(int tab)
        {
            // v0.81：AI 工坊也换成 UGUI，15 页全部走 UGUI，IMGUI 那条路彻底空闲
            return tab >= 0 && tab < 15;
        }

        public static bool PanelIsOpen { get { return I != null && I._root != null && I._root.PanelOpen; } }

        static readonly string[] TabNames =
        {
            "背包", "合成", "建造", "据点", "AI 工坊", "仓库", "区域", "集市",
            "公告板", "清单", "人口", "农田", "车间", "外出", "存档"
        };

        UiRoot _root;
        RectTransform _panel;
        RectTransform _tabLayer;
        readonly List<Button> _tabBtns = new List<Button>();
        Button _closeBtn;
        Button _gearBtn;   // v0.78：设置
        RectTransform _stickBase;
        RectTransform _stickKnob;
        int _lastW = -1, _lastH = -1;
        int _lastTab = -2;

        void Awake()
        {
            I = this;
            _root = GetComponent<UiRoot>();
            if (_root == null) _root = Object.FindObjectOfType<UiRoot>();
        }

        void Start()
        {
            UiKit.Ensure();
            Build();
            // v1.2.0 B3：点场景居民弹人物卡（拾取器 + 弹层），场景脚本不用改
            if (GetComponent<Game.View.ClickPicker>() == null) gameObject.AddComponent<Game.View.ClickPicker>();
            if (GetComponent<CharacterCardSheet>() == null) gameObject.AddComponent<CharacterCardSheet>();
            // v1.2.8 K3：主界面回家指引（箭头 + 楼名 + 距离）
            if (GetComponent<HomeGuideBar>() == null) gameObject.AddComponent<HomeGuideBar>();
            Active = true;
        }

        void OnDestroy()
        {
            Active = false;
            if (I == this) I = null;
        }

        void Update()
        {
            if (_root == null) return;

            int w = Screen.width, h = Screen.height;
            if (w != _lastW || h != _lastH) { _lastW = w; _lastH = h; Layout(w, h); }

            if (_panel != null && _panel.gameObject.activeSelf != _root.PanelOpen)
                _panel.gameObject.SetActive(_root.PanelOpen);

            // v0.78：面板开着就收起设置键，免得跟面板入口重叠
            if (_gearBtn != null && _gearBtn.gameObject.activeSelf == _root.PanelOpen)
                _gearBtn.gameObject.SetActive(!_root.PanelOpen);

            if (_root.PanelOpen)
            {
                UiRoot.ContentRectPx = UiLayout.ContentRect(w, h);
                if (_root.Tab != _lastTab) { _lastTab = _root.Tab; RefreshTabs(); }
                SyncPages();
            }
            else
            {
                SyncPages();
            }

            UpdateStick(w, h);
        }

        void Build()
        {
            _panel = UiKit.Node("Panel", UiKit.Root);
            UiKit.Stretch(_panel);

            var dim = UiKit.Box(_panel, "Dim", new Color(0f, 0f, 0f, 0.72f));
            UiKit.Stretch(dim.rectTransform);

            var board = UiKit.Box(_panel, "Board", UiTheme.Panel);
            _board = board.rectTransform;

            _tabLayer = UiKit.Node("Tabs", _panel);

            _closeBtn = UiKit.Btn(_panel, "Close", "×", new Color(0.34f, 0.18f, 0.18f, 0.95f), UiTheme.Text, 30,
                delegate { _root.PanelOpen = false; });

            // v0.78：右上角设置键（面板关着时才露出来，别跟关闭键打架）
            _gearBtn = UiKit.Btn(UiKit.Root, "Gear", "设", new Color(0.20f, 0.22f, 0.26f, 0.88f), UiTheme.Text, 26,
                delegate { SettingsSheet.Toggle(); });

            _pageLayer = UiKit.Node("Pages", _panel);

            BuildStick();
            BuildActionButtons();

            _panel.gameObject.SetActive(false);
        }

        RectTransform _board;
        RectTransform _pageLayer;
        BagPage _bagPage;
        BasePage _basePage;
        BuildPage _buildPage;
        MarketPage _marketPage;
        CraftPage _craftPage;
        WarehousePage _warehousePage;
        ExpeditionPage _expeditionPage;
        RegionPage _regionPage;
        BulletinPage _bulletinPage;
        PlanPage _planPage;
        PeoplePage _peoplePage;
        FarmPage _farmPage;
        WorkshopPage _workshopPage;
        SavePage _savePage;
        AiPage _aiPage;   // v0.81

        // ---------------- 布局（屏幕尺寸变了重排） ----------------

        void Layout(int w, int h)
        {
            if (_panel != null)
            {
                // 面板底板：整屏留边
                var pr = UiLayout.PanelRect(w, h);
                UiKit.Place(_board, pr, w, h);

                float touch = UiLayout.TouchSize(h);

                // 关闭键：面板右上，方形 ≥ 触摸最小尺寸
                var close = new Rect(pr.xMax - touch - 8f, pr.y + 8f, touch, touch);
                UiKit.Place(_closeBtn.GetComponent<RectTransform>(), close, w, h);

                // v0.78：设置齿轮在屏幕右上角（面板外，面板开着时由 Update 藏起来）
                var gear = new Rect(w - touch - 24f, 24f, touch, touch);
                UiKit.Place(_gearBtn.GetComponent<RectTransform>(), gear, w, h);

                // 页签条：两行 8 列
                LayoutTabs(w, h);

                // UGUI 页面层：盖在内容区上
                if (_pageLayer != null) UiKit.Place(_pageLayer, UiLayout.ContentRect(w, h), w, h);

                // 动作键与摇杆（v1.2.7 I3：默认/自定义方案都走 ControlLayoutKit）
                // 左下摇杆不动（大小继续走设置里的「摇杆大小」）
                PlaceAt(_stickBase, new Vector2(w * 0.14f, h * 0.15f), touch * 2.2f, w, h);
                _stickKnobSize = touch * 1.15f;

                // 7 个动作键按当前方案的屏幕比例、大小、透明度摆放
                PlaceControl(0, _btnAttack, w, h, touch);
                PlaceControl(1, _btnShoot, w, h, touch);
                PlaceControl(2, _btnInteract, w, h, touch);
                PlaceControl(3, _btnCancel, w, h, touch);
                PlaceControl(4, _btnBag, w, h, touch);
                PlaceControl(5, _btnCar, w, h, touch);
                PlaceControl(6, _btnFlash, w, h, touch);
            }
        }

        void LayoutTabs(int w, int h)
        {
            if (_tabBtns.Count == 0) BuildTabs(w, h);

            for (int i = 0; i < _tabBtns.Count; i++)
            {
                var cell = UiLayout.TabCell(i, w, h);
                UiKit.Place(_tabBtns[i].GetComponent<RectTransform>(), cell, w, h);
            }
        }

        void BuildTabs(int w, int h)
        {
            _tabLayer = UiKit.Node("Tabs", _panel);
            for (int i = 0; i < TabNames.Length; i++)
            {
                int idx = i;
                var btn = UiKit.Btn(_tabLayer, "Tab" + i, TabNames[i], UiKit.ColTabIdle, UiKit.ColText, 26,
                    delegate
                    {
                        _root.Tab = idx;
                        _root.PanelOpen = true;
                        _lastTab = idx;
                        RefreshTabs();
                    });
                // v1.1.5：页签图标化——每个页签头顶一块自己的色块，文字往下挪
                UiKit.TabIcon(btn.transform, i);
                var tabText = btn.GetComponentInChildren<Text>();
                if (tabText != null)
                {
                    tabText.alignment = TextAnchor.LowerCenter;
                    var tr = tabText.rectTransform;
                    if (tr != null) tr.offsetMax = new Vector2(0f, -34f);
                }
                _tabBtns.Add(btn);
            }
        }

        void RefreshTabs()
        {
            int active = _root != null ? _root.Tab : 0;
            for (int i = 0; i < _tabBtns.Count; i++)
            {
                var img = _tabBtns[i].targetGraphic;
                if (img == null) continue;
                img.color = (i == active) ? UiKit.ColTabActive : UiKit.ColTabIdle;   // v1.1.5：选中/未选中走 Palette
            }
        }

        // ---------------- UGUI 页面（v0.69：背包、据点） ----------------

        void SyncPages()
        {
            if (_pageLayer == null || _root == null) return;

            bool open = _root.PanelOpen;
            int tab = _root.Tab;

            if (open && tab == 0 && _bagPage == null) EnsureBag();
            if (open && tab == 2 && _buildPage == null) EnsureBuild();
            if (open && tab == 3 && _basePage == null) EnsureBase();
            if (open && tab == 7 && _marketPage == null) EnsureMarket();
            if (open && tab == 1 && _craftPage == null) EnsureCraft();
            if (open && tab == 5 && _warehousePage == null) EnsureWarehouse();
            if (open && tab == 13 && _expeditionPage == null) EnsureExpedition();
            if (open && tab == 6 && _regionPage == null) EnsureRegion();
            if (open && tab == 8 && _bulletinPage == null) EnsureBulletin();
            if (open && tab == 9 && _planPage == null) EnsurePlan();
            if (open && tab == 10 && _peoplePage == null) EnsurePeople();
            if (open && tab == 11 && _farmPage == null) EnsureFarm();
            if (open && tab == 12 && _workshopPage == null) EnsureWorkshop();
            if (open && tab == 14 && _savePage == null) EnsureSave();
            if (open && tab == 4 && _aiPage == null) EnsureAI();   // v0.81

            SetActive(_bagPage, open && tab == 0);
            SetActive(_buildPage, open && tab == 2);
            SetActive(_basePage, open && tab == 3);
            SetActive(_marketPage, open && tab == 7);
            SetActive(_craftPage, open && tab == 1);
            SetActive(_warehousePage, open && tab == 5);
            SetActive(_expeditionPage, open && tab == 13);
            SetActive(_regionPage, open && tab == 6);
            SetActive(_bulletinPage, open && tab == 8);
            SetActive(_planPage, open && tab == 9);
            SetActive(_peoplePage, open && tab == 10);
            SetActive(_farmPage, open && tab == 11);
            SetActive(_workshopPage, open && tab == 12);
            SetActive(_savePage, open && tab == 14);
            SetActive(_aiPage, open && tab == 4);
        }

        static void SetActive(MonoBehaviour page, bool on)
        {
            if (page == null) return;
            if (page.gameObject.activeSelf != on) page.gameObject.SetActive(on);
        }

        void EnsureBag()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("BagPage", _pageLayer);
            UiKit.Stretch(rt);
            _bagPage = rt.gameObject.AddComponent<BagPage>();
            _bagPage.Mount(rt, b, _root);
        }

        void EnsureBuild()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("BuildPage", _pageLayer);
            UiKit.Stretch(rt);
            _buildPage = rt.gameObject.AddComponent<BuildPage>();
            _buildPage.Mount(rt, b, _root);
        }

        void EnsureMarket()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("MarketPage", _pageLayer);
            UiKit.Stretch(rt);
            _marketPage = rt.gameObject.AddComponent<MarketPage>();
            _marketPage.Mount(rt, b, _root);
        }

        void EnsureBase()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("BasePage", _pageLayer);
            UiKit.Stretch(rt);
            _basePage = rt.gameObject.AddComponent<BasePage>();
            _basePage.Mount(rt, b, _root);
        }

        void EnsureCraft()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("CraftPage", _pageLayer);
            UiKit.Stretch(rt);
            _craftPage = rt.gameObject.AddComponent<CraftPage>();
            _craftPage.Mount(rt, b, _root);
        }

        void EnsureWarehouse()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("WarehousePage", _pageLayer);
            UiKit.Stretch(rt);
            _warehousePage = rt.gameObject.AddComponent<WarehousePage>();
            _warehousePage.Mount(rt, b, _root);
        }

        void EnsureExpedition()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("ExpeditionPage", _pageLayer);
            UiKit.Stretch(rt);
            _expeditionPage = rt.gameObject.AddComponent<ExpeditionPage>();
            _expeditionPage.Mount(rt, b, _root);
        }

        void EnsureRegion()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("RegionPage", _pageLayer);
            UiKit.Stretch(rt);
            _regionPage = rt.gameObject.AddComponent<RegionPage>();
            _regionPage.Mount(rt, b, _root);
        }

        void EnsureBulletin()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("BulletinPage", _pageLayer);
            UiKit.Stretch(rt);
            _bulletinPage = rt.gameObject.AddComponent<BulletinPage>();
            _bulletinPage.Mount(rt, b, _root);
        }

        void EnsurePlan()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("PlanPage", _pageLayer);
            UiKit.Stretch(rt);
            _planPage = rt.gameObject.AddComponent<PlanPage>();
            _planPage.Mount(rt, b, _root);
        }

        void EnsurePeople()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("PeoplePage", _pageLayer);
            UiKit.Stretch(rt);
            _peoplePage = rt.gameObject.AddComponent<PeoplePage>();
            _peoplePage.Mount(rt, b, _root);
        }

        void EnsureFarm()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("FarmPage", _pageLayer);
            UiKit.Stretch(rt);
            _farmPage = rt.gameObject.AddComponent<FarmPage>();
            _farmPage.Mount(rt, b, _root);
        }

        void EnsureWorkshop()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("WorkshopPage", _pageLayer);
            UiKit.Stretch(rt);
            _workshopPage = rt.gameObject.AddComponent<WorkshopPage>();
            _workshopPage.Mount(rt, b, _root);
        }

        void EnsureAI()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("AiPage", _pageLayer);
            UiKit.Stretch(rt);
            _aiPage = rt.gameObject.AddComponent<AiPage>();
            _aiPage.Mount(rt, b, _root);
        }

        void EnsureSave()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            var rt = UiKit.Node("SavePage", _pageLayer);
            UiKit.Stretch(rt);
            _savePage = rt.gameObject.AddComponent<SavePage>();
            _savePage.Mount(rt, b, _root);
        }

        // ---------------- 摇杆 ----------------

        float _stickKnobSize;

        void BuildStick()
        {
            var b = UiKit.Box(_panel, "StickBase", new Color(1f, 1f, 1f, 0.13f));
            b.raycastTarget = false;
            _stickBase = b.rectTransform;
            _stickBase.anchorMin = Vector2.zero;
            _stickBase.anchorMax = Vector2.zero;
            _stickBase.pivot = new Vector2(0.5f, 0.5f);

            var k = UiKit.Box(_panel, "StickKnob", new Color(1f, 1f, 1f, 0.42f));
            k.raycastTarget = false;
            _stickKnob = k.rectTransform;
            _stickKnob.anchorMin = Vector2.zero;
            _stickKnob.anchorMax = Vector2.zero;
            _stickKnob.pivot = new Vector2(0.5f, 0.5f);
        }

        void UpdateStick(int w, int h)
        {
            if (_stickBase == null) return;
            float s = UiLayout.Scale(h);
            if (s <= 0.0001f) s = 1f;

            Vector2 center = TouchState.StickActive
                ? TouchState.StickOrigin
                : new Vector2(w * 0.14f, h * 0.15f);

            // 锚点左下、pivot 中心：anchoredPosition 直接是 canvas 坐标
            _stickKnob.anchoredPosition = new Vector2(center.x / s, center.y / s);
            _stickKnob.sizeDelta = new Vector2(_stickKnobSize / s, _stickKnobSize / s);

            if (TouchState.StickActive)
                _stickBase.anchoredPosition = new Vector2(center.x / s, center.y / s);
            else
                _stickBase.anchoredPosition = new Vector2((w * 0.14f) / s, (h * 0.15f) / s);

            _stickBase.sizeDelta = new Vector2(_stickKnobSize * 2.1f / s, _stickKnobSize * 2.1f / s);
        }

        // ---------------- 右下动作键 ----------------

        Button _btnAttack, _btnInteract, _btnBag, _btnCancel, _btnCar, _btnFlash;
        Button _btnShoot;   // v1.0.2 枪
        Color[] _btnBaseColors;   // v1.2.7 I3：自定义透明度乘在原始底色上

        void BuildActionButtons()
        {
            _btnAttack = UiKit.Btn(_panel, "Attack", "打", new Color(0.74f, 0.22f, 0.18f, 0.80f), UiTheme.Text, 34,
                delegate { TouchState.Press("attack"); });
            _btnShoot = UiKit.Btn(_panel, "Shoot", "枪", new Color(0.62f, 0.42f, 0.18f, 0.80f), UiTheme.Text, 30,
                delegate { TouchState.Press("shoot"); });
            _btnInteract = UiKit.Btn(_panel, "Interact", "拿", new Color(0.26f, 0.52f, 0.32f, 0.80f), UiTheme.Text, 30,
                delegate { TouchState.Press("interact"); });
            _btnBag = UiKit.Btn(_panel, "Bag", "背包", new Color(0.24f, 0.47f, 0.78f, 0.95f), UiTheme.Text, 30,
                delegate { TouchState.Press("bag"); });
            _btnCancel = UiKit.Btn(_panel, "Cancel", "退", new Color(0.34f, 0.34f, 0.38f, 0.75f), UiTheme.Text, 26,
                delegate { TouchState.Press("cancel"); });
            _btnCar = UiKit.Btn(_panel, "Car", "车", new Color(0.44f, 0.38f, 0.22f, 0.75f), UiTheme.Text, 24,
                delegate { TouchState.Press("car"); });
            _btnFlash = UiKit.Btn(_panel, "Flash", "灯", new Color(0.58f, 0.52f, 0.22f, 0.70f), UiTheme.Text, 24,
                delegate { TouchState.Press("flash"); });

            _btnBaseColors = new Color[7];
            _btnBaseColors[0] = ImgColor(_btnAttack);
            _btnBaseColors[1] = ImgColor(_btnShoot);
            _btnBaseColors[2] = ImgColor(_btnInteract);
            _btnBaseColors[3] = ImgColor(_btnCancel);
            _btnBaseColors[4] = ImgColor(_btnBag);
            _btnBaseColors[5] = ImgColor(_btnCar);
            _btnBaseColors[6] = ImgColor(_btnFlash);
        }

        static Color ImgColor(Button btn)
        {
            var img = btn != null ? btn.targetGraphic as Image : null;
            return img != null ? img.color : Color.white;
        }

        /// <summary>方案/单键改动后立刻重排一次 HUD（设置弹层里改完马上在后台生效）。</summary>
        public static void ApplyLayout()
        {
            if (I == null) return;
            int w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0) return;
            I._lastW = w;
            I._lastH = h;
            I.Layout(w, h);
        }

        void PlaceControl(int index, Button btn, int w, int h, float touch)
        {
            if (btn == null) return;

            // v1.2.7 I4：精简模式隐藏低频键（退 / 车 / 手电）
            bool show = ControlLayoutKit.Visible(index);
            if (btn.gameObject.activeSelf != show) btn.gameObject.SetActive(show);
            if (!show) return;

            ControlLayoutKit.KeyLayout v = ControlLayoutKit.GetActive(index);
            float dia = ControlLayoutKit.BaseDiameter(index) * touch * v.Scale;
            float half = dia * 0.5f;
            float cx = Mathf.Clamp(v.X * w, Mathf.Min(half, w * 0.5f), Mathf.Max(w - half, w * 0.5f));
            float cy = Mathf.Clamp(v.Y * h, Mathf.Min(half, h * 0.5f), Mathf.Max(h - half, h * 0.5f));
            PlaceAt(Rt(btn), new Vector2(cx, cy), dia, w, h);

            var img = btn.targetGraphic as Image;
            if (img != null && _btnBaseColors != null && index >= 0 && index < _btnBaseColors.Length)
            {
                Color c = _btnBaseColors[index];
                c.a = Mathf.Clamp01(c.a * v.Alpha);
                img.color = c;
            }
        }

        static RectTransform Rt(Component c)
        {
            return c == null ? null : c.GetComponent<RectTransform>();
        }

        /// <summary>按"屏幕左下原点的中心点 + 直径"摆一个圆，换算成左上原点的方矩形。</summary>
        static void PlaceAt(RectTransform rt, Vector2 centerSop, float diameter, int w, int h)
        {
            if (rt == null) return;
            float left = centerSop.x - diameter * 0.5f;
            float top = (h - centerSop.y) - diameter * 0.5f;
            UiKit.Place(rt, new Rect(left, top, diameter, diameter), w, h);
        }
    }
}

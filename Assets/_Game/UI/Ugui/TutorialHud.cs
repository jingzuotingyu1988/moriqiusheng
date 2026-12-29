// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.80 新手引导）
// 职责：屏幕顶上那条引导横幅——第几步、要干什么。只读 b.Tutorial，不改它。
// 规矩：横幅不吃点击（raycastTarget=false），不许挡住摇杆和按钮。
// 说明：状态全部从 GameBootstrap 读（走了多远自己算、捡/造/盖/睡读计数），
//       判定交给 TutorialGuide，界面只负责显示。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Events;
using Game.Core.Tutorial;
using Game.UI.Ugui;

namespace Game.UI
{
    public class TutorialHud : MonoBehaviour
    {
        RectTransform _panel;
        Text _head;
        Text _goal;

        Vector3 _lastPos;
        bool _hasPos;
        TutorialStep _shown = TutorialStep.Done;
        float _doneHold;

        void Start()
        {
            UiKit.Ensure();
            Build();
            var b = GameBootstrap.I;
            if (b != null) { _lastPos = Pos(b); _hasPos = true; }
        }

        void Build()
        {
            _panel = UiKit.Node("TutorialHud", UiKit.Root);
            _panel.anchorMin = new Vector2(0f, 1f);
            _panel.anchorMax = new Vector2(1f, 1f);
            _panel.pivot = new Vector2(0.5f, 1f);
            _panel.anchoredPosition = new Vector2(0f, -UiLayout.Edge);
            _panel.sizeDelta = new Vector2(-UiLayout.Edge * 2f, UiLayout.HintH);

            var bg = _panel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.09f, 0.82f);
            bg.raycastTarget = false;      // 只要好看，不许挡手

            _head = UiKit.Label(_panel, "Head", "", 30, new Color(1f, 0.86f, 0.45f), TextAnchor.UpperLeft);
            var hr = _head.rectTransform;
            hr.anchorMin = new Vector2(0f, 1f);
            hr.anchorMax = new Vector2(1f, 1f);
            hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -14f);
            hr.sizeDelta = new Vector2(-44f, 42f);

            _goal = UiKit.Label(_panel, "Goal", "", 26, new Color(0.93f, 0.94f, 0.96f), TextAnchor.UpperLeft);
            var gr = _goal.rectTransform;
            gr.anchorMin = new Vector2(0f, 1f);
            gr.anchorMax = new Vector2(1f, 1f);
            gr.pivot = new Vector2(0.5f, 1f);
            gr.anchoredPosition = new Vector2(0f, -60f);
            gr.sizeDelta = new Vector2(-44f, 64f);
            _goal.horizontalOverflow = HorizontalWrapMode.Wrap;
            _goal.verticalOverflow = VerticalWrapMode.Truncate;

            _panel.gameObject.SetActive(false);
        }

        void Update()
        {
            var b = GameBootstrap.I;
            if (b == null || b.Tutorial == null || _panel == null) return;

            // 开场层盖着的时候：不显示、不计数（那会儿玩家还动不了）
            if (StartPage.Open)
            {
                _panel.gameObject.SetActive(false);
                _lastPos = Pos(b);
                _hasPos = true;
                return;
            }

            var g = b.Tutorial;

            // 自己算这一帧走了多少（大跳变当传送，不算走路）
            Vector3 now = Pos(b);
            float moved = 0f;
            if (_hasPos)
            {
                moved = Vector3.Distance(_lastPos, now);
                if (moved > 5f) moved = 0f;
            }
            _lastPos = now;
            _hasPos = true;

            bool built = b.Base != null && b.Base.Buildings != null && b.Base.Buildings.Count > 0;
            g.Advance(Time.deltaTime, moved, b.CraftedCount > 0, built, b.SleptCount > 0);

            if (g.Done)
            {
                if (_doneHold <= 0f && _shown != TutorialStep.Done) _doneHold = 2.5f;   // 完事后再挂两秒半
                if (_shown == TutorialStep.Done) { _panel.gameObject.SetActive(false); return; }
                _doneHold -= Time.deltaTime;
                Show(TutorialStep.Done);
                if (_doneHold <= 0f) { _shown = TutorialStep.Done; _panel.gameObject.SetActive(false); }
                return;
            }

            Show(g.Step);
        }

        static Vector3 Pos(GameBootstrap b)
        {
            return b != null && b.PlayerPositionProvider != null ? b.PlayerPositionProvider() : Vector3.zero;
        }

        void Show(TutorialStep s)
        {
            if (s == _shown) { _panel.gameObject.SetActive(true); return; }

            _shown = s;
            _panel.gameObject.SetActive(true);
            _head.text = TutorialText.Number(s) + "/" + TutorialText.StepCount + "  " + TutorialText.Title(s);
            _goal.text = TutorialText.Goal(s);
        }
    }
}

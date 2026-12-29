// ============================================================
// 【域】Core   【锁】新建区，未锁定（v0.77 前后台与返回键）
// 职责：切到后台就暂停（别让玩家在后台饿死），安卓返回键按层级往回退。
// 规矩：只碰 Clock.Paused 和 UiRoot.PanelOpen，不碰任何玩法数值。
// 说明：返回键顺序——开场层（不理）→ 开着面板（关面板）→ 都没有（连按两次退出）。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.UI;

namespace Game.Core
{
    public class GamePauseGate : MonoBehaviour
    {
        [Header("切到后台自动暂停")]
        public bool PauseOnBackground = true;

        [Header("返回键连按两次退出的间隔（秒）")]
        public float QuitWindow = 2f;

        bool _pausedByUs;
        float _lastBack = -99f;

        void OnApplicationPause(bool pause)
        {
            if (!PauseOnBackground) return;
            var b = GameBootstrap.I;
            if (b == null || b.Clock == null) return;

            if (pause)
            {
                if (!b.Clock.Paused) { _pausedByUs = true; b.Clock.Paused = true; }
            }
            else if (_pausedByUs)
            {
                // 只恢复"我们自己暂停的"，开场层或结算面板暂停的不许乱开
                _pausedByUs = false;
                b.Clock.Paused = false;
            }
        }

        void OnApplicationFocus(bool focus)
        {
            OnApplicationPause(!focus);
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            // 开场层开着：按返回不做事（还没进游戏，别让人误退）
            if (StartPage.Open) return;

            var root = Object.FindObjectOfType<UiRoot>();
            if (root != null && root.PanelOpen)
            {
                root.PanelOpen = false;   // 第一步：先把面板收起来
                _lastBack = -99f;
                return;
            }

            // 第二步：什么都没开，连按两次才退
            if (Time.unscaledTime - _lastBack <= QuitWindow)
            {
                Application.Quit();
                return;
            }
            _lastBack = Time.unscaledTime;
            ToastLog.Push("再按一次返回键就退出游戏");
        }
    }
}

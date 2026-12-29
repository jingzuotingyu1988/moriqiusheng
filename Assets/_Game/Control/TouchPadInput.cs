// ============================================================
// 【域】Control   【锁】新建区，未锁定（v0.67 触摸输入）
// 职责：每帧采集手指/鼠标，写 TouchState。只在左下摇杆热区接管第一根手指。
// 规矩：这里只"读输入写状态"，一个像素都不画。
// ============================================================
using UnityEngine;

namespace Game.Control
{
    public class TouchPadInput : MonoBehaviour
    {
        int _stickFinger = -1;
        bool _mouseStick;

        void Awake()
        {
            // 手机上必开；编辑器里也开，方便鼠标拖摇杆测试
            TouchState.Show = Application.isMobilePlatform || Application.isEditor || TouchState.Show;
        }

        void Update()
        {
            TouchState.Tick();

            if (!TouchState.Show)
            {
                if (TouchState.StickActive) TouchState.ResetStick();
                _stickFinger = -1;
                _mouseStick = false;
                return;
            }

            int w = Screen.width, h = Screen.height;
            TouchState.StickRadius = Mathf.Max(1f, h * 0.085f);

            if (Input.touchCount > 0)
            {
                if (_mouseStick) { _mouseStick = false; TouchState.ResetStick(); }
                ReadTouches(w, h);
            }
            else
            {
                ReadMouse(w, h);
            }
        }

        void ReadTouches(int w, int h)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);

                if (t.phase == TouchPhase.Began && TouchState.TryPressButton(t.position)) continue;

                if (t.phase == TouchPhase.Began && _stickFinger < 0 && TouchMath.InStickArea(t.position, w, h))
                {
                    _stickFinger = t.fingerId;
                    TouchState.StickOrigin = t.position;
                    TouchState.StickPos = t.position;
                    TouchState.StickActive = true;
                    TouchState.Move = Vector2.zero;
                    continue;
                }

                if (t.fingerId != _stickFinger) continue;

                if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    TouchState.StickPos = t.position;
                    TouchState.Move = TouchMath.Stick(t.position - TouchState.StickOrigin, TouchState.StickRadius);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _stickFinger = -1;
                    TouchState.ResetStick();
                }
            }
        }

        void ReadMouse(int w, int h)
        {
            Vector2 mp = Input.mousePosition;

            if (Input.GetMouseButtonDown(0) && TouchState.TryPressButton(mp)) return;

            if (Input.GetMouseButtonDown(0) && TouchMath.InStickArea(mp, w, h))
            {
                _mouseStick = true;
                TouchState.StickOrigin = mp;
                TouchState.StickPos = mp;
                TouchState.StickActive = true;
                TouchState.Move = Vector2.zero;
            }

            if (!_mouseStick) return;

            if (Input.GetMouseButton(0))
            {
                Vector2 cur = Input.mousePosition;
                TouchState.StickPos = cur;
                TouchState.Move = TouchMath.Stick(cur - TouchState.StickOrigin, TouchState.StickRadius);
            }
            else
            {
                _mouseStick = false;
                TouchState.ResetStick();
            }
        }

        void OnDisable()
        {
            TouchState.ResetStick();
            TouchState.ClearButtons();
            _stickFinger = -1;
            _mouseStick = false;
        }
    }
}

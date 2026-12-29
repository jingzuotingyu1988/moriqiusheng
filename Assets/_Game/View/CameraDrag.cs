// ============================================================
// 【域】View   【锁】新建区，未锁定（v1.2.7 操作与视角 I1）
// 职责：在空白处拖动屏幕（或鼠标左键拖）转镜头：左右滑改 Yaw，上下滑改俯仰（15°–75°）。
// 规矩：只改 CameraRig 的 Yaw/Pitch，不动移动/攻击数值；点按钮、摇杆区、面板打开时不接管。
// 说明：多指触摸时只认第一根落在空白处的手指，摇杆与动作键可同时用。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Game.Control;
using Game.Core.Bootstrap;

namespace Game.View
{
    public class CameraDrag : MonoBehaviour
    {
        public const float YawPerScreenWidth = 180f;      // 横滑一整屏宽 → 转 180°
        public const float PitchPerScreenHeight = 160f;   // 竖滑一整屏高 → 调 160°（会被 15°–75° 截住）
        public const float DragStartPx = 8f;              // 超过 8px 才算拖，避免误触点击

        CameraRig _rig;
        Game.UI.UiRoot _uiRoot;

        int _fingerId = -1;
        bool _mouseDown;
        bool _dragging;
        Vector2 _downPos;
        Vector2 _lastPos;

        void Awake()
        {
            _rig = GetComponent<CameraRig>();
        }

        void OnDisable()
        {
            ResetInput();
        }

        void Update()
        {
            if (!CanDrag())
            {
                ResetInput();
                return;
            }

            if (_rig == null) _rig = GetComponent<CameraRig>();
            if (_rig == null) return;

            if (Input.touchCount > 0)
            {
                _mouseDown = false;
                HandleTouches();
                return;
            }

            // 触点全没了（被系统打断等）：清掉旧手指，避免下一根手指被卡住
            _fingerId = -1;
            _dragging = false;
            HandleMouse();
        }

        bool CanDrag()
        {
            if (Game.UI.StartPage.Open) return false;
            if (OpeningPlayer.Playing) return false;
            if (Game.UI.SettingsSheet.Open) return false;
            if (Game.UI.LicenseSheet.Open) return false;
            if (Game.UI.CharacterCardSheet.Open) return false;

            var b = GameBootstrap.I;
            if (b == null || b.Clock == null || b.Clock.Paused) return false;
            if (b.Base == null) return false;

            if (_uiRoot == null) _uiRoot = FindObjectOfType<Game.UI.UiRoot>();
            if (_uiRoot != null && _uiRoot.PanelOpen) return false;
            return true;
        }

        void HandleTouches()
        {
            int w = Screen.width;
            int h = Screen.height;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);

                if (t.phase == TouchPhase.Began)
                {
                    if (_fingerId >= 0) continue;
                    if (!CanStartAt(t.position, w, h)) continue;
                    _fingerId = t.fingerId;
                    _downPos = t.position;
                    _lastPos = t.position;
                    _dragging = false;
                }
                else if (t.fingerId == _fingerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    {
                        Track(t.position, w, h);
                    }
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        _fingerId = -1;
                        _dragging = false;
                    }
                }
            }
        }

        void HandleMouse()
        {
            int w = Screen.width;
            int h = Screen.height;
            Vector2 mp = Input.mousePosition;

            if (Input.GetMouseButtonDown(0))
            {
                _mouseDown = false;
                _dragging = false;
                if (CanStartAt(mp, w, h))
                {
                    _mouseDown = true;
                    _downPos = mp;
                    _lastPos = mp;
                }
            }

            if (!_mouseDown) return;

            if (Input.GetMouseButton(0))
            {
                Track(mp, w, h);
            }
            else
            {
                _mouseDown = false;
                _dragging = false;
            }
        }

        void Track(Vector2 pos, int w, int h)
        {
            if (!_dragging)
            {
                if ((pos - _downPos).sqrMagnitude < DragStartPx * DragStartPx) return;
                _dragging = true;
                _lastPos = _downPos;
            }

            Vector2 delta = pos - _lastPos;
            _lastPos = pos;
            if (delta.sqrMagnitude <= 0.0001f) return;

            float yawDelta = delta.x / Mathf.Max(1, w) * YawPerScreenWidth;
            float pitchDelta = -delta.y / Mathf.Max(1, h) * PitchPerScreenHeight;
            _rig.AddOrbit(yawDelta, pitchDelta);
        }

        bool CanStartAt(Vector2 screenPos, int w, int h)
        {
            if (TouchMath.InStickArea(screenPos, w, h)) return false;
            if (IsOverUi(screenPos)) return false;

            for (int i = 0; i < TouchState.ButtonCount; i++)
            {
                TouchState.TouchButton b = TouchState.Buttons[i];
                if (TouchMath.HitCircle(screenPos, b.Center, b.Radius)) return false;
            }
            return true;
        }

        void ResetInput()
        {
            _fingerId = -1;
            _mouseDown = false;
            _dragging = false;
        }

        static readonly List<RaycastResult> UiHits = new List<RaycastResult>();

        static bool IsOverUi(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            UiHits.Clear();
            var ped = new PointerEventData(es);
            ped.position = screenPos;
            es.RaycastAll(ped, UiHits);
            return UiHits.Count > 0;
        }
    }
}

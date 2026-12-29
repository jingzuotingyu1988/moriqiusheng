// ============================================================
// 【域】View   【锁】新建区，未锁定（v1.2.0 B3 人物卡）
// 职责：点场景里的居民 → 调 CharacterCardSheet 弹人物卡。
// 规矩：只读输入、只读位置和居民名单，不改任何数据；点 UI 控件不拾人。
// 说明：居民没有碰撞体，按屏幕上一圈椭圆（围住身体中段）挑最近的一个；
//       触摸和鼠标都按"按下到抬起位移/时长都小"才算点一下；
//       桌面左键同时仍会触发攻击，这是原有按键规则，不改。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Game.Core.Bootstrap;
using Game.Data.Runtime;

namespace Game.View
{
    public class ClickPicker : MonoBehaviour
    {
        const float BodyHeight = 1.8f;         // 居民身高约 1.8
        const float MinPickPx = 56f;           // 再小也留手指误差，不低于 56 像素
        const float TapMoveRatio = 0.045f;     // 按下到抬起移动不超过屏幕高 4.5%
        const float TapMaxSeconds = 0.45f;

        bool _mouseDown;
        Vector2 _mouseDownPos;
        float _mouseDownTime;

        int _fingerId = -1;
        Vector2 _touchDownPos;
        float _touchDownTime;

        Game.UI.UiRoot _uiRoot;

        void Update()
        {
            if (!CanPick())
            {
                _mouseDown = false;
                _fingerId = -1;
                return;
            }

            if (Input.touchCount > 0)
            {
                _mouseDown = false;
                HandleTouches();
                return;
            }

            HandleMouse();
        }

        bool CanPick()
        {
            if (Game.UI.StartPage.Open) return false;
            if (Game.UI.SettingsSheet.Open) return false;
            if (Game.UI.LicenseSheet.Open) return false;
            if (Game.UI.CharacterCardSheet.Open) return false;

            var b = GameBootstrap.I;
            if (b == null || b.Base == null) return false;
            if (b.Clock != null && b.Clock.Paused) return false;

            if (_uiRoot == null) _uiRoot = FindObjectOfType<Game.UI.UiRoot>();
            if (_uiRoot != null && _uiRoot.PanelOpen) return false;
            return true;
        }

        void HandleTouches()
        {
            int h = Screen.height;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);

                if (t.phase == TouchPhase.Began)
                {
                    if (_fingerId >= 0) continue;
                    if (IsOverUi(t.position)) continue;
                    _fingerId = t.fingerId;
                    _touchDownPos = t.position;
                    _touchDownTime = Time.unscaledTime;
                }
                else if (t.fingerId == _fingerId)
                {
                    if (t.phase == TouchPhase.Ended)
                    {
                        float dt = Time.unscaledTime - _touchDownTime;
                        float move = (t.position - _touchDownPos).magnitude;
                        _fingerId = -1;
                        if (dt <= TapMaxSeconds && move <= h * TapMoveRatio)
                            PickAt(t.position);
                    }
                    else if (t.phase == TouchPhase.Canceled)
                    {
                        _fingerId = -1;
                    }
                    else if ((t.position - _touchDownPos).magnitude > h * TapMoveRatio)
                    {
                        _fingerId = -1;   // 滑走了就不算点
                    }
                }
            }
        }

        void HandleMouse()
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (IsOverUi(Input.mousePosition))
                {
                    _mouseDown = false;
                }
                else
                {
                    _mouseDown = true;
                    _mouseDownPos = Input.mousePosition;
                    _mouseDownTime = Time.unscaledTime;
                }
            }

            if (!Input.GetMouseButtonUp(0) || !_mouseDown) return;
            _mouseDown = false;

            float dt = Time.unscaledTime - _mouseDownTime;
            float move = ((Vector2)Input.mousePosition - _mouseDownPos).magnitude;
            if (dt <= TapMaxSeconds && move <= Screen.height * TapMoveRatio)
                PickAt(Input.mousePosition);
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

        void PickAt(Vector2 screenPos)
        {
            if (!CanPick()) return;

            var b = GameBootstrap.I;
            Camera cam = Camera.main;
            if (b == null || b.Base == null || cam == null) return;

            ResidentView[] views = FindObjectsOfType<ResidentView>();

            ResidentView best = null;
            float bestN = float.MaxValue;

            for (int i = 0; i < views.Length; i++)
            {
                ResidentView v = views[i];
                if (v == null || string.IsNullOrEmpty(v.ResidentName)) continue;

                Vector3 foot = cam.WorldToScreenPoint(v.transform.position);
                Vector3 head = cam.WorldToScreenPoint(v.transform.position + Vector3.up * BodyHeight);
                if (foot.z <= 0f || head.z <= 0f) continue;

                // 拾取圈按这人在屏幕上的实际高矮走：围着身体中段的一圈椭圆
                float bodyH = Mathf.Abs(head.y - foot.y);
                float ry = Mathf.Max(MinPickPx, bodyH * 0.62f);
                float rx = Mathf.Max(MinPickPx * 0.78f, bodyH * 0.42f);
                float cx = (foot.x + head.x) * 0.5f;
                float cy = (foot.y + head.y) * 0.5f;

                float dx = (cx - screenPos.x) / rx;
                float dy = (cy - screenPos.y) / ry;
                float n = dx * dx + dy * dy;
                if (n > 1f || n >= bestN) continue;
                if (FindResident(b.Base.Residents, v.ResidentName) == null) continue;

                bestN = n;
                best = v;
            }

            if (best != null)
                Game.UI.CharacterCardSheet.Show(best.ResidentName);
        }

        static Resident FindResident(List<Resident> list, string name)
        {
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r != null && r.Name == name) return r;
            }
            return null;
        }
    }
}
// ============================================================
// 【域】Control   【锁】新建区，未锁定（v0.67 触摸输入）
// 职责：摇杆换算的纯数学——死区、夹紧、跑动判定、热区判定。**不碰 UnityEngine 输入**，可单测。
// 规矩：改手感只改这里的常量。
// ============================================================
using UnityEngine;

namespace Game.Control
{
    public static class TouchMath
    {
        /// <summary>死区：推不到这么多就不算走。</summary>
        public const float DeadZone = 0.15f;

        /// <summary>推到这么满自动跑（手机没 Shift）。</summary>
        public const float SprintAt = 0.92f;

        /// <summary>摇杆热区占屏幕的比例：左下角 45% 宽 × 50% 高。</summary>
        public const float StickAreaW = 0.45f;
        public const float StickAreaH = 0.50f;

        /// <summary>
        /// 触点相对摇杆圆心的偏移 → 移动向量（长度 0~1）。
        /// 死区之内的位移直接归零；死区外按 (mag-dead)/(1-dead) 重映射，避免"一推就满"。
        /// </summary>
        public static Vector2 Stick(Vector2 delta, float radius)
        {
            if (radius <= 0.0001f) return Vector2.zero;
            float mag = delta.magnitude / radius;
            if (mag <= DeadZone) return Vector2.zero;
            if (mag > 1f) mag = 1f;
            float scaled = (mag - DeadZone) / (1f - DeadZone);
            Vector2 dir = delta.sqrMagnitude > 0.000001f ? delta.normalized : Vector2.zero;
            return dir * scaled;
        }

        /// <summary>是否推满到跑动。</summary>
        public static bool IsSprint(Vector2 move)
        {
            return move.magnitude >= SprintAt;
        }

        /// <summary>触点是否落在左下摇杆热区（屏幕坐标，原点左下）。</summary>
        public static bool InStickArea(Vector2 pos, int screenW, int screenH)
        {
            if (screenW <= 0 || screenH <= 0) return false;
            return pos.x >= 0f && pos.x <= screenW * StickAreaW
                && pos.y >= 0f && pos.y <= screenH * StickAreaH;
        }

        /// <summary>圆形按钮命中：触点是否在圆心半径内（同一坐标系）。</summary>
        public static bool HitCircle(Vector2 pos, Vector2 center, float radius)
        {
            if (radius <= 0f) return false;
            return (pos - center).sqrMagnitude <= radius * radius;
        }
    }
}

// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.6 性能与合批）
// 职责：简易 LOD——离镜头太远的物件直接不画（整组件下的 Renderer 一起开关）。
// 规矩：只开关 Renderer.enabled，不销毁、不改位置；门槛跟画质档位走（QualityTierKit.ViewDistance）。
// 说明：每 0.5 秒看一次距离，别每帧都算。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Settings;

namespace Game.View.Art
{
    public class DistanceCull : MonoBehaviour
    {
        public const float CheckInterval = 0.5f;

        Renderer[] _renderers;
        float _nextCheck;
        bool _hidden;

        /// <summary>纯判断：物件在 maxDist 米以内才画。</summary>
        public static bool ShouldShow(float distance, float maxDist)
        {
            if (maxDist <= 0f) return false;
            return distance <= maxDist;
        }

        void Start()
        {
            _renderers = GetComponentsInChildren<Renderer>();
        }

        void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + CheckInterval;

            var cam = Camera.main;
            if (cam == null) return;

            int q = GameBootstrap.I != null ? GameBootstrap.I.QualityTier : QualityTierKit.Medium;
            float maxDist = QualityTierKit.ViewDistance(q);

            Vector3 d = cam.transform.position - transform.position;
            bool show = ShouldShow(d.magnitude, maxDist);
            if (show == !_hidden) return;

            _hidden = !show;
            if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].enabled = show;
        }
    }
}
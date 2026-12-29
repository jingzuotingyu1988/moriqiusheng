// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.2.8 K3 目标楼指引）
// 职责：选楼后主界面顶部显示回家指引——方向箭头 + 楼名 + 距离。
// 规矩：只读 GameBootstrap 的当前家与区域配置，不改存档、不改规则；
//       主界面面板/弹层打开、开场层盖着时不显示。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.UI.Ugui;

namespace Game.UI
{
    public class HomeGuideBar : MonoBehaviour
    {
        const float BarTop = UiLayout.Edge + UiLayout.HintH + 12f;
        const float BarWidth = 660f;
        const float BarHeight = 88f;

        RectTransform _panel;
        RectTransform _arrowRt;
        Text _name;
        Text _dist;

        void Start()
        {
            UiKit.Ensure();
            Build();
        }

        void Build()
        {
            _panel = UiKit.Node("HomeGuideBar", UiKit.Root);
            _panel.anchorMin = new Vector2(0.5f, 1f);
            _panel.anchorMax = new Vector2(0.5f, 1f);
            _panel.pivot = new Vector2(0.5f, 1f);
            _panel.anchoredPosition = new Vector2(0f, -BarTop);
            _panel.sizeDelta = new Vector2(BarWidth, BarHeight);

            var bg = _panel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.09f, 0.86f);
            bg.raycastTarget = false;
            UiKit.Border(_panel, new Color(0.55f, 0.48f, 0.26f, 0.9f), 2f);

            var arrow = UiKit.Label(_panel, "Arrow", "↑", 48, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleCenter);
            _arrowRt = arrow.rectTransform;
            UiKit.At(_arrowRt, 18f, 8f, 72f, 72f);

            _name = UiKit.Label(_panel, "Name", "", 30, new Color(0.95f, 0.96f, 0.98f), TextAnchor.MiddleLeft);
            UiKit.At(_name.rectTransform, 104f, 14f, 360f, 60f);

            _dist = UiKit.Label(_panel, "Dist", "", 26, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleRight);
            UiKit.At(_dist.rectTransform, 466f, 14f, 176f, 60f);

            _panel.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (_panel == null) return;
            var b = GameBootstrap.I;
            if (!ShouldShow(b) || !TryTarget(b, out string name, out Vector3 target))
            {
                if (_panel.gameObject.activeSelf) _panel.gameObject.SetActive(false);
                return;
            }

            if (!_panel.gameObject.activeSelf) _panel.gameObject.SetActive(true);
            Vector3 pos = PlayerPos(b);
            float dx = target.x - pos.x;
            float dz = target.z - pos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);

            _name.text = "回家：" + name;
            _dist.text = Mathf.RoundToInt(dist) + " 米";

            Vector3 right = Vector3.right, forward = Vector3.forward;
            var cam = Camera.main;
            if (cam != null && cam.transform != null)
            {
                Vector3 cf = cam.transform.forward, cr = cam.transform.right;
                forward = new Vector3(cf.x, 0f, cf.z).normalized;
                right = new Vector3(cr.x, 0f, cr.z).normalized;
                if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
            }

            float deg = ArrowAngleDeg(dx, dz, right.x, right.z, forward.x, forward.z);
            if (_arrowRt != null) _arrowRt.localRotation = Quaternion.Euler(0f, 0f, -deg);
        }

        static bool ShouldShow(GameBootstrap b)
        {
            if (b == null || b.Base == null || !b.Base.HomeSet) return false;
            if (StartPage.Open || MobileShell.PanelIsOpen) return false;
            if (SettingsSheet.Open || LicenseSheet.Open || CharacterCardSheet.Open || ControlLayoutSheet.Open) return false;
            if (HomePickPage.Open || HomeRepairPage.Open || HomeTypePage.Open) return false;
            return true;
        }

        /// <summary>按当前区域配置找到已占楼的楼名与该楼坐标（规则/位置都来自 regions.json）。</summary>
        public static bool TryTarget(GameBootstrap b, out string name, out Vector3 target)
        {
            name = "";
            target = Vector3.zero;
            if (b == null || b.Base == null || !b.Base.HomeSet || b.CurrentRegion == null) return false;
            var list = b.CurrentRegion.HomeCandidates;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c == null || c.Id != b.Base.HomeCandidateId) continue;
                name = c.Name ?? "";
                var spots = b.CurrentRegion.Spots;
                if (spots == null) return false;
                for (int j = 0; j < spots.Count; j++)
                {
                    var s = spots[j];
                    if (s == null || s.SpotId != c.SpotId) continue;
                    target = new Vector3(s.X, 0f, s.Z);
                    return !string.IsNullOrEmpty(name);
                }
                return false;
            }
            return false;
        }

        /// <summary>把世界方向投影到镜头屏幕：返回相对“屏幕向上”的顺时针角度（度）。</summary>
        public static float ArrowAngleDeg(float dx, float dz, float rightX, float rightZ, float forwardX, float forwardZ)
        {
            float right = dx * rightX + dz * rightZ;
            float forward = dx * forwardX + dz * forwardZ;
            return Mathf.Atan2(right, forward) * (180f / Mathf.PI);
        }

        static Vector3 PlayerPos(GameBootstrap b)
        {
            if (b != null && b.PlayerPositionProvider != null) return b.PlayerPositionProvider();
            return Vector3.zero;
        }
    }
}

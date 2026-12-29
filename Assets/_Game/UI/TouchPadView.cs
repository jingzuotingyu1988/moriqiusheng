// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.67 触摸操作层）
// 职责：手机上画左下摇杆 + 右下按钮（交互/攻击/背包/取消/上车/手电）。
// 规矩：只画和登记按钮位置；命中判定在 Control/TouchMath，采集在 Control/TouchPadInput。
//       本版仍是 IMGUI 手绘，v0.68 换 UGUI 时整体替换这个文件即可。
// ============================================================
using UnityEngine;
using Game.Control;

namespace Game.UI
{
    public class TouchPadView : MonoBehaviour
    {
        static Texture2D _circle;
        static bool _inited;

        static void EnsureTex()
        {
            if (_inited) return;
            _inited = true;
            int n = 64;
            _circle = new Texture2D(n, n, TextureFormat.RGBA32, false);
            _circle.wrapMode = TextureWrapMode.Clamp;
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = d <= 1f ? Mathf.Clamp01((1f - d) * 6f) : 0f;   // 边缘 1px 羽化
                    _circle.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            _circle.Apply();
        }

        float S { get { return Mathf.Max(1f, Screen.height / 720f); } }   // 以 720 高为基准缩放

        void OnGUI()
        {
            if (!TouchState.Show) return;
            if (MobileShell.Active) return;   // v0.68：已经有 UGUI 外壳和摇杆了
            EnsureTex();

            int h = Screen.height;
            float s = S;

            // ---- 摇杆位置：按住时跟随手指，松手回左下角固定位 ----
            float r = TouchState.StickRadius;
            Vector2 origin = TouchState.StickActive
                ? TouchState.StickOrigin
                : new Vector2(r * 1.7f, r * 1.7f);
            Vector2 knob = TouchState.StickActive ? TouchState.StickPos : origin;

            DrawCircle(Gui(origin), r * 2f, new Color(1f, 1f, 1f, 0.16f));
            DrawCircle(Gui(origin), r * 0.15f, new Color(1f, 1f, 1f, 0.22f));
            DrawCircle(Gui(knob), r * 0.8f, new Color(0.95f, 0.95f, 0.95f, 0.42f));

            // ---- 按钮：位置用屏幕坐标（原点左下）登记给 Control 层 ----
            float bh = h;
            RegisterButton(0, "attack",   new Vector2(Screen.width * 0.885f, bh * 0.20f), bh * 0.078f, "打", new Color(0.85f, 0.28f, 0.22f, 0.55f));
            RegisterButton(1, "interact", new Vector2(Screen.width * 0.745f, bh * 0.135f), bh * 0.062f, "拿", new Color(0.35f, 0.62f, 0.40f, 0.55f));
            RegisterButton(2, "bag",      new Vector2(Screen.width * 0.865f, bh * 0.435f), bh * 0.048f, "包", new Color(0.30f, 0.42f, 0.62f, 0.50f));
            RegisterButton(3, "cancel",   new Vector2(Screen.width * 0.700f, bh * 0.375f), bh * 0.044f, "退", new Color(0.42f, 0.42f, 0.46f, 0.45f));
            RegisterButton(4, "car",      new Vector2(Screen.width * 0.575f, bh * 0.115f), bh * 0.042f, "车", new Color(0.55f, 0.48f, 0.30f, 0.45f));
            RegisterButton(5, "flash",    new Vector2(Screen.width * 0.575f, bh * 0.255f), bh * 0.042f, "灯", new Color(0.75f, 0.68f, 0.30f, 0.40f));

            TouchState.ButtonCount = 6;
        }

        void RegisterButton(int index, string id, Vector2 center, float radius, string label, Color tint)
        {
            TouchState.SetButton(index, id, center, radius);
            Vector2 gp = Gui(center);
            DrawCircle(gp, radius * 2f, tint);
            var st = new GUIStyle(GUI.skin.label);
            st.alignment = TextAnchor.MiddleCenter;
            st.fontSize = Mathf.RoundToInt(radius * 0.95f);
            st.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
            GUI.Label(new Rect(gp.x - radius, gp.y - radius, radius * 2f, radius * 2f), label, st);
        }

        static Vector2 Gui(Vector2 screenLowLeft)
        {
            return new Vector2(screenLowLeft.x, Screen.height - screenLowLeft.y);
        }

        static void DrawCircle(Vector2 guiCenter, float diameter, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(guiCenter.x - diameter * 0.5f, guiCenter.y - diameter * 0.5f, diameter, diameter), _circle);
            GUI.color = old;
        }
    }
}

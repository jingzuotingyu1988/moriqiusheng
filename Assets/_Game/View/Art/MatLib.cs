
// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.0 画面基线）
// 职责：材质库。同一种颜色只造一份材质，全场共用（sharedMaterial）。
//       这样手机才能合批；也顺手把"每个物体克隆一份材质"这个老毛病治了。
// 规矩：颜色按 1/32 量化做缓存键，避免浮点误差把颜色拆成几百份。
//       不许在这里改场景、不许改单个物体的材质实例。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.Art
{
    public static class MatLib
    {
        /// 颜色量化精度：32 档。两种颜色差不到 1/32 就共用一份材质。
        public const float Quant = 32f;

        static readonly Dictionary<int, Material> _cache = new Dictionary<int, Material>();
        static Shader _shader;
        static bool _shaderTried;

        /// 缓存了几份材质（断言和调试用；正常应个位数到几十）
        public static int Count { get { return _cache.Count; } }

        public static void Clear()
        {
            _cache.Clear();
            _shaderTried = false;
            _shader = null;
        }

        /// 量化后的缓存键：r<<16 | g<<8 | b（不透明材质，alpha 不参与）
        public static int Key(Color c)
        {
            int r = Basic(Mathf.RoundToInt(c.r * Quant));
            int g = Basic(Mathf.RoundToInt(c.g * Quant));
            int b = Basic(Mathf.RoundToInt(c.b * Quant));
            return (r << 16) | (g << 8) | b;
        }

        static int Basic(int v) { return v < 0 ? 0 : (v > 32 ? 32 : v); }

        /// 拿一份该颜色的材质（同一颜色永远返回同一个对象）
        public static Material Get(Color c)
        {
            int k = Key(c);
            Material m;
            if (_cache.TryGetValue(k, out m) && m != null) return m;

            if (!_shaderTried)
            {
                _shaderTried = true;
                _shader = Shader.Find("Standard");
                // Unity 的 Material 没有无参构造：Standard 找不到时退回内置旧版漫反射，再兜底 Sprites/Default
                if (_shader == null) _shader = Shader.Find("Legacy Shaders/Diffuse");
                if (_shader == null) _shader = Shader.Find("Sprites/Default");
            }

            if (_shader == null) return null;   // 真找不到 shader 就不造，别让整场景报错
            m = new Material(_shader);
            m.color = new Color(c.r, c.g, c.b, 1f);
            _cache[k] = m;
            return m;
        }

        /// 给物体上色：换共享材质，**不克隆**
        public static void Paint(Renderer r, Color c)
        {
            if (r == null) return;
            var m = Get(c);
            if (m != null) r.sharedMaterial = m;
        }

        public static void Paint(GameObject go, Color c)
        {
            if (go == null) return;
            Paint(go.GetComponent<Renderer>(), c);
        }

        /// 读物体当前颜色（读共享材质，不克隆）
        public static Color ColorOf(Renderer r)
        {
            if (r == null) return Color.white;
            var m = r.sharedMaterial;
            return m != null ? m.color : Color.white;
        }
    }
}

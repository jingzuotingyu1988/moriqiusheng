// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.69 UGUI 页面）
// 职责：UGUI 页面的公共底座——挂载、定时重建、清空、按钮快捷方式。
// 规矩：页面只读 GameBootstrap 公开状态 + 调公开动作，和 IMGUI 版一样的纪律。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using Game.Core.Bootstrap;
using Game.UI.Ugui;

namespace Game.UI
{
    public abstract class MobilePage : MonoBehaviour
    {
        protected RectTransform _body;
        protected GameBootstrap _b;
        protected UiRoot _root;
        protected float _timer;
        protected bool _dirty = true;
        protected string _sig = "";

        /// <summary>多久重建一次内容（数据会自己变，看着不至于过期）。</summary>
        protected virtual float RefreshInterval { get { return 0.4f; } }

        public void Mount(RectTransform parent, GameBootstrap b, UiRoot root)
        {
            _b = b;
            _root = root;
            _body = UiKit.Region(parent, GetType().Name, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
            _dirty = true;
            Rebuild();
        }

        void Update()
        {
            if (_b == null || _body == null) return;
            _timer += Time.unscaledDeltaTime;
            if (!_dirty && _timer < RefreshInterval) return;
            _timer = 0f;

            // v0.70：先比"数据指纹"，一点没变就不重建——避免每 0.4 秒白拆一遍
            string s = Signature();
            if (!_dirty && s == _sig) return;
            _dirty = false;
            _sig = s;
            Rebuild();
        }

        /// <summary>数据指纹。子类把影响界面的关键值拼进来，变了才重建。</summary>
        protected virtual string Signature() { return ""; }

        public void MarkDirty() { _dirty = true; }

        protected abstract void Rebuild();

        /// <summary>页面可用宽高（canvas 单位）。异常时回退设计基准。</summary>
        protected float W { get { float w = _body != null ? _body.rect.width : 0f; return w > 10f ? w : 1880f; } }
        protected float H { get { float h = _body != null ? _body.rect.height : 0f; return h > 10f ? h : 844f; } }

        protected void Clear()
        {
            if (_body == null) return;
            for (int i = _body.childCount - 1; i >= 0; i--)
            {
                var child = _body.GetChild(i);
                if (child != null) Object.Destroy(child.gameObject);
            }
        }

        // ---------------- 常用小件 ----------------

        protected static Button Btn(Transform parent, string caption, Color bg, UnityAction onClick, int size = 24)
        {
            return UiKit.Btn(parent, "Btn_" + caption, caption, bg, UiTheme.Text, size, onClick);
        }

        protected static Text Txt(Transform parent, string text, int size, Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            return UiKit.Label(parent, "Txt", text, size, color ?? UiTheme.Text, anchor);
        }

        /// <summary>一行"左标题 右数值"。</summary>
        protected static RectTransform Row(Transform parent, string left, string right, float height, Color? color = null)
        {
            var rt = UiKit.Node("Row", parent);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            var l = Txt(rt, left, 24, color ?? UiTheme.Dim);
            UiKit.Stretch(l.rectTransform);
            var r = Txt(rt, right, 24, UiTheme.Text, TextAnchor.MiddleRight);
            UiKit.Stretch(r.rectTransform);
            return rt;
        }

        /// <summary>一行"标题 + 进度条 + 数值"。</summary>
        protected static void Progress(Transform parent, string label, float now, float need, float height, Color fill)
        {
            float ratio = need > 0f ? now / need : 1f;
            var head = Row(parent, label, now.ToString("0.#") + " / " + need.ToString("0.#"), 28f);
            if (head == null) return;

            var track = UiKit.Node("Track", parent);
            var le = track.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 12f;
            le.preferredHeight = 12f;
            var img = track.gameObject.AddComponent<Image>();
            img.color = new Color(0.08f, 0.09f, 0.10f, 1f);
            img.raycastTarget = false;

            var fillRt = UiKit.Node("Fill", track);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(ratio < 0f ? 0f : (ratio > 1f ? 1f : ratio), 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fi = fillRt.gameObject.AddComponent<Image>();
            fi.color = ratio >= 1f ? UiTheme.Good : fill;
            fi.raycastTarget = false;
        }
    }
}

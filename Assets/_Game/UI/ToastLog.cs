// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：左下角消息条。★ 这就是"UI 只订阅事件"的示范：
//       它不轮询任何系统，全部靠 EventBus 推过来。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Events;

namespace Game.UI
{
    public static class ToastLog
    {
        class Entry
        {
            public string Text;
            public float Born;
        }

        const float LifeSeconds = 6f;
        const int MaxCount = 5;

        static readonly List<Entry> _entries = new List<Entry>();
        static bool _hooked;

        public static void Init()
        {
            if (_hooked) return;
            _hooked = true;

            EventBus.Subscribe<ToastEvent>(OnToast);
            EventBus.Subscribe<BookUnlockedEvent>(OnBookUnlocked);
            EventBus.Subscribe<RegionClearedEvent>(OnRegionCleared);
            EventBus.Subscribe<CompanionSaidEvent>(OnCompanionSaid);
        }

        public static void Push(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _entries.Add(new Entry { Text = text, Born = Time.time });
            while (_entries.Count > MaxCount) _entries.RemoveAt(0);
        }

        static void OnToast(ToastEvent e) { Push(e.Text); }

        static void OnBookUnlocked(BookUnlockedEvent e)
        {
            GameBootstrap b = GameBootstrap.I;
            string name = b != null ? b.DisplayName(e.BookId) : e.BookId;
            Push("《" + name + "》拼齐了，加成已生效");
        }

        static void OnRegionCleared(RegionClearedEvent e) { Push("区域已稳定，下一区域可解锁"); }

        static void OnCompanionSaid(CompanionSaidEvent e)
        {
            GameBootstrap b = GameBootstrap.I;
            string who = b != null && b.Companion != null ? b.Companion.DisplayName : "同伴";
            Push(who + "：" + e.Text);
        }

        public static void Draw()
        {
            float y = Screen.height - 40f;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                Entry e = _entries[i];
                float age = Time.time - e.Born;
                if (age > LifeSeconds) { _entries.RemoveAt(i); continue; }

                float alpha = age > LifeSeconds - 1.5f ? (LifeSeconds - age) / 1.5f : 1f;
                if (alpha < 0f) alpha = 0f;

                Rect r = new Rect(12f, y, 420f, 24f);
                UiTheme.Fill(r, new Color(0.06f, 0.07f, 0.08f, 0.72f * alpha));
                UiTheme.Label(r, e.Text, 13, new Color(0.92f, 0.92f, 0.90f, alpha));

                y -= 26f;
            }
        }
    }
}

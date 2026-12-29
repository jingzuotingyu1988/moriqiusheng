// ============================================================
// 【域】Sim/Books   【锁】L1 未锁定
// 职责：书碎片收集、拼成整本、提供永久加成。
// 对外接口：IBookSystem
// 加成值一律保存在这里，别的域通过 Multiplier("build") 这类方式取用。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Core.Events;

namespace Game.Sim.Books
{
    public interface IBookSystem
    {
        /// 收到一页残页。返回 true 表示这一页正好把整本拼齐了。
        bool AddFragment(string bookId);
        int FragmentCount(string bookId);
        /// storage / food / build；没解锁的返回 1（即无加成）
        float Multiplier(string modifier);
        bool IsUnlocked(string bookId);
        List<string> UnlockedBooks { get; }
    }

    public class BookSystem : IBookSystem
    {
        readonly Dictionary<string, BookDef> _defs = new Dictionary<string, BookDef>();
        readonly Dictionary<string, int> _fragments = new Dictionary<string, int>();
        readonly Dictionary<string, float> _mods = new Dictionary<string, float>();
        readonly List<string> _unlocked = new List<string>();

        public BookSystem(BookConfig cfg)
        {
            if (cfg == null || cfg.Books == null) return;
            for (int i = 0; i < cfg.Books.Count; i++)
            {
                var b = cfg.Books[i];
                if (b == null || string.IsNullOrEmpty(b.Id) || _defs.ContainsKey(b.Id)) continue;
                _defs.Add(b.Id, b);
            }
        }

        public List<string> UnlockedBooks { get { return _unlocked; } }

        public bool IsUnlocked(string bookId) { return _unlocked.Contains(bookId); }

        public int FragmentCount(string bookId)
        {
            return _fragments.TryGetValue(bookId, out int c) ? c : 0;
        }

        public bool AddFragment(string bookId)
        {
            if (string.IsNullOrEmpty(bookId) || !_defs.TryGetValue(bookId, out var def)) return false;
            if (IsUnlocked(bookId)) return false;

            _fragments[bookId] = FragmentCount(bookId) + 1;
            if (_fragments[bookId] < def.FragmentNeeded) return false;

            _unlocked.Add(bookId);
            if (!string.IsNullOrEmpty(def.Modifier))
            {
                float old = _mods.TryGetValue(def.Modifier, out float v) ? v : 0f;
                _mods[def.Modifier] = old + def.Value;
            }

            EventBus.Publish(new BookUnlockedEvent(bookId, def.Modifier, def.Value));
            return true;
        }

        public float Multiplier(string modifier)
        {
            if (string.IsNullOrEmpty(modifier)) return 1f;
            return _mods.TryGetValue(modifier, out float v) ? 1f + v : 1f;
        }

        // ---- 存档 ----
        public void LoadFrom(List<string> unlocked, List<string> fragmentIds, List<int> fragmentCounts)
        {
            _unlocked.Clear();
            _fragments.Clear();
            _mods.Clear();

            if (fragmentIds != null && fragmentCounts != null)
                for (int i = 0; i < fragmentIds.Count && i < fragmentCounts.Count; i++)
                    _fragments[fragmentIds[i]] = fragmentCounts[i];

            if (unlocked != null)
                for (int i = 0; i < unlocked.Count; i++)
                {
                    string id = unlocked[i];
                    if (!_defs.TryGetValue(id, out var def)) continue;
                    _unlocked.Add(id);
                    if (!string.IsNullOrEmpty(def.Modifier))
                    {
                        float old = _mods.TryGetValue(def.Modifier, out float v) ? v : 0f;
                        _mods[def.Modifier] = old + def.Value;
                    }
                }
        }

        public void SaveTo(List<string> unlocked, List<string> fragmentIds, List<int> fragmentCounts)
        {
            unlocked.Clear(); fragmentIds.Clear(); fragmentCounts.Clear();
            unlocked.AddRange(_unlocked);
            foreach (var kv in _fragments)
            {
                fragmentIds.Add(kv.Key);
                fragmentCounts.Add(kv.Value);
            }
        }
    }
}

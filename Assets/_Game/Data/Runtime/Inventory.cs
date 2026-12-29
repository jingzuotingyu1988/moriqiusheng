// ============================================================
// 【域】Data/Runtime   【锁】L1 未锁定
// 职责：容器（背包 / 仓库 / 车斗 / 储物箱通用）。三条上限：重量（公斤）、体积（升）、格位（几种东西）。
// 纯 C#，不引用 UnityEngine。
// 说明（v0.43）：光有重量不够——30 公斤的背包塞 30 瓶水（30 升）刚好满，再加一床被子就超体积；
//              而 60 片铁片 90 公斤，先撞重量。三样都得管：
//              重量管"背不背得动"，体积管"装不装得下"，格位管"能塞几种"（同种堆叠算一格）。
//              体积 / 格位传 0 = 这条不限（老容器、地上的掉包不设限）。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Events;
using Game.Core.Save;

namespace Game.Data.Runtime
{
    public class Inventory
    {
        public float MaxWeight;
        public float MaxVolume;   // 升，0 = 不限
        public int MaxSlots;      // 种数，0 = 不限

        readonly Dictionary<string, int> _items = new Dictionary<string, int>();
        readonly Func<string, float> _weightOf;
        readonly Func<string, float> _volumeOf;

        public Inventory(Func<string, float> weightOf, float maxWeight = 30f,
                         Func<string, float> volumeOf = null, float maxVolume = 0f, int maxSlots = 0)
        {
            _weightOf = weightOf ?? (id => 0f);
            _volumeOf = volumeOf;
            MaxWeight = maxWeight;
            MaxVolume = maxVolume;
            MaxSlots = maxSlots;
        }

        public int DistinctCount { get { return _items.Count; } }

        /// 已经塞了几种东西（= 占了几格）
        public int UsedSlots { get { return _items.Count; } }

        public float CurrentWeight
        {
            get
            {
                float sum = 0f;
                foreach (var kv in _items) sum += _weightOf(kv.Key) * kv.Value;
                return sum;
            }
        }

        public float VolumeOf(string id)
        {
            if (string.IsNullOrEmpty(id) || _volumeOf == null) return 0f;
            return _volumeOf(id);
        }

        public float CurrentVolume
        {
            get
            {
                if (_volumeOf == null) return 0f;
                float sum = 0f;
                foreach (var kv in _items) sum += _volumeOf(kv.Key) * kv.Value;
                return sum;
            }
        }

        public int Count(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            return _items.TryGetValue(id, out int c) ? c : 0;
        }

        public IEnumerable<KeyValuePair<string, int>> All { get { return _items; } }

        /// 三条上限全过才算能加。返回 false 时 out 一个原因，界面直接拿去说人话。
        public bool CanAdd(string id, int count, out string whyNot)
        {
            whyNot = null;
            if (string.IsNullOrEmpty(id) || count <= 0) { whyNot = "东西不对"; return false; }

            float w = _weightOf(id) * count;
            if (CurrentWeight + w > MaxWeight + 0.0001f) { whyNot = "超重"; return false; }

            if (MaxVolume > 0.0001f && _volumeOf != null)
            {
                float v = _volumeOf(id) * count;
                if (CurrentVolume + v > MaxVolume + 0.0001f) { whyNot = "装不下（体积满）"; return false; }
            }

            if (MaxSlots > 0 && Count(id) <= 0 && _items.Count >= MaxSlots)
            { whyNot = "格子满了（东西太杂）"; return false; }

            return true;
        }

        public bool CanAdd(string id, int count)
        {
            string _;
            return CanAdd(id, count, out _);
        }

        public bool TryAdd(string id, int count)
        {
            string why;
            if (!CanAdd(id, count, out why)) return false;
            _items[id] = Count(id) + count;
            EventBus.Publish(new ItemAddedEvent(id, count));
            return true;
        }

        public bool TryRemove(string id, int count)
        {
            if (count <= 0 || Count(id) < count) return false;
            int left = Count(id) - count;
            if (left <= 0) _items.Remove(id);
            else _items[id] = left;
            EventBus.Publish(new ItemRemovedEvent(id, count));
            return true;
        }

        public void Clear() { _items.Clear(); }

        public List<ItemStackData> ToSave()
        {
            var list = new List<ItemStackData>();
            foreach (var kv in _items)
                list.Add(new ItemStackData { Id = kv.Key, Count = kv.Value });
            return list;
        }

        public void LoadFrom(List<ItemStackData> data)
        {
            _items.Clear();
            if (data == null) return;
            for (int i = 0; i < data.Count; i++)
            {
                var d = data[i];
                if (d == null || string.IsNullOrEmpty(d.Id) || d.Count <= 0) continue;
                _items[d.Id] = Count(d.Id) + d.Count;
            }
        }
    }
}

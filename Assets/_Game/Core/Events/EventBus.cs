// ============================================================
// 【域】Core/Events   【锁】L1 未锁定
// 职责：全局事件总线。跨域通信的唯一通道。
// 规矩：Sim 不直接调 UI，UI 不直接改 Sim 数据，全部走这里。
// ============================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Events
{
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> Table = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            var key = typeof(T);
            if (Table.TryGetValue(key, out var existing))
                Table[key] = (Action<T>)existing + handler;
            else
                Table[key] = handler;
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            var key = typeof(T);
            if (!Table.TryGetValue(key, out var existing)) return;
            var next = (Action<T>)existing - handler;
            if (next == null) Table.Remove(key);
            else Table[key] = next;
        }

        public static void Publish<T>(T evt) where T : struct
        {
            if (!Table.TryGetValue(typeof(T), out var d)) return;
            var handlers = (Action<T>)d;
            var list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try { ((Action<T>)list[i]).Invoke(evt); }
                catch (Exception e) { Debug.LogError("[EventBus] " + typeof(T).Name + " 处理异常：" + e); }
            }
        }

        public static void Clear() { Table.Clear(); }
    }
}

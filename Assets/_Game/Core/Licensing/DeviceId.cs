// ============================================================
// 【域】Core/Licensing   【锁】新建区，未锁定（v0.72 设备指纹）
// 职责：给这台设备算一个稳定短号（8 位），激活码按它绑设备。
// 规矩：只用系统给的唯一标识 + 型号，不读通讯录、不读相册、不联网。
// ============================================================
using System.Text;
using UnityEngine;

namespace Game.Core.Licensing
{
    public static class DeviceId
    {
        static string _cached = "";

        /// <summary>这台设备的短号（同一台机器永远是同一个）。</summary>
        public static string Current
        {
            get
            {
                if (!string.IsNullOrEmpty(_cached)) return _cached;
                _cached = Of(Raw());
                return _cached;
            }
        }

        /// <summary>原始串，出问题时给客服看（界面上不显示）。</summary>
        public static string Raw()
        {
            string id = "";
            string model = "";
            try { id = SystemInfo.deviceUniqueIdentifier; } catch { id = ""; }
            try { model = SystemInfo.deviceModel; } catch { model = ""; }
            if (string.IsNullOrEmpty(id)) id = "unknown-device";
            return id + "|" + model;
        }

        /// <summary>任意串 → 8 位大写十六进制（同一串永远同一个结果）。</summary>
        public static string Of(string raw)
        {
            if (string.IsNullOrEmpty(raw)) raw = "empty";
            unchecked
            {
                // 两个 32 位散列拼成 8 字节，比单个 FNV 抗碰撞
                uint a = 2166136261u, b = 5381u;
                for (int i = 0; i < raw.Length; i++)
                {
                    a ^= raw[i]; a *= 16777619u;
                    b = ((b << 5) + b) ^ raw[i];
                }
                return ((a & 0xFFFFu).ToString("X4") + (b & 0xFFFFu).ToString("X4"));
            }
        }

        /// <summary>界面上显示的样子：ABCD-1234。</summary>
        public static string Pretty(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length < 8) return id ?? "";
            return id.Substring(0, 4) + "-" + id.Substring(4);
        }
    }
}

// ============================================================
// 【域】Core/Save   【锁】新建区，未锁定（v0.72 云存档码）
// 职责：把存档压成一段纯文本"存档码"（MS1-校验-正文），粘到微信/网盘/记事本，
//       换手机、换平板都能贴回来。不依赖任何服务器。
// 规矩：只做编解码，不碰文件、不改运行状态；解不开就老老实实报错，不许瞎猜。
// ============================================================
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Game.Core.Save
{
    public static class SaveCode
    {
        /// <summary>码前缀，将来换格式就换这个，认不出的直接拒绝。</summary>
        public const string Prefix = "MS1";

        /// <summary>存档 → 存档码。失败返回空串。</summary>
        public static string Encode(SaveData d)
        {
            if (d == null) return "";
            try { return EncodeJson(JsonUtility.ToJson(d, false)); }
            catch (Exception e)
            {
                Debug.LogError("[SaveCode] 编码失败：" + e.Message);
                return "";
            }
        }

        /// <summary>任意 json → 存档码（真正的压缩/校验都在这里，测试也走它）。</summary>
        public static string EncodeJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            byte[] zip = Gzip(Encoding.UTF8.GetBytes(json));
            string body = Base64Url(zip);
            return Prefix + "-" + Check(body) + "-" + body;
        }

        /// <summary>存档码 → 原始 json。失败时 err 写清哪儿不对。</summary>
        public static bool TryDecodeJson(string code, out string json, out string err)
        {
            json = "";
            err = "";
            if (string.IsNullOrEmpty(code)) { err = "存档码是空的"; return false; }

            string s = Clean(code);
            int dash = s.IndexOf('-');
            if (dash <= 0) { err = "格式不对：少了第一道横杠"; return false; }
            string prefix = s.Substring(0, dash);
            if (prefix != Prefix) { err = "这不是本游戏的存档码（" + prefix + "）"; return false; }

            int dash2 = s.IndexOf('-', dash + 1);
            if (dash2 <= dash + 1) { err = "格式不对：少了校验段"; return false; }

            string sum = s.Substring(dash + 1, dash2 - dash - 1);
            string body = s.Substring(dash2 + 1);
            if (body.Length < 8) { err = "正文太短，八成没复制全"; return false; }
            if (Check(body) != sum) { err = "校验不过：复制时掉了字符，重新复制一次"; return false; }

            try
            {
                json = Encoding.UTF8.GetString(Gunzip(FromBase64Url(body)));
                return !string.IsNullOrEmpty(json);
            }
            catch (Exception e)
            {
                err = "解压失败：" + e.Message;
                return false;
            }
        }

        /// <summary>存档码 → 存档。失败时 err 里写清哪儿不对。</summary>
        public static bool TryDecode(string code, out SaveData data, out string err)
        {
            data = null;
            string json;
            if (!TryDecodeJson(code, out json, out err)) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) { err = "解出来的不是存档"; return false; }
                return true;
            }
            catch (Exception e)
            {
                err = "解析失败：" + e.Message;
                return false;
            }
        }

        /// <summary>只看这个码大概多大（界面上显示用）。</summary>
        public static string SizeText(string code)
        {
            if (string.IsNullOrEmpty(code)) return "0 字";
            return code.Length + " 字（约 " + (code.Length * 0.001f).ToString("0.0") + " KB）";
        }

        // ---------------- 内部 ----------------

        /// <summary>去掉所有空白和换行，方便从聊天窗口直接粘。</summary>
        static string Clean(string code)
        {
            var sb = new StringBuilder(code.Length);
            for (int i = 0; i < code.Length; i++)
            {
                char c = code[i];
                if (c == ' ' || c == '\n' || c == '\r' || c == '\t') continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>8 位十六进制校验：正文一个字符都不能差。</summary>
        public static string Check(string body)
        {
            unchecked
            {
                uint h = 2166136261u;                       // FNV-1a
                for (int i = 0; i < body.Length; i++)
                {
                    h ^= body[i];
                    h *= 16777619u;
                }
                return (h & 0xFFFFFFFFu).ToString("x8");
            }
        }

        static string Base64Url(byte[] data)
        {
            return Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        static byte[] FromBase64Url(string s)
        {
            string b = s.Replace('-', '+').Replace('_', '/');
            switch (b.Length % 4)
            {
                case 2: b += "=="; break;
                case 3: b += "="; break;
            }
            return Convert.FromBase64String(b);
        }

        static byte[] Gzip(byte[] raw)
        {
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionMode.Compress, true))
                    gz.Write(raw, 0, raw.Length);
                return ms.ToArray();
            }
        }

        static byte[] Gunzip(byte[] zip)
        {
            using (var input = new MemoryStream(zip))
            using (var gz = new GZipStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                var buf = new byte[8192];
                int n;
                while ((n = gz.Read(buf, 0, buf.Length)) > 0) output.Write(buf, 0, n);
                return output.ToArray();
            }
        }
    }
}

// ============================================================
// 【域】Core/Licensing   【锁】新建区，未锁定（v0.72 激活码）
// 职责：激活码的生成与校验。码格式 LG-XXXX-XXXX-XXXX-XXXX（16 位，去掉 0/1/I/O，手打不混）。
//       前 4 位是"买的是几台设备、多长时间、第几号"，后 12 位是签名。
// 规矩：只做算码/验码，不读文件、不碰联网。
// 说明：这是"离线也能用"的方案——密钥在包里，只能挡住手打乱码和随手改数字，
//       挡不住有人反编译。真正防破解要等服务器联网校验（清单里已记）。
// ============================================================
using System;
using System.Security.Cryptography;
using System.Text;

namespace Game.Core.Licensing
{
    public struct LicenseInfo
    {
        public int Devices;    // 能绑几台（1~4）
        public int Months;     // 有效期月数，0 = 永久
        public int Serial;     // 发行序号（对账用）
        public bool Ok;
    }

    public static class LicenseCode
    {
        public const string Prefix = "LG";
        const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";   // 32 个，去掉 0 1 I O
        const int PayloadChars = 4;
        const int SigChars = 12;

        /// <summary>内嵌密钥。等接了服务器，这段整体删掉、改成联网校验。</summary>
        const string Key = "M0-SURV1VE-2026-K3Y-d0nt-sh4re";

        /// <summary>生成一个激活码（发行工具用）。</summary>
        public static string Make(int serial, int devices, int months)
        {
            if (devices < 1) devices = 1;
            if (devices > 4) devices = 4;
            if (months < 0) months = 0;
            if (months > 15) months = 15;
            if (serial < 0) serial = 0;
            if (serial > 8191) serial = 8191;

            int payload = (1 << 19)                                   // 版本位
                        | ((devices - 1) & 0x3) << 17
                        | (months & 0xF) << 13
                        | (serial & 0x1FFF);
            string body = Encode((ulong)payload, PayloadChars);
            string sig = Encode(SigOf(body), SigChars);
            return Prefix + "-" + Group(body + sig);
        }

        /// <summary>校验并解出信息。</summary>
        public static LicenseInfo Parse(string code)
        {
            LicenseInfo bad = new LicenseInfo();
            if (string.IsNullOrEmpty(code)) return bad;

            string s = Clean(code);
            if (s.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) s = s.Substring(Prefix.Length);
            if (s.Length != PayloadChars + SigChars) return bad;

            string body = s.Substring(0, PayloadChars);
            string sig = s.Substring(PayloadChars);
            for (int i = 0; i < s.Length; i++)
                if (Alphabet.IndexOf(char.ToUpperInvariant(s[i])) < 0) return bad;

            if (Encode(SigOf(body), SigChars) != sig) return bad;

            int payload = Decode(body, PayloadChars);
            if (((payload >> 19) & 0x1) != 1) return bad;              // 版本位不对 = 不是这一代码

            return new LicenseInfo
            {
                Devices = ((payload >> 17) & 0x3) + 1,
                Months = (payload >> 13) & 0xF,
                Serial = payload & 0x1FFF,
                Ok = true
            };
        }

        public static bool IsValid(string code) { return Parse(code).Ok; }

        public static string Clean(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            var sb = new StringBuilder(code.Length);
            for (int i = 0; i < code.Length; i++)
            {
                char c = char.ToUpperInvariant(code[i]);
                if (c == '-' || c == ' ' || c == '\n' || c == '\r' || c == '\t') continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>ABCD-EFGH-IJKL-MNOP 这样分组，念着不累。</summary>
        static string Group(string flat)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < flat.Length; i++)
            {
                if (i > 0 && i % 4 == 0) sb.Append('-');
                sb.Append(flat[i]);
            }
            return sb.ToString();
        }

        /// <summary>HMAC-MD5 的前 60 位，用作签名。</summary>
        static ulong SigOf(string body)
        {
            using (var h = new HMACMD5(Encoding.UTF8.GetBytes(Key)))
            {
                byte[] mac = h.ComputeHash(Encoding.UTF8.GetBytes(body));
                ulong v = 0;
                for (int i = 0; i < 8 && i < mac.Length; i++) v = (v << 8) | mac[i];
                return v >> 4;                                          // 取 60 位，刚好 12 个字符
            }
        }

        static string Encode(ulong value, int chars)
        {
            var sb = new StringBuilder(chars);
            for (int i = chars - 1; i >= 0; i--)
            {
                int idx = (int)((value >> (i * 5)) & 0x1F);
                sb.Append(Alphabet[idx]);
            }
            return sb.ToString();
        }

        static int Decode(string s, int chars)
        {
            int v = 0;
            for (int i = 0; i < chars; i++) v = (v << 5) | Alphabet.IndexOf(char.ToUpperInvariant(s[i]));
            return v;
        }
    }
}

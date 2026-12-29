// ============================================================
// 【域】Core/Update   【锁】新建区，未锁定（v0.74）
// 职责：只管三件事——当前版本号、网盘下载链接、链接是否可用。
// 规矩：不联网、不下载、不碰文件；跳转交给 Application.OpenURL。
// 说明：安卓不允许静默安装，所以更新只能"跳浏览器 → 手动下载 → 覆盖安装"。
//       链接要做成永久分享（夸克文件夹内容更新后，老链接再看就是新文件），
//       这样老版本玩家点同一个链接永远能下到最新包，不用后端接口。
// ============================================================
using System;

namespace Game.Core.Update
{
    public static class UpdateConfig
    {
        /// <summary>
        /// 当前包版本号：**图号.重大.小改**，三位数字。
        /// 第一张图从 1.0.0 起；小迭代末位 +1（1.0.1、1.0.2…）；重大改动第二位 +1 且末位清 0（1.1.0）；
        /// 第二张图从 2.0.0 起。骨架包同一套规则。发版时改这里。
        /// </summary>
        public const string Version = "1.2.6";

        /// <summary>
        /// 夸克网盘「永久有效」分享链接，形如 https://pan.quark.cn/s/xxxxxxxxxxxx
        /// 第一次发版时把链接粘到这里；留空则按钮显示"未配置"，点了不会跳空地址。
        /// </summary>
        public const string DownloadUrl = "https://pan.quark.cn/s/271feced13a7";

        /// <summary>链接填了没。</summary>
        public static bool Ready { get { return UrlOk(DownloadUrl); } }

        /// <summary>只认 http/https 开头的绝对地址，别把半截域名当地址跳出去。</summary>
        public static bool UrlOk(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            if (!url.StartsWith("http://", StringComparison.Ordinal) &&
                !url.StartsWith("https://", StringComparison.Ordinal)) return false;
            int i = url.IndexOf("://", StringComparison.Ordinal) + 3;
            return i < url.Length && url.Length - i >= 4 && url.IndexOf('.', i) > i;
        }

        /// <summary>
        /// 把"图号.重大.小改"折成一个能比大小的整数：a×1000000 + b×1000 + c。
        /// "1.0.0" → 1000000；"1.0.1" → 1000001；"1.1.0" → 1001000；"2.0.0" → 2000000。
        /// 非法（不是三段、有非数字、段值超 999）返回 -1。
        /// </summary>
        public static int VersionNum(string v)
        {
            if (string.IsNullOrEmpty(v)) return -1;

            string[] parts = v.Split('.');
            if (parts.Length != 3) return -1;

            int a, b, c;
            if (!int.TryParse(parts[0], out a)) return -1;
            if (!int.TryParse(parts[1], out b)) return -1;
            if (!int.TryParse(parts[2], out c)) return -1;

            if (a < 0 || a > 999) return -1;
            if (b < 0 || b > 999) return -1;
            if (c < 0 || c > 999) return -1;

            return a * 1000000 + b * 1000 + c;
        }

        /// <summary>格式对不对（给断言和界面用，不做纠正）。</summary>
        public static bool VersionOk(string v)
        {
            return VersionNum(v) >= 0;
        }

        /// <summary>a 比 b 新则 true。</summary>
        public static bool IsNewer(string a, string b)
        {
            int x = VersionNum(a), y = VersionNum(b);
            if (x < 0 || y < 0) return false;
            return x > y;
        }

        /// <summary>存档页那句人话。</summary>
        public static string StatusLine()
        {
            if (!Ready) return "下载链接还没填（UpdateConfig.DownloadUrl）";
            return "当前 " + Version + "，点下面按钮去网盘取最新包";
        }
    }
}

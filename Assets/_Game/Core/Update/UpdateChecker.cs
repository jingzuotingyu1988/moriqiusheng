
// ============================================================
// 【域】Core/Update   【锁】新建区，未锁定（v1.0.1 远端版本检查）
// 职责：去一个公开地址取"最新版本号"这一行字，跟本地比，比出有没有新包。
// 规矩：地址空 = 不联网（默认就是空）；超时 6 秒；任何失败都静默，绝不弹错框挡玩家。
// 说明：为什么不做"下载安装包"——安卓不允许静默装，只能跳浏览器手动装。
//       所以这里只负责"知道有没有新版"，下载还是走 UpdateConfig.DownloadUrl 那个网盘链接。
//       地址怎么填见 BUILD.md 第三节（放一个纯文本，内容就一行 1.0.2）。
// ============================================================
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.Core.Update
{
    public class UpdateChecker : MonoBehaviour
    {
        /// <summary>
        /// 放版本号的公开文本地址，内容就一行，例如 "1.0.2"。
        /// **留空 = 不联网检查**（当前就是空）。填了才发请求。
        /// 必须是纯文本（.txt / raw），不能是网盘分享页（那是网页，取不到）。
        /// </summary>
        public const string VersionUrl = "";

        /// <summary>地址填了没。没填就什么都不做。</summary>
        public static bool Ready
        {
            get { return UpdateConfig.UrlOk(VersionUrl); }
        }

        /// <summary>最近一次查到的远端版本号（没查过 / 失败都是空）。</summary>
        public static string Latest { get; private set; }

        /// <summary>最近一次检查的结论，一行话，给界面显示。</summary>
        public static string Status { get; private set; }

        /// <summary>远端比本地新？</summary>
        public static bool HasNew
        {
            get { return !string.IsNullOrEmpty(Latest) && UpdateConfig.IsNewer(Latest, UpdateConfig.Version); }
        }

        /// <summary>正在查。</summary>
        public static bool Busy { get; private set; }

        static UpdateChecker _host;

        static UpdateChecker Host
        {
            get
            {
                if (_host != null) return _host;
                var go = new GameObject("UpdateChecker");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _host = go.AddComponent<UpdateChecker>();
                return _host;
            }
        }

        /// <summary>
        /// 查一次。done 会在结束时被调（成功失败都调，参数是给玩家看的一句话）。
        /// 地址没填 → 立刻回调"没配检查地址"，不发任何请求。
        /// </summary>
        public static void Check(Action<string> done)
        {
            if (!Ready)
            {
                Status = "没配检查地址，去网盘看最新包";
                if (done != null) done(Status);
                return;
            }
            if (Busy) { if (done != null) done(Status); return; }

            Busy = true;
            Status = "正在检查…";
            Host.StartCoroutine(Host.Run(VersionUrl, done));
        }

        IEnumerator Run(string url, Action<string> done)
        {
            string text = null;

            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 6;
                yield return req.SendWebRequest();

                bool ok = req.result == UnityWebRequest.Result.Success && string.IsNullOrEmpty(req.error);
                if (ok && req.downloadHandler != null) text = req.downloadHandler.text;
            }

            Busy = false;
            Latest = Parse(text);

            if (string.IsNullOrEmpty(Latest))
            {
                // 失败一律静默：玩家还在玩，不该被一个版本号打断
                Status = "没查成（网络或地址问题），晚点再试";
            }
            else if (HasNew)
            {
                Status = "有新版本 " + Latest + "（当前 " + UpdateConfig.Version + "）";
            }
            else
            {
                Status = "已经是最新 " + UpdateConfig.Version;
            }

            if (done != null) done(Status);
        }

        /// <summary>
        /// 把取回来的文本弄成一个合法版本号。取不到 / 不是三段数字 → 返回空。
        /// 容忍前后空白、结尾换行、BOM。
        /// </summary>
        public static string Parse(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw.Trim().Trim('\uFEFF').Trim();
            int nl = s.IndexOfAny(new[] { '\r', '\n' });
            if (nl >= 0) s = s.Substring(0, nl).Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            return UpdateConfig.VersionOk(s) ? s : "";
        }
    }
}

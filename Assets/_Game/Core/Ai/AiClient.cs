// ============================================================
// 【域】Core/Ai   【锁】L1 未锁定
// 职责：跟 OpenAI 兼容的接口说话（DeepSeek / 豆包 / 通义 / 本地 Ollama 都认这个格式）。
// 规矩：只发请求、拿回文字；不许在这里改游戏数据，也不许吞掉错误。
// 注意：Unity 里要用 async/await，调用方必须是 async 方法，且不要在主线程里 .Result 死等。
// ============================================================
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.Core.Ai
{
    [Serializable]
    public class AiChatMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    public class AiChatRequest
    {
        public string model;
        public AiChatMessage[] messages;
        public float temperature = 0.8f;
        public int max_tokens = 600;
    }

    [Serializable]
    public class AiChatChoice
    {
        public AiChatMessage message;
    }

    [Serializable]
    public class AiChatResponse
    {
        public AiChatChoice[] choices;
    }

    public class AiCallResult
    {
        public bool Ok;
        public string Text;    // 模型回复原文
        public string Error;   // 人话错误

        public static AiCallResult Fail(string msg) { return new AiCallResult { Ok = false, Error = msg }; }
        public static AiCallResult Good(string text) { return new AiCallResult { Ok = true, Text = text }; }
    }

    public static class AiClient
    {
        static HttpClient _http;

        static HttpClient Http
        {
            get
            {
                if (_http == null)
                {
                    _http = new HttpClient();
                    _http.Timeout = TimeSpan.FromSeconds(60);
                }
                return _http;
            }
        }

        public static async Task<AiCallResult> ChatAsync(AiSettingsData cfg, string systemPrompt, string userPrompt)
        {
            if (cfg == null) return AiCallResult.Fail("没有接口设置");
            if (string.IsNullOrEmpty(cfg.ApiKey)) return AiCallResult.Fail("还没填 API Key");
            if (string.IsNullOrEmpty(cfg.BaseUrl)) return AiCallResult.Fail("还没填接口地址");
            if (string.IsNullOrEmpty(cfg.Model)) return AiCallResult.Fail("还没填模型名");

            var req = new AiChatRequest
            {
                model = cfg.Model,
                messages = new[]
                {
                    new AiChatMessage { role = "system", content = systemPrompt },
                    new AiChatMessage { role = "user", content = userPrompt }
                }
            };

            string url = BuildUrl(cfg.BaseUrl);
            string body = JsonUtility.ToJson(req);

            try
            {
                using (var msg = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    msg.Content = new StringContent(body, Encoding.UTF8, "application/json");
                    msg.Headers.TryAddWithoutValidation("Authorization", "Bearer " + cfg.ApiKey);

                    using (HttpResponseMessage resp = await Http.SendAsync(msg))
                    {
                        string text = await resp.Content.ReadAsStringAsync();

                        if (!resp.IsSuccessStatusCode)
                            return AiCallResult.Fail("接口返回 " + (int)resp.StatusCode + "：" + Shorten(text, 160));

                        string content = ExtractContent(text);
                        if (string.IsNullOrEmpty(content)) return AiCallResult.Fail("接口通了，但回复是空的");
                        return AiCallResult.Good(content);
                    }
                }
            }
            catch (Exception e)
            {
                return AiCallResult.Fail("连不上：" + e.Message);
            }
        }

        static string BuildUrl(string baseUrl)
        {
            string b = baseUrl.Trim();
            if (b.EndsWith("/chat/completions")) return b;
            if (b.EndsWith("/")) b = b.Substring(0, b.Length - 1);
            return b + "/chat/completions";
        }

        /// 从接口回包里抠出 choices[0].message.content
        static string ExtractContent(string raw)
        {
            try
            {
                AiChatResponse r = JsonUtility.FromJson<AiChatResponse>(raw);
                if (r != null && r.choices != null && r.choices.Length > 0 && r.choices[0].message != null)
                    return r.choices[0].message.content;
            }
            catch (Exception)
            {
                // 回包格式不对，往下走返回空
            }
            return null;
        }

        static string Shorten(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ");
            return s.Length <= max ? s : s.Substring(0, max) + "…";
        }
    }
}

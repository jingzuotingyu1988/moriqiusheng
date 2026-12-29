// ============================================================
// 【域】Core/Ai   【锁】L1 未锁定
// 职责：把模型回的文字变成数据结构。模型爱加 ```json 和解释，这里负责抠干净。
// 规矩：解析失败就明确报错，不许返回半成品。
// ============================================================
using UnityEngine;

namespace Game.Core.Ai
{
    public static class AiJsonParser
    {
        /// 从一段可能带废话的文字里，抠出第一个完整的 JSON 对象
        public static string ExtractObject(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;

            int start = raw.IndexOf('{');
            int end = raw.LastIndexOf('}');
            if (start < 0 || end <= start) return null;

            return raw.Substring(start, end - start + 1);
        }

        public static AiItemDraft ParseDraft(string raw, out string error)
        {
            error = null;
            string json = ExtractObject(raw);
            if (json == null) { error = "AI 没给 JSON（可能答成了聊天）"; return null; }

            try
            {
                AiItemDraft d = JsonUtility.FromJson<AiItemDraft>(json);
                if (d == null) { error = "JSON 读出来是空的"; return null; }
                return d;
            }
            catch (System.Exception e)
            {
                error = "JSON 格式坏了：" + e.Message;
                return null;
            }
        }
    }
}

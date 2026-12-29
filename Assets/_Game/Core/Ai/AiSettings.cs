// ============================================================
// 【域】Core/Ai   【锁】L1 未锁定
// 职责：AI 接口设置。存在 PlayerPrefs，不进存档文件（避免分享存档泄露 Key）。
// 规矩：这里只存"怎么连"，不存任何业务数据。
// ============================================================
using UnityEngine;

namespace Game.Core.Ai
{
    [System.Serializable]
    public class AiSettingsData
    {
        public string BaseUrl = "";
        public string Model = "";
        public string ApiKey = "";
    }

    public static class AiSettings
    {
        const string KUrl = "ai_base_url";
        const string KModel = "ai_model";
        const string KKey = "ai_api_key";

        public static AiSettingsData Load()
        {
            return new AiSettingsData
            {
                BaseUrl = PlayerPrefs.GetString(KUrl, "https://api.deepseek.com/v1"),
                Model = PlayerPrefs.GetString(KModel, "deepseek-chat"),
                ApiKey = PlayerPrefs.GetString(KKey, "")
            };
        }

        public static void Save(AiSettingsData d)
        {
            if (d == null) return;
            PlayerPrefs.SetString(KUrl, d.BaseUrl ?? "");
            PlayerPrefs.SetString(KModel, d.Model ?? "");
            PlayerPrefs.SetString(KKey, d.ApiKey ?? "");
            PlayerPrefs.Save();
        }
    }
}

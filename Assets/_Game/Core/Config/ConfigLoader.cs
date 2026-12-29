// ============================================================
// 【域】Core/Config   【锁】L1 未锁定
// 职责：从 Resources/Configs/*.json 读表。读不到返回空表并报错，不许崩。
// ============================================================
using UnityEngine;

namespace Game.Core.Config
{
    public static class ConfigLoader
    {
        public static T Load<T>(string fileName) where T : new()
        {
            TextAsset asset = Resources.Load<TextAsset>("Configs/" + fileName);
            if (asset == null)
            {
                Debug.LogError("[Config] 找不到 Resources/Configs/" + fileName + ".json");
                return new T();
            }

            try
            {
                T data = JsonUtility.FromJson<T>(asset.text);
                return data != null ? data : new T();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Config] 解析失败 " + fileName + "：" + e.Message);
                return new T();
            }
        }
    }
}

// ============================================================
// 【域】Editor   【锁】新建区，未锁定（v0.72 激活码发行工具）
// 职责：在 Unity 编辑器里批量生成激活码，自己卖卡用。只在编辑器里存在，打包不进 APK。
// 规矩：只调 LicenseCode.Make，不写任何游戏数据。
// 用法：菜单「末日重生 / 激活码发行」→ 填起始序号、设备数、月数 → 生成 → 复制。
// ============================================================
#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;
using Game.Core.Licensing;

namespace Game.EditorTools
{
    public class LicenseToolWindow : EditorWindow
    {
        int _from = 1;
        int _count = 20;
        int _devices = 2;
        int _months = 12;
        string _out = "";

        [MenuItem("末日重生/激活码发行")]
        public static void Open()
        {
            var w = GetWindow<LicenseToolWindow>("激活码发行");
            w.minSize = new Vector2(520f, 420f);
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "离线激活码：前 4 位是设备数/月数/序号，后 12 位是签名。\n" +
                "一码默认绑 2 台（手机 + 平板）。改一位就失效，手打歪了会提示「不对」。\n" +
                "注意：密钥在包里，这套只能挡手打乱码，挡不住反编译——真要防破解得接服务器。",
                MessageType.Info);

            _from = EditorGUILayout.IntField("起始序号", _from);
            _count = EditorGUILayout.IntField("生成数量", _count);
            _devices = EditorGUILayout.IntSlider("可绑设备数", _devices, 1, 4);
            _months = EditorGUILayout.IntSlider("有效月数（0 = 永久）", _months, 0, 15);

            if (GUILayout.Button("生成", GUILayout.Height(30f)))
            {
                var sb = new StringBuilder();
                for (int i = 0; i < _count; i++)
                {
                    int serial = _from + i;
                    sb.Append(serial).Append('\t').Append(LicenseCode.Make(serial, _devices, _months)).Append('\n');
                }
                _out = sb.ToString();
            }

            if (!string.IsNullOrEmpty(_out))
            {
                EditorGUILayout.LabelField("序号 → 激活码（可直接复制到表格）");
                var style = new GUIStyle(EditorStyles.textArea) { wordWrap = false };
                _out = EditorGUILayout.TextArea(_out, style, GUILayout.Height(220f));

                if (GUILayout.Button("整段复制"))
                {
                    EditorGUIUtility.systemCopyBuffer = _out;
                    Debug.Log("[License] 已复制 " + _count + " 个码");
                }
            }
        }
    }
}
#endif

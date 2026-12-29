// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：存档页——把当前档导出一份到 exports 文件夹，或者把 exports 里的档导入回来。
//       手机上换设备（手机↔平板）就靠这个：导出 → 用微信/数据线拷过去 → 导入。
// 规矩：只调 SaveSystem 的导出/导入，不碰任何玩法数据。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;

namespace Game.UI
{
    public static class SaveTransferView
    {
        public static Vector2 Scroll;
        static string _msg = "";
        static List<string> _files = new List<string>();

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            if (_files.Count == 0) _files = b.Save.ListExports();

            UiTheme.Label(new Rect(area.x + 14f, area.y + 10f, area.width - 28f, 22f), "存档转移", 15, UiTheme.Accent);
            UiTheme.Label(new Rect(area.x + 14f, area.y + 34f, area.width - 28f, 18f),
                "当前槽：" + b.CurrentSaveSlot + "　第 " + b.Clock.Day + " 天　导出目录：" + b.Save.ExportDir, 11, UiTheme.Dim);

            // 导出
            if (UiTheme.Button(new Rect(area.x + 14f, area.y + 60f, 150f, 34f), "导出当前存档", new Color(0.20f, 0.30f, 0.24f)))
            {
                string path = b.ExportSaveNow();
                _msg = string.IsNullOrEmpty(path) ? "导出失败（还没有存档？）" : "已导出：" + path;
                _files = b.Save.ListExports();
            }
            if (UiTheme.Button(new Rect(area.x + 174f, area.y + 60f, 110f, 34f), "刷新列表", new Color(0.22f, 0.22f, 0.26f)))
            {
                _files = b.Save.ListExports();
                _msg = "列表已刷新：" + _files.Count + " 个文件";
            }

            if (!string.IsNullOrEmpty(_msg))
                UiTheme.Label(new Rect(area.x + 14f, area.y + 100f, area.width - 28f, 34f), _msg, 11, UiTheme.Accent);

            // 文件列表
            Rect list = new Rect(area.x + 14f, area.y + 140f, area.width - 28f, area.height - 154f);
            UiTheme.Fill(list, new Color(0.09f, 0.10f, 0.11f, 1f));
            UiTheme.Frame(list, UiTheme.Line);

            if (_files.Count == 0)
            {
                UiTheme.Label(new Rect(list.x + 12f, list.y + 12f, list.width - 24f, 20f),
                    "还没有导出过。点上面「导出当前存档」就生成一个。", 12, UiTheme.Dim);
                return;
            }

            float rowH = 34f;
            Rect view = new Rect(list.x + 6f, list.y + 6f, list.width - 12f, list.height - 12f);
            Scroll = GUI.BeginScrollView(view, Scroll, new Rect(0f, 0f, view.width - 20f, _files.Count * rowH + 4f));
            for (int i = 0; i < _files.Count; i++)
            {
                Rect row = new Rect(0f, i * rowH, view.width - 24f, rowH - 4f);
                UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.14f, 1f));
                UiTheme.Label(new Rect(row.x + 8f, row.y + 6f, row.width - 110f, 20f), _files[i], 11, UiTheme.Text);
                if (UiTheme.Button(new Rect(row.xMax - 92f, row.y + 2f, 86f, 26f), "导入这个", new Color(0.26f, 0.22f, 0.18f)))
                {
                    _msg = b.ImportSaveNow(_files[i]);
                }
            }
            GUI.EndScrollView();
        }
    }
}

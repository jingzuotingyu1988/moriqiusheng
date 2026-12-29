// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.72 UGUI 存档页 / v0.73 改整页竖滚）
// 职责：三个存档槽（存/读）+ 云存档码（复制/粘贴）+ 激活状态（名额/解绑）。
// 规矩：只调 b.SaveGame/LoadGame/ExportSaveCode/ImportSaveCode 和 LicenseStore，不碰文件。
// 说明：手机上不走输入框，走"先复制、再点按钮"，省得为手机输入法折腾；
//       内容比一屏长，整页竖着滑（槽 → 码 → 激活），别让激活区被挤出屏幕。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Licensing;
using Game.Core.Update;
using Game.UI.Ugui;

namespace Game.UI
{
    public class SavePage : MobilePage
    {
        const float HeadH = 88f;
        const float SlotH = 216f;
        const float CodeH = 320f;
        const float LicH = 280f;
        const float AboutH = 316f;
        const float SetH = 64f;    // v0.78：玩法设置搬去设置弹层，这里只留一行指路

        string _msg = "";

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.CurrentSaveSlot).Append('|').Append(_msg).Append('|');
            for (int i = 1; i <= 3; i++) sb.Append(_b.SlotHasData(i) ? '1' : '0').Append(_b.SlotSummary(i)).Append(',');
            sb.Append('|').Append(LicenseStore.Data.Code).Append('|')
              .Append(LicenseStore.DevicesUsed).Append('|').Append(LicenseStore.StatusText)
              .Append('|').Append(UpdateConfig.Version).Append(UpdateConfig.Ready ? '1' : '0')
              .Append('|').Append(_b.DayMinutes).Append('|').Append(_b.AutoSaveOn ? '1' : '0');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var t = Txt(bar.transform, "存档与激活", 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 10f, W * 0.4f, 44f);

            var now = Txt(bar.transform, "当前槽 " + _b.CurrentSaveSlot + "　第 " + _b.Clock.Day + " 天", 24, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.At(now.rectTransform, W * 0.4f, 10f, W * 0.6f - 30f, 44f);

            var frame = UiKit.Box(_body, "Frame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, 12f, HeadH, W - 24f, H - HeadH - 12f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 8f, W - 44f, H - HeadH - 28f);

            for (int i = 1; i <= 3; i++) DrawSlot(content, i);
            DrawSettings(content);
            DrawCode(content);
            DrawLicense(content);
            DrawAbout(content);
        }

        /// v0.78：玩法设置搬去右上角「设」弹层，这里只留一行指路，别留两个入口
        void DrawSettings(RectTransform parent)
        {
            var box = UiKit.Box(parent, "SetBox", new Color(0.10f, 0.11f, 0.13f, 1f));
            var le = box.gameObject.AddComponent<LayoutElement>();
            le.minHeight = SetH; le.preferredHeight = SetH;

            var t = Txt(box.transform, "一天多长、音量、摇杆大小 → 点主界面右上角的「设」", 22, UiTheme.Dim);
            UiKit.At(t.rectTransform, 18f, 8f, W - 80f, 48f);
        }

        void DrawSlot(RectTransform parent, int slot)
        {
            bool has = _b.SlotHasData(slot);
            bool cur = _b.CurrentSaveSlot == slot;

            var row = UiKit.Box(parent, "Slot" + slot, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = SlotH; le.preferredHeight = SlotH;

            float w = W - 44f;

            var n = Txt(row.transform, "存档槽 " + slot + (cur ? "　● 正在玩" : ""), 26, cur ? UiTheme.Accent : UiTheme.Text);
            UiKit.At(n.rectTransform, 18f, 12f, w * 0.5f, 40f);

            var s = Txt(row.transform, has ? _b.SlotSummary(slot) : "空格子", 22,
                has ? UiTheme.Dim : new Color(0.5f, 0.5f, 0.55f, 1f));
            UiKit.At(s.rectTransform, 18f, 56f, w - 380f, 130f);

            int sl = slot;
            var save = Btn(row.transform, "存到这里", new Color(0.22f, 0.32f, 0.40f, 1f), delegate
            {
                _b.SaveGame(sl);
                _msg = "已存进槽 " + sl;
                MarkDirty();
            }, 24);
            UiKit.At(save.GetComponent<RectTransform>(), w - 348f, 12f, 330f, 120f);

            var load = Btn(row.transform, has ? "读这个档" : "空的", has ? new Color(0.24f, 0.34f, 0.28f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (!_b.SlotHasData(sl)) { _msg = "槽 " + sl + " 是空的"; MarkDirty(); return; }
                    _b.LoadGame(sl);
                    _msg = "已读槽 " + sl;
                    MarkDirty();
                }, 24);
            UiKit.At(load.GetComponent<RectTransform>(), w - 348f, 140f, 330f, 64f);
        }

        void DrawCode(RectTransform parent)
        {
            var box = UiKit.Box(parent, "CodeBox", new Color(0.10f, 0.11f, 0.13f, 1f));
            var le = box.gameObject.AddComponent<LayoutElement>();
            le.minHeight = CodeH; le.preferredHeight = CodeH;

            float w = W - 44f;

            var t = Txt(box.transform, "云存档码（换手机 / 平板就靠它）", 26, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 10f, w - 40f, 40f);

            var tip = Txt(box.transform,
                "点「复制存档码」→ 粘到微信/网盘发给自己 → 新设备上复制好那段 → 点「粘贴并导入」。"
                + "码里就是当前进度，别人拿到也能读，别乱发。", 20, UiTheme.Dim);
            UiKit.At(tip.rectTransform, 18f, 52f, w - 40f, 84f);

            var copy = Btn(box.transform, "复制存档码", new Color(0.22f, 0.32f, 0.44f, 1f), delegate
            {
                string code = _b.ExportSaveCode();
                if (string.IsNullOrEmpty(code)) { _msg = "导出失败：还没存档？"; MarkDirty(); return; }
                GUIUtility.systemCopyBuffer = code;
                _msg = "已复制到剪贴板（" + Game.Core.Save.SaveCode.SizeText(code) + "）";
                MarkDirty();
            }, 24);
            UiKit.At(copy.GetComponent<RectTransform>(), 18f, 142f, 340f, 120f);

            var paste = Btn(box.transform, "粘贴并导入", new Color(0.34f, 0.28f, 0.20f, 1f), delegate
            {
                string code = GUIUtility.systemCopyBuffer;
                if (string.IsNullOrEmpty(code)) { _msg = "剪贴板是空的：先复制好存档码"; MarkDirty(); return; }
                _msg = _b.ImportSaveCode(code);
                MarkDirty();
            }, 24);
            UiKit.At(paste.GetComponent<RectTransform>(), 374f, 142f, 340f, 120f);

            if (!string.IsNullOrEmpty(_msg))
            {
                var m = Txt(box.transform, _msg, 22, UiTheme.Good);
                UiKit.At(m.rectTransform, 18f, 272f, w - 40f, 40f);
            }
        }

        void DrawLicense(RectTransform parent)
        {
            var box = UiKit.Box(parent, "LicenseBox", new Color(0.10f, 0.11f, 0.13f, 1f));
            var le = box.gameObject.AddComponent<LayoutElement>();
            le.minHeight = LicH; le.preferredHeight = LicH;

            float w = W - 44f;

            var t = Txt(box.transform, "激活", 26, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 8f, 120f, 40f);

            bool ok = LicenseStore.ActivatedOnThisDevice;
            var st = Txt(box.transform, LicenseStore.StatusText, 24, ok ? UiTheme.Good : UiTheme.Bad);
            UiKit.At(st.rectTransform, 130f, 8f, w - 160f, 40f);

            var dev = Txt(box.transform, "本机 " + DeviceId.Pretty(DeviceId.Current) + "　名额 "
                + LicenseStore.DevicesUsed + " / " + LicenseStore.DevicesAllowed, 22, UiTheme.Dim);
            UiKit.At(dev.rectTransform, 18f, 52f, w - 40f, 36f);

            var tip = Txt(box.transform, "买到的码先复制好，再点这里激活（一码可绑 2 台：手机 + 平板）", 20, UiTheme.Dim);
            UiKit.At(tip.rectTransform, 18f, 88f, w - 40f, 34f);

            var act = Btn(box.transform, "用剪贴板里的码激活", new Color(0.22f, 0.34f, 0.28f, 1f), delegate
            {
                string code = GUIUtility.systemCopyBuffer;
                if (string.IsNullOrEmpty(code)) { _msg = "剪贴板是空的：先把激活码复制好"; MarkDirty(); return; }
                _msg = LicenseStore.Activate(code);
                MarkDirty();
            }, 24);
            UiKit.At(act.GetComponent<RectTransform>(), 18f, 132f, 400f, 120f);

            if (ok)
            {
                var un = Btn(box.transform, "本机解绑", new Color(0.34f, 0.22f, 0.22f, 1f), delegate
                {
                    _msg = LicenseStore.UnbindThis();
                    MarkDirty();
                }, 24);
                UiKit.At(un.GetComponent<RectTransform>(), 434f, 132f, 300f, 120f);
            }
        }

        void DrawAbout(RectTransform parent)
        {
            var box = UiKit.Box(parent, "AboutBox", new Color(0.10f, 0.11f, 0.13f, 1f));
            var le = box.gameObject.AddComponent<LayoutElement>();
            le.minHeight = AboutH; le.preferredHeight = AboutH;

            float w = W - 44f;

            var t = Txt(box.transform, "版本与下载", 26, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 8f, 220f, 40f);

            var v = Txt(box.transform, "v" + UpdateConfig.Version, 24, UiTheme.Dim);
            UiKit.At(v.rectTransform, 210f, 8f, 200f, 40f);

            var st = Txt(box.transform, UpdateConfig.StatusLine(), 22, UpdateConfig.Ready ? UiTheme.Good : UiTheme.Dim);
            UiKit.At(st.rectTransform, 18f, 52f, w - 40f, 36f);

            var tip = Txt(box.transform,
                "更新走网盘：点按钮跳浏览器 → 下载 APK → 覆盖安装，存档不丢。"
                + "手机要允许「安装未知来源应用」。微信里收到链接，让对方复制到浏览器再打开。", 20, UiTheme.Dim);
            UiKit.At(tip.rectTransform, 18f, 92f, w - 40f, 78f);

            var go = Btn(box.transform, "去网盘下载最新包",
                UpdateConfig.Ready ? new Color(0.22f, 0.32f, 0.44f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (!UpdateConfig.Ready) { _msg = "下载链接还没填：先在 UpdateConfig.DownloadUrl 粘上网盘链接"; MarkDirty(); return; }
                    Application.OpenURL(UpdateConfig.DownloadUrl);
                    _msg = "已跳到浏览器，去网盘下最新包";
                    MarkDirty();
                }, 24);
            UiKit.At(go.GetComponent<RectTransform>(), 18f, 178f, 420f, 120f);

            var cp = Btn(box.transform, "复制下载链接",
                UpdateConfig.Ready ? new Color(0.34f, 0.28f, 0.20f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (!UpdateConfig.Ready) { _msg = "下载链接还没填"; MarkDirty(); return; }
                    GUIUtility.systemCopyBuffer = UpdateConfig.DownloadUrl;
                    _msg = "下载链接已复制，可以发到微信（让对方用浏览器打开）";
                    MarkDirty();
                }, 24);
            UiKit.At(cp.GetComponent<RectTransform>(), 454f, 178f, 380f, 120f);
        }
    }
}

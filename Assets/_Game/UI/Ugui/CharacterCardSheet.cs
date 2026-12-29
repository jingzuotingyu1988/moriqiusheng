// ============================================================
// 【域】UI   【锁】新建区，未锁定（v1.2.0 B3 人物卡）
// 职责：点场景里的居民弹出来的人物卡——头像 / 名字 / 岗位 / 等级 / 状态 / 天赋 / 技能。
// 规矩：只读 GameBootstrap 的数据，不改任何东西；不占页签，做成盖在面板上的弹层。
// 说明：层级 160，比设置弹层(150)高，比开场(200)/激活(210)低；点空白或「关闭」收起。
//       居民没有专属照片，头像用「岗位色块 + 居民名」的名字头像；不动数据。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Data.Runtime;
using Game.UI.Ugui;

namespace Game.UI
{
    public class CharacterCardSheet : MonoBehaviour
    {
        public static CharacterCardSheet I;
        public static bool Open;

        const float CardW = 1120f;
        const float CardH = 780f;

        Canvas _canvas;
        RectTransform _layer;
        RectTransform _body;
        string _current = "";

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            Open = false;
            if (I == this) I = null;
        }

        /// <summary>弹一名居民的人物卡（没这个人就不弹）。</summary>
        public static void Show(string residentName)
        {
            if (string.IsNullOrEmpty(residentName)) return;
            if (I == null)
            {
                var root = GameBootstrap.I;
                if (root == null) return;
                I = root.gameObject.AddComponent<CharacterCardSheet>();
            }
            I.OpenFor(residentName);
        }

        public static void Hide()
        {
            Open = false;
            if (I != null && I._layer != null) I._layer.gameObject.SetActive(false);
        }

        void OpenFor(string residentName)
        {
            var b = GameBootstrap.I;
            if (b == null || b.Base == null) return;
            if (StartPage.Open) return;   // 还没进游戏，别弹

            var r = Find(b.Base.Residents, residentName);
            if (r == null) return;

            UiKit.Ensure();
            if (_layer == null) Build();

            _current = residentName;
            Open = true;
            _layer.gameObject.SetActive(true);
            Redraw(r);
        }

        void Update()
        {
            if (!Open) return;
            var b = GameBootstrap.I;
            if (b == null || b.Base == null) { Hide(); return; }
            if (Find(b.Base.Residents, _current) == null) Hide();   // 人走了就收起来
        }

        void Build()
        {
            var go = new GameObject("CharacterCardLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 160;
            go.AddComponent<GraphicRaycaster>();

            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            // 压黑底：挡底下一切点击
            var dim = UiKit.Box(_layer, "Dim", new Color(0f, 0f, 0f, 0.72f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            // 点空白收起：独立一层，放在卡片下面，卡片自身挡掉点击，不会误关
            var backRt = UiKit.Node("Back", _layer);
            UiKit.Stretch(backRt);
            var backImg = backRt.gameObject.AddComponent<Image>();
            backImg.color = new Color(0f, 0f, 0f, 0f);
            backImg.raycastTarget = true;
            var backBtn = backRt.gameObject.AddComponent<Button>();
            backBtn.targetGraphic = backImg;
            backBtn.onClick.AddListener(delegate { Hide(); });

            var card = UiKit.Box(_layer, "Card", new Color(0.10f, 0.11f, 0.13f, 1f));
            card.raycastTarget = true;
            var crt = card.rectTransform;
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(CardW, CardH);
            crt.anchoredPosition = Vector2.zero;
            UiKit.Border(crt, UiTheme.Line, 2f);

            _body = UiKit.Node("Body", card.transform);
            UiKit.At(_body, 0f, 0f, CardW, CardH);

            _layer.gameObject.SetActive(false);
        }

        void Redraw(Resident r)
        {
            for (int i = _body.childCount - 1; i >= 0; i--)
                Object.Destroy(_body.GetChild(i).gameObject);

            var b = GameBootstrap.I;
            if (b == null || r == null) return;

            // ---- 顶栏 ----
            Make("Caption", "人物卡", 26, UiTheme.Accent, TextAnchor.MiddleLeft, 48f, 34f, 300f, 44f);
            Make("Hint", "点空白处或「关闭」收起", 20, UiTheme.Dim, TextAnchor.MiddleRight, 640f, 34f, 432f, 44f);

            // ---- 头像（岗位色块 + 居民名） ----
            var avatar = UiKit.Box(_body, "Avatar", AvatarColor(r.Name));
            avatar.raycastTarget = true;
            UiKit.At(avatar.rectTransform, 48f, 116f, 200f, 200f);
            UiKit.Border(avatar.rectTransform, UiTheme.Line, 2f);

            var initial = UiKit.Label(avatar.transform, "Initial", r.Name ?? "", r.Name != null && r.Name.Length >= 4 ? 40 : 52,
                UiTheme.Text, TextAnchor.MiddleCenter);
            initial.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Stretch(initial.rectTransform);

            // ---- 名字 / 岗位 / 等级 ----
            string nameText = (string.IsNullOrEmpty(r.Name) ? "无名" : r.Name) + (r.IsMayor ? "　【区长】" : "");
            Make("Name", nameText, 46, r.IsMayor ? UiTheme.Good : UiTheme.Text, TextAnchor.MiddleLeft, 288f, 102f, 780f, 68f);

            var job = b.Colony != null ? b.Colony.JobDef(r.Job) : null;
            string jobName = job != null && !string.IsNullOrEmpty(job.Name) ? job.Name : (r.Job ?? "");
            Make("Job", "岗位　" + jobName, 30, UiTheme.Text, TextAnchor.MiddleLeft, 288f, 180f, 780f, 46f);

            string levelText = "等级　Lv" + r.Level;
            if (b.Growth != null)
            {
                if (r.Level >= b.Growth.MaxLevel) levelText += "（满级）";
                else levelText += "　经验 " + r.Exp + " / " + b.Growth.ExpNeed(r.Level);
            }
            Make("Level", levelText, 27, UiTheme.Accent, TextAnchor.MiddleLeft, 288f, 236f, 780f, 44f);

            var div = UiKit.Box(_body, "Divider", UiTheme.Line);
            div.raycastTarget = false;
            UiKit.At(div.rectTransform, 48f, 342f, 1024f, 2f);

            // ---- 状态（人心 / 疲劳 / 放假） ----
            float morale = r.Morale < 0f
                ? (b.Morale != null ? b.Morale.Start : 70f)
                : r.Morale;
            float fat = r.Fatigue < 0f ? 0f : r.Fatigue;
            string state;
            Color stateColor;
            if (r.RestDays > 0) { state = "放假中（还 " + r.RestDays + " 天）"; stateColor = UiTheme.Accent; }
            else if (fat >= 90f || morale < 30f) { state = fat >= 90f ? "精疲力竭" : "心凉了"; stateColor = UiTheme.Bad; }
            else if (fat >= 60f) { state = "疲劳"; stateColor = UiTheme.Text; }
            else { state = "正常"; stateColor = UiTheme.Good; }

            string statusText = state + "　人心 " + morale.ToString("0") + "/100　疲劳 " + fat.ToString("0") + "/100";
            Row(372f, "状态", statusText, stateColor);

            // ---- 天赋 / 技能 ----
            string traitName = b.TraitName(r);
            if (string.IsNullOrEmpty(traitName)) traitName = "无天赋";
            Row(454f, "天赋", traitName, traitName == "无天赋" ? UiTheme.Dim : UiTheme.Text);

            string skillText = b.LearnedText(r);
            if (string.IsNullOrEmpty(skillText)) skillText = "没学技能";
            Row(536f, "技能", skillText, r.Learned.Count > 0 ? UiTheme.Good : UiTheme.Dim);

            // ---- 关闭 ----
            var close = UiKit.Btn(_body, "Close", "关 闭", new Color(0.22f, 0.28f, 0.34f, 1f), UiTheme.Text, 30,
                delegate { Hide(); });
            UiKit.At(close.GetComponent<RectTransform>(), 770f, 650f, 300f, 104f);
        }

        Text Make(string name, string text, int size, Color color, TextAnchor anchor, float x, float y, float w, float h)
        {
            var t = UiKit.Label(_body, name, text, size, color, anchor);
            UiKit.At(t.rectTransform, x, y, w, h);
            return t;
        }

        void Row(float y, string label, string value, Color valueColor)
        {
            Make("L_" + label, label, 25, UiTheme.Dim, TextAnchor.MiddleLeft, 48f, y, 130f, 62f);
            Make("V_" + label, value, 28, valueColor, TextAnchor.MiddleLeft, 184f, y, 888f, 62f);
        }

        static Color AvatarColor(string name)
        {
            int hash = 0;
            if (!string.IsNullOrEmpty(name))
                for (int i = 0; i < name.Length; i++)
                    hash = (hash * 31 + name[i]) & 0x7fffffff;
            Color c = Game.View.Art.Palette.UiTab(hash % 15);
            return Color.Lerp(c, new Color(0.10f, 0.11f, 0.13f, 1f), 0.55f);
        }

        static Resident Find(System.Collections.Generic.List<Resident> list, string name)
        {
            if (list == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r != null && r.Name == name) return r;
            }
            return null;
        }
    }
}
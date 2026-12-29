// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：按键说明（F1）。新玩家进来不知道按哪个键搜刮、哪个键打——这一页就干这个。
// 规矩：只读，不改任何数据；键位必须跟 InputReader 对得上（改键先改那边，再改这里）。
// ============================================================
using UnityEngine;

namespace Game.UI
{
    public static class HelpView
    {
        static readonly string[,] Rows =
        {
            { "W A S D", "前后左右走" },
            { "Shift（按住）", "跑（掉体力；腿断了跑不起来、也走不快）" },
            { "E", "交互：楼门口进楼、楼里翻柜子 / 开关门 / 楼梯上下层 / 出口回野外、捡地上的包" },
            { "F 或 鼠标左键", "打（近战，手里拿着什么用什么）" },
            { "Tab", "开/关背包与面板（14 个页签都在里面）" },
            { "Esc", "关面板 / 取消" },
            { "T", "手电开关（电池要搜刮，电会耗）" },
            { "R", "换一节电池（背包里要有电池）" },
            { "V", "上车 / 下车（开车跑得快，每公里烧油、记在车的里程上）" },
            { "F1", "这一页" },
        };

        public static void Draw(Rect area)
        {
            UiTheme.Fill(area, new Color(0.07f, 0.08f, 0.10f, 0.99f));
            UiTheme.Frame(area, UiTheme.Accent);

            UiTheme.Label(new Rect(area.x + 24f, area.y + 16f, area.width - 48f, 30f),
                "怎么玩（F1 再按一次关掉）", 20, UiTheme.Accent);

            float y = area.y + 62f;
            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                UiTheme.Label(new Rect(area.x + 24f, y, 190f, 22f), Rows[i, 0], 14, UiTheme.Text);
                UiTheme.Label(new Rect(area.x + 220f, y, area.width - 260f, 22f), Rows[i, 1], 13, UiTheme.Dim);
                y += 28f;
            }

            y += 10f;
            UiTheme.Label(new Rect(area.x + 24f, y, area.width - 48f, 20f), "活下来的顺序（照着做不容易死）", 15, UiTheme.Good);
            y += 26f;
            string[] steps =
            {
                "1. 先喝水、生火：集水器出水，灶台烧柴做饭，别硬扛口渴和冷。",
                "2. 把据点围起来、放个储物箱：东西有地方放，晚上怪少往家里闯。",
                "3. 找个人搭伙：有人就有岗位产出，但要发工资、要吃饭，人心掉了会走。",
                "4. 背包升级 + 手推车：一次多背几公斤，跑一趟不白跑。",
                "5. 攒料造皮卡、开修车铺：远点（20 公里以上）靠腿去不了，车会磨、要保养。",
                "6. 想跑路：清单页看撤离八项，缺什么、还差几天、值不值得，都写在上面。",
            };
            for (int i = 0; i < steps.Length; i++)
            {
                UiTheme.Label(new Rect(area.x + 24f, y, area.width - 48f, 20f), steps[i], 12, UiTheme.Text);
                y += 24f;
            }
        }
    }
}

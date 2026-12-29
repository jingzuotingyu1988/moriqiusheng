// ============================================================
// 【域】Companion   【锁】L1 未锁定
// 职责：三个默认实现。全是占位，能跑通流程即可。
// 规矩：接真模型时，新建 LocalMouth / ApiMouth 实现 IMouth，
//       在 GameBootstrap 里换一行即可，禁止改 CompanionAgent。
// ============================================================
using UnityEngine;

namespace Game.Companion
{
    /// 最笨的决策：夜里待着，你饿了我跟着，其他时候干活。
    public class SimpleBrain : IBrain
    {
        public CompanionIntent Decide(CompanionContext ctx)
        {
            if (ctx.IsNight) return CompanionIntent.Idle;
            if (ctx.PlayerHunger < 30f || ctx.PlayerThirst < 30f) return CompanionIntent.Follow;
            if (ctx.BagNearlyFull) return CompanionIntent.Follow;
            return CompanionIntent.Work;
        }
    }

    /// 固定台词库。以后换成模型，这个类原封不动留着当兜底。
    public class FakeMouth : IMouth
    {
        readonly System.Collections.Generic.Dictionary<string, string[]> _lines =
            new System.Collections.Generic.Dictionary<string, string[]>
            {
                { "greet",  new[] { "回来了？锅里有热水。", "今天外面风声不对，早点回来。" } },
                { "night",  new[] { "天黑了，把门顶住。", "灯油省着点用。" } },
                { "hungry", new[] { "你脸都白了，先吃口东西。", "仓库里还有两罐，别硬撑。" } },
                { "bagfull",new[] { "背不动了吧？我帮你分点。", "该回去了，装不下了。" } },
                { "idle",   new[] { "……", "我在这儿守着。" } },
                { "work",   new[] { "我去把水滤一遍。", "今天这堆铁片能拆出点东西。" } },
                { "thanks", new[] { "嗯。", "记着呢。" } }
            };

        readonly System.Collections.Generic.Dictionary<string, int> _cursor =
            new System.Collections.Generic.Dictionary<string, int>();

        public string Say(string topic)
        {
            if (string.IsNullOrEmpty(topic) || !_lines.TryGetValue(topic, out var arr) || arr == null || arr.Length == 0)
                return "……";

            int i = _cursor.TryGetValue(topic, out int c) ? c : 0;
            _cursor[topic] = (i + 1) % arr.Length;
            return arr[i % arr.Length];
        }
    }

    /// 占位身体：不走路，只记状态 + 打日志。接真角色时换成会寻路的实现。
    public class BasicBody : IBody
    {
        public CompanionIntent Current { get; private set; }

        public void Execute(CompanionIntent intent)
        {
            if (Current == intent) return;
            Current = intent;
            Debug.Log("[同伴] 切换行为 -> " + intent);
        }
    }
}

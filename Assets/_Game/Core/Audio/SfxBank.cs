// ============================================================
// 【域】Core/Audio   【锁】新建区，未锁定（v0.79）
// 职责：十个声音的配方表：什么波形、多高、多长、怎么衰减。
// 规矩：参数只写在这里；改手感改这张表，别去改合成算法。
// 说明：噪声用固定种子，所以同一个音每次算出来一模一样（可断言、可复现）。
// ============================================================
namespace Game.Core.Audio
{
    public static class SfxBank
    {
        public const int SampleRate = 44100;

        public static SfxParam Of(SfxId id)
        {
            switch (id)
            {
                // 短促的"嗒"
                case SfxId.Button:
                    return new SfxParam(WaveKind.Square, 1200f, 0f, 0.05f, 0.002f, 0.018f, 0.0f, 0.22f);

                // 捡到：往上跳两个音（用一个上滑代替，省一个 clip）
                case SfxId.Pickup:
                    return new SfxParam(WaveKind.Sine, 880f, 1320f, 0.12f, 0.005f, 0.05f, 0.0f, 0.30f);

                // 盖好：低频"咚"，带一点木头的噪
                case SfxId.Build:
                    return new SfxParam(WaveKind.Sine, 120f, 78f, 0.26f, 0.004f, 0.10f, 0.18f, 0.55f);

                // 砍树：一大团噪声，砍下去的闷响
                case SfxId.Chop:
                    return new SfxParam(WaveKind.Noise, 200f, 0f, 0.18f, 0.002f, 0.045f, 0.88f, 0.45f);

                // 开枪：高频噪声砸下来 + 快速衰减
                case SfxId.Gun:
                    return new SfxParam(WaveKind.Noise, 900f, 90f, 0.22f, 0.001f, 0.055f, 0.95f, 0.70f);

                // 受伤：锯齿下滑，闷
                case SfxId.Hurt:
                    return new SfxParam(WaveKind.Saw, 320f, 120f, 0.30f, 0.005f, 0.09f, 0.20f, 0.50f);

                // 开门：噪声往上扫，像门轴
                case SfxId.Door:
                    return new SfxParam(WaveKind.Noise, 300f, 900f, 0.35f, 0.010f, 0.14f, 0.72f, 0.32f);

                // 夜里出兵：低沉的嗡，慢慢起来
                case SfxId.Spawn:
                    return new SfxParam(WaveKind.Sine, 62f, 40f, 1.20f, 0.28f, 0.55f, 0.28f, 0.45f);

                // 饿了：肚子叫
                case SfxId.Hunger:
                    return new SfxParam(WaveKind.Sine, 180f, 138f, 0.34f, 0.045f, 0.14f, 0.10f, 0.30f);

                // 死亡：长下滑
                case SfxId.Death:
                    return new SfxParam(WaveKind.Saw, 400f, 60f, 1.00f, 0.010f, 0.42f, 0.15f, 0.55f);

                default:
                    return new SfxParam(WaveKind.Sine, 440f, 0f, 0.10f, 0.005f, 0.05f, 0.0f, 0.3f);
            }
        }

        public static int Count
        {
            get { return System.Enum.GetValues(typeof(SfxId)).Length; }
        }
    }
}

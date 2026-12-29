// ============================================================
// 【域】Core/Audio   【锁】新建区，未锁定（v0.79）
// 职责：一段声音的配方——波形、起止频率、时长、包络、噪声比例、音量。纯数据。
// 规矩：纯 struct，不带任何 Unity 对象，离线断言能直接算。
// ============================================================
namespace Game.Core.Audio
{
    public struct SfxParam
    {
        public WaveKind Wave;
        public float Freq;        // 起始频率（Hz）
        public float FreqEnd;     // 结束频率（0 = 不变）
        public float Duration;    // 秒
        public float Attack;      // 起音时间（秒）
        public float Decay;       // 衰减时间常数（秒）
        public float NoiseMix;    // 0 = 纯波形，1 = 纯噪声
        public float Gain;        // 0~1

        public SfxParam(WaveKind wave, float freq, float freqEnd, float dur, float attack, float decay, float noiseMix, float gain)
        {
            Wave = wave;
            Freq = freq;
            FreqEnd = freqEnd;
            Duration = dur;
            Attack = attack;
            Decay = decay;
            NoiseMix = noiseMix;
            Gain = gain;
        }

        /// <summary>这个音有多长（采样数）</summary>
        public int SampleCount(int rate)
        {
            if (rate <= 0) rate = 44100;
            int n = (int)(Duration * rate);
            return n < 1 ? 1 : n;
        }
    }
}

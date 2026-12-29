// ============================================================
// 【域】Core/Audio   【锁】新建区，未锁定（v0.79）
// 职责：把 SfxParam 算成一段 PCM 浮点数组（-1~1）。
// 规矩：纯算法，不碰 AudioClip；噪声用固定种子，保证同参数同结果。
// 说明：包络 = 起音线性上升 + 指数衰减，跟真打击乐的手感接近。
// ============================================================
using System;

namespace Game.Core.Audio
{
    public static class ProceduralAudio
    {
        const int NoiseSeed = 20260701;

        /// <summary>算一段波形。返回长度 = param.SampleCount(rate)</summary>
        public static float[] Synth(SfxParam p, int rate)
        {
            if (rate <= 0) rate = SfxBank.SampleRate;
            int n = p.SampleCount(rate);
            float[] buf = new float[n];

            double phase = 0.0;
            var rnd = new Random(NoiseSeed);
            float gain = p.Gain <= 0f ? 0.2f : (p.Gain > 1f ? 1f : p.Gain);
            float attack = p.Attack < 0f ? 0f : p.Attack;
            float decay = p.Decay <= 0.0001f ? 0.02f : p.Decay;
            float mix = p.NoiseMix < 0f ? 0f : (p.NoiseMix > 1f ? 1f : p.NoiseMix);
            float dur = p.Duration <= 0f ? 0.05f : p.Duration;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float u = n <= 1 ? 0f : (float)i / (n - 1);

                float freq = p.FreqEnd > 0f ? p.Freq + (p.FreqEnd - p.Freq) * u : p.Freq;
                phase += 2.0 * Math.PI * freq / rate;

                float osc = WaveAt(p.Wave, phase);
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                float v = osc + (noise - osc) * mix;

                buf[i] = v * Env(t, attack, decay, dur) * gain;
            }

            return buf;
        }

        static float WaveAt(WaveKind kind, double phase)
        {
            // 把相位折到一个周期里，避免 += 累加到很大丢精度
            double p = phase % (2.0 * Math.PI);
            if (p < 0) p += 2.0 * Math.PI;
            double x = p / (2.0 * Math.PI);   // 0~1

            switch (kind)
            {
                case WaveKind.Sine: return (float)Math.Sin(p);
                case WaveKind.Square: return x < 0.5 ? 1f : -1f;
                case WaveKind.Saw: return (float)(1.0 - 2.0 * x);
                case WaveKind.Noise: return 0f;   // 噪声靠 NoiseMix 那条路
                default: return (float)Math.Sin(p);
            }
        }

        /// <summary>起音线性上升，之后指数衰减；最后 5% 再乘一个收尾，防止爆音</summary>
        static float Env(float t, float attack, float decay, float dur)
        {
            float a = attack <= 0.0001f ? 1f : (t < attack ? t / attack : 1f);
            float d = (float)Math.Exp(-(t - attack) / decay);
            if (d > 1f) d = 1f;

            float tail = 1f;
            float fade = dur * 0.05f;
            if (fade > 0f && t > dur - fade) tail = (dur - t) / fade;
            if (tail < 0f) tail = 0f;

            return a * d * tail;
        }

        /// <summary>整段的最大绝对振幅（断言用）</summary>
        public static float Peak(float[] data)
        {
            if (data == null) return 0f;
            float m = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float a = data[i] < 0f ? -data[i] : data[i];
                if (a > m) m = a;
            }
            return m;
        }

        /// <summary>均方根，用来比较两个音"一样不一样"</summary>
        public static float Rms(float[] data)
        {
            if (data == null || data.Length == 0) return 0f;
            double sum = 0;
            for (int i = 0; i < data.Length; i++) sum += (double)data[i] * data[i];
            return (float)Math.Sqrt(sum / data.Length);
        }
    }
}

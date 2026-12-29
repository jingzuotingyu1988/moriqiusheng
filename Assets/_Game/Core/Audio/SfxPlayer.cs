// ============================================================
// 【域】Core/Audio   【锁】新建区，未锁定（v0.79）
// 职责：把事件翻译成声音。缓存合成好的 clip，按主音量播放。
// 规矩：只订阅事件，不改任何发事件的地方；clip 只合成一次，别每帧算。
// 说明：主音量 = 0 时直接不播（省 CPU，也避免音量为 0 还在跑 PlayOneShot）。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Events;

namespace Game.Core.Audio
{
    public class SfxPlayer : MonoBehaviour
    {
        static SfxPlayer I;

        AudioSource _src;
        readonly Dictionary<SfxId, AudioClip> _cache = new Dictionary<SfxId, AudioClip>();

        float _lastHealth = -1f;
        float _hungerCool;

        void Awake()
        {
            if (I != null && I != this) { Destroy(this); return; }
            I = this;

            _src = GetComponent<AudioSource>();
            if (_src == null) _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;     // 2D 音，不随距离衰减
            _src.volume = 1f;

            EventBus.Subscribe<ItemAddedEvent>(OnItemAdded);
            EventBus.Subscribe<HealthChangedEvent>(OnHealth);
            EventBus.Subscribe<PlayerDiedEvent>(OnDied);
            EventBus.Subscribe<BaseChangedEvent>(OnBaseChanged);
            EventBus.Subscribe<DayStartedEvent>(OnDayStarted);
            EventBus.Subscribe<SurvivalChangedEvent>(OnSurvival);
            EventBus.Subscribe<SfxCueEvent>(OnCue);
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<ItemAddedEvent>(OnItemAdded);
            EventBus.Unsubscribe<HealthChangedEvent>(OnHealth);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnDied);
            EventBus.Unsubscribe<BaseChangedEvent>(OnBaseChanged);
            EventBus.Unsubscribe<DayStartedEvent>(OnDayStarted);
            EventBus.Unsubscribe<SurvivalChangedEvent>(OnSurvival);
            EventBus.Unsubscribe<SfxCueEvent>(OnCue);
            if (I == this) I = null;
        }

        // ---------------- 对外 ----------------

        /// <summary>放一个音（玩家音量已经折算进去了）</summary>
        public static void Play(SfxId id, float volume = 1f)
        {
            if (I == null) return;
            I.Do(id, volume);
        }

        // ---------------- 内部 ----------------

        void Do(SfxId id, float volume)
        {
            var b = GameBootstrap.I;
            float master = b != null ? b.MasterVolume : 0.8f;
            if (master <= 0.001f) return;
            if (_src == null) return;

            AudioClip clip = Clip(id);
            if (clip == null) return;

            float v = volume * master;
            _src.PlayOneShot(clip, v < 0f ? 0f : (v > 1f ? 1f : v));
        }

        AudioClip Clip(SfxId id)
        {
            AudioClip c;
            if (_cache.TryGetValue(id, out c) && c != null) return c;

            var p = SfxBank.Of(id);
            float[] data = ProceduralAudio.Synth(p, SfxBank.SampleRate);
            if (data == null || data.Length == 0) return null;

            c = AudioClip.Create("sfx_" + id, data.Length, 1, SfxBank.SampleRate, false);
            if (c == null) return null;
            c.SetData(data, 0);
            _cache[id] = c;
            return c;
        }

        // ---------------- 事件 ----------------

        void OnItemAdded(ItemAddedEvent e) { Play(SfxId.Pickup, 0.7f); }

        void OnHealth(HealthChangedEvent e)
        {
            if (_lastHealth >= 0f && e.Health < _lastHealth - 0.5f) Play(SfxId.Hurt, 0.9f);
            _lastHealth = e.Health;
        }

        void OnDied(PlayerDiedEvent e) { Play(SfxId.Death); }

        void OnBaseChanged(BaseChangedEvent e)
        {
            // 读档/新游戏也会发这个，开场层没关就别响
            if (Game.UI.StartPage.Open) return;
            Play(SfxId.Build, 0.6f);
        }

        void OnDayStarted(DayStartedEvent e) { Play(SfxId.Spawn, 0.8f); }

        void OnSurvival(SurvivalChangedEvent e)
        {
            if (_hungerCool > 0f) return;
            if (e.Hunger > 20f && e.Thirst > 20f) return;
            Play(SfxId.Hunger, 0.7f);
            _hungerCool = 30f;      // 半分钟提醒一次，别叫个不停
        }

        void OnCue(SfxCueEvent e) { Play(e.Id, e.Volume <= 0f ? 1f : e.Volume); }

        void Update()
        {
            if (_hungerCool > 0f) _hungerCool -= Time.deltaTime;
        }
    }
}

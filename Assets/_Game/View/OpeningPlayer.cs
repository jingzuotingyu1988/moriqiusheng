// ============================================================
// 【域】View   【锁】新建区，未锁定（v1.2.6 H3 开机画面）
// 职责：启动时全屏播放 15 秒定稿开机视频；播完自动收起，点「跳过」或点屏幕任意位置可立即跳过。
// 规矩：只负责开场播放和自毁，不碰存档 / 玩法；播完/跳过/异常都要能回到 StartPage。
// 说明：RuntimeInitializeOnLoadMethod 自动创建，不改一键搭场景的组件表；
//       视频资源在 Resources/Art/Opening/opening.mp4（H.264 + AAC，1280×720）。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Game.UI.Ugui;

namespace Game.View
{
    public class OpeningPlayer : MonoBehaviour
    {
        /// <summary>开机画面正在播放（别的模块要判断时可读）。</summary>
        public static bool Playing;

        public const string ClipResourcePath = "Art/Opening/opening";
        public const float PrepareTimeout = 5f;

        const int VideoWidth = 1280;
        const int VideoHeight = 720;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindObjectOfType<OpeningPlayer>() != null) return;
            var go = new GameObject("OpeningPlayer");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<OpeningPlayer>();
        }

        VideoPlayer _video;
        AudioSource _audio;
        RenderTexture _rt;
        RawImage _raw;
        RectTransform _layer;
        bool _started;
        bool _closed;
        float _bornAt;
        float _startedAt;

        void Start()
        {
            _bornAt = Time.unscaledTime;
            Playing = true;
            UiKit.Ensure();
            BuildLayer();
            if (!StartVideo()) Finish();
        }

        void OnDestroy()
        {
            Playing = false;
            ReleaseVideo();
        }

        void Update()
        {
            if (_closed) return;
            float now = Time.unscaledTime;

            if (!_started)
            {
                if (now - _bornAt > PrepareTimeout)
                {
                    Debug.LogWarning("[Opening] 开机视频准备超时，直接进入游戏");
                    Finish();
                }
                return;
            }

            // 兜底：极端情况下 loopPointReached 没回调，按视频时长加 2 秒强制收起
            if (_video != null && _video.length > 0.1f && now - _startedAt > _video.length + 2f)
                Finish();
        }

        void BuildLayer()
        {
            var go = new GameObject("OpeningLayer");
            go.transform.SetParent(UiKit.Canvas.transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 300;          // 盖住 StartPage 的 200
            go.AddComponent<GraphicRaycaster>();
            _layer = go.GetComponent<RectTransform>();
            UiKit.Stretch(_layer);

            // 整屏黑底：点任意位置都能跳过
            var bg = UiKit.Box(_layer, "Bg", Color.black);
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var bgBtn = bg.gameObject.AddComponent<Button>();
            bgBtn.targetGraphic = bg;
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(Skip);

            _rt = new RenderTexture(VideoWidth, VideoHeight, 0, RenderTextureFormat.ARGB32);
            _rt.name = "OpeningVideoRT";
            _rt.filterMode = FilterMode.Bilinear;
            _rt.useMipMap = false;
            _rt.Create();

            var rawGo = new GameObject("Video", typeof(RectTransform));
            rawGo.transform.SetParent(_layer, false);
            _raw = rawGo.AddComponent<RawImage>();
            _raw.texture = _rt;
            _raw.color = Color.white;
            _raw.raycastTarget = false;
            UiKit.Stretch(_raw.rectTransform);
            var fit = rawGo.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;

            var skip = UiKit.Btn(_layer, "Skip", "跳过", new Color(0.04f, 0.04f, 0.05f, 0.72f), Color.white, 32, Skip);
            var srt = skip.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(1f, 1f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(1f, 1f);
            srt.anchoredPosition = new Vector2(-40f, -30f);
            srt.sizeDelta = new Vector2(200f, 96f);
        }

        bool StartVideo()
        {
            var clip = Resources.Load<VideoClip>(ClipResourcePath);
            if (clip == null)
            {
                Debug.LogWarning("[Opening] 找不到开机视频：" + ClipResourcePath);
                return false;
            }

            _video = gameObject.AddComponent<VideoPlayer>();
            _video.playOnAwake = false;
            _video.isLooping = false;
            _video.waitForFirstFrame = true;
            _video.skipOnDrop = true;
            _video.source = VideoSource.VideoClip;
            _video.clip = clip;
            _video.renderMode = VideoRenderMode.RenderTexture;
            _video.targetTexture = _rt;
            _video.aspectRatio = VideoAspectRatio.FitInside;
            _video.audioOutputMode = VideoAudioOutputMode.AudioSource;

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            _video.controlledAudioTrackCount = 1;
            _video.EnableAudioTrack(0, true);
            _video.SetTargetAudioSource(0, _audio);

            _video.prepareCompleted += OnPrepared;
            _video.loopPointReached += OnEnded;
            _video.errorReceived += OnError;
            _video.Prepare();
            return true;
        }

        void OnPrepared(VideoPlayer vp)
        {
            if (_closed) return;
            _started = true;
            _startedAt = Time.unscaledTime;
            _video.Play();
        }

        void OnEnded(VideoPlayer vp)
        {
            Finish();
        }

        void OnError(VideoPlayer vp, string message)
        {
            Debug.LogWarning("[Opening] 开机视频播放失败：" + message);
            Finish();
        }

        void Skip()
        {
            if (_closed) return;
            if (_video != null) _video.Stop();
            Finish();
        }

        void Finish()
        {
            if (_closed) return;
            _closed = true;
            Playing = false;
            if (_layer != null)
            {
                Destroy(_layer.gameObject);
                _layer = null;
            }
            ReleaseVideo();
            Destroy(gameObject);
        }

        void ReleaseVideo()
        {
            if (_video != null)
            {
                _video.prepareCompleted -= OnPrepared;
                _video.loopPointReached -= OnEnded;
                _video.errorReceived -= OnError;
                if (_video.isPlaying) _video.Stop();
                _video.targetTexture = null;
                _video = null;
            }
            if (_raw != null)
            {
                _raw.texture = null;
                _raw = null;
            }
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
        }
    }
}
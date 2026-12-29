// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.2.0 玩家三态立牌）
// 职责：把一张立绘或建筑贴图贴到面片上，绕 Y 轴朝向相机（俯视视角下保持直立）。
//       用 Resources 贴图 + 专用透明 shader，不依赖 Sprite 导入设置。
// 规矩：只换图 / 朝向，不碰玩法；人物立绘需透明通道（RGBA），建筑贴图可用确认原图。
// ============================================================
using UnityEngine;
using Game.Core.Appearance;

namespace Game.View.Art
{
    public class BillboardSprite : MonoBehaviour
    {
        [Header("Resources 下贴图路径（不带扩展名）")]
        public string ResourcePath = "Art/Sprites/player_dirty";

        [Header("立牌高度（米）")]
        public float Height = 1.8f;

        MeshRenderer _mr;
        Material _mat;
        Texture2D _tex;
        Camera _cam;
        bool _followLook;

        static Mesh _quad;

        /// <summary>当前贴图路径</summary>
        public string CurrentPath { get { return ResourcePath; } }

        /// <summary>当前贴图（加载失败为 null）</summary>
        public Texture2D CurrentTexture { get { return _tex; } }

        void Awake()
        {
            Build();
        }

        void Build()
        {
            _mr = GetComponent<MeshRenderer>();
            if (_mr == null) _mr = gameObject.AddComponent<MeshRenderer>();
            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = Quad();

            Shader sh = Resources.Load<Shader>("Shaders/BillboardUnlit");
            if (sh == null) sh = Shader.Find("MoRi/BillboardUnlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            _mat = new Material(sh);
            _mat.name = "BillboardSprite";
            _mr.sharedMaterial = _mat;

            Show(ResourcePath);
        }

        /// <summary>订阅玩家外观三态，按 PlayerLook 当前状态显示（出生 = 脏破）</summary>
        public void BindPlayerLook()
        {
            _followLook = true;
            if (isActiveAndEnabled)
            {
                PlayerLook.Changed -= OnLookChanged;
                PlayerLook.Changed += OnLookChanged;
            }
            Show(PlayerLook.CurrentPath);
        }

        /// <summary>换一张立绘（Resources 路径，不带扩展名），并按贴图比例定宽</summary>
        public void Show(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return;
            ResourcePath = resourcePath;

            if (_mat == null) Build();

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                Debug.LogWarning("[BillboardSprite] 找不到立绘贴图：" + resourcePath);
                return;
            }

            _tex = tex;
            _mat.mainTexture = tex;
            _mat.color = Color.white;

            float aspect = (float)tex.width / Mathf.Max(1, tex.height);
            transform.localScale = new Vector3(Height * aspect, Height, 1f);
        }

        void OnEnable()
        {
            if (_followLook)
            {
                PlayerLook.Changed -= OnLookChanged;
                PlayerLook.Changed += OnLookChanged;
            }
        }

        void OnDisable()
        {
            if (_followLook) PlayerLook.Changed -= OnLookChanged;
        }

        void OnDestroy()
        {
            if (_followLook) PlayerLook.Changed -= OnLookChanged;
            if (_mat != null) Destroy(_mat);
        }

        void OnLookChanged(PlayerLookState s)
        {
            Show(PlayerLook.PathOf(s));
        }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector3 d = transform.position - _cam.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(d, Vector3.up);
        }

        /// <summary>单位面片：底边在原点、高 1、宽 1，面朝 -Z（配合 Cull Off 双面可见）</summary>
        static Mesh Quad()
        {
            if (_quad != null) return _quad;

            var m = new Mesh();
            m.name = "BillboardQuad";
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, 0f),   // 左下
                new Vector3(-0.5f, 1f, 0f),   // 左上
                new Vector3( 0.5f, 1f, 0f),   // 右上
                new Vector3( 0.5f, 0f, 0f),   // 右下
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f),
            };
            m.normals = new[]
            {
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f),
            };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            _quad = m;
            return _quad;
        }
    }
}

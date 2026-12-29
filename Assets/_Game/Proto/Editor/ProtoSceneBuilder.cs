// ============================================================
// 【域】Proto/Editor（只在编辑器里编译，不进游戏包；1.4 样机新建区，不动主游戏代码）
// 职责：生成 1.4 角色独立样机场景（3D 人形 + 地面基础摆放），并提供样机预览截图。
// 用法：菜单「末日重生/生成 1.4 角色样机场景」，或由 ProtoSceneSmokeTest 调用。
// 规矩：保存的场景里不放镜头、不放动作状态机；镜头只在 RenderPreview 里临时创建并立刻销毁。
// ============================================================
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Proto.EditorTools
{
    public static class ProtoSceneBuilder
    {
        public const string ModelPath = "Assets/_Game/Proto/Art/Player/Suit.fbx";
        public const string ScenePath = "Assets/_Game/Proto/Scenes/PlayerModelProto.unity";
        public const string GroundMaterialPath = "Assets/_Game/Proto/Art/Materials/ProtoGround.mat";
        public const string SceneFolder = "Assets/_Game/Proto/Scenes";

        [MenuItem("末日重生/生成 1.4 角色样机场景")]
        public static void BuildMenu()
        {
            Build();
            Debug.Log("[Proto] 样机场景已生成：" + ScenePath);
        }

        /// <summary>生成独立样机场景：地面 + 3D 人形 + 基础方向光；不含镜头、不含动作状态机。</summary>
        public static Scene Build()
        {
            EnsureFolder("Assets/_Game/Proto/Art");
            EnsureFolder("Assets/_Game/Proto/Art/Materials");
            EnsureFolder("Assets/_Game/Proto/Art/Player");
            EnsureFolder(SceneFolder);

            ConfigureModelImporter();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 基础环境光：只为能看清模型，观感调校留给动A4。
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.37f, 0.40f, 1f);

            var lightGo = new GameObject("BasicLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.05f;
            light.color = new Color(1f, 0.97f, 0.92f, 1f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.position = new Vector3(2.5f, 4.5f, 4.0f);
            lightGo.transform.LookAt(new Vector3(0f, 0.9f, 0f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.rotation = Quaternion.identity;
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = GetOrCreateGroundMaterial();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
                throw new Exception("[Proto] 找不到样机模型：" + ModelPath);

            var character = (GameObject)PrefabUtility.InstantiatePrefab(model);
            character.name = "PlayerModel";
            character.transform.position = Vector3.zero;
            character.transform.rotation = Quaternion.identity;
            character.transform.localScale = Vector3.one;

            // 保证脚底贴地、高度落在 1.8m 左右；不依赖 FBX 导出比例。
            var bounds = CalculateBounds(character);
            if (bounds.size.y > 0.01f && (bounds.size.y < 1.5f || bounds.size.y > 2.2f))
            {
                character.transform.localScale *= 1.8f / bounds.size.y;
                bounds = CalculateBounds(character);
            }
            character.transform.position += Vector3.up * (-bounds.min.y);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new Exception("[Proto] 样机场景保存失败：" + ScenePath);
            AssetDatabase.SaveAssets();
            return scene;
        }

        public static Bounds CalculateBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
                return new Bounds(root.transform.position, Vector3.zero);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        /// <summary>临时加一个相机渲染一张预览 PNG，渲染完立刻销毁相机；不把相机写进场景。</summary>
        public static void RenderPreview(string filePath, int width = 720, int height = 900)
        {
            var camGo = new GameObject("__ProtoPreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.13f, 0.15f, 0.18f, 1f);
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            camGo.transform.position = new Vector3(0f, 1.15f, 3.7f);
            camGo.transform.LookAt(new Vector3(0f, 0.92f, 0f));

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            RenderTexture.active = prevActive;
            cam.targetTexture = prevTarget;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static void ConfigureModelImporter()
        {
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
                throw new Exception("[Proto] 无法读取模型导入设置：" + ModelPath);

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.SaveAndReimport();
        }

        static Material GetOrCreateGroundMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, GroundMaterialPath);
            }
            material.shader = Shader.Find("Standard");
            material.color = new Color(0.28f, 0.27f, 0.25f, 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
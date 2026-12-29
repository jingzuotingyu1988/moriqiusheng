// ============================================================
// 【域】Proto/Tests/Editor（仅编辑器测试，不进游戏包；1.4 样机新建区）
// 职责：验证 1.4 样机场景能由 Unity 生成：有 3D 人形和地面、脚底贴地、没有镜头与动作状态机。
// ============================================================
#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Proto.EditorTools.Tests
{
    public class ProtoSceneSmokeTest
    {
        [Test]
        public void ProtoScene_HasCharacterOnGround_NoCameraOrStateMachine()
        {
            var scene = ProtoSceneBuilder.Build();
            Assert.IsTrue(scene.IsValid(), "样机场景应能创建");
            string sceneFullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ProtoSceneBuilder.ScenePath));
            Assert.IsTrue(File.Exists(sceneFullPath), "样机场景文件应保存到 " + ProtoSceneBuilder.ScenePath);

            var player = GameObject.Find("PlayerModel");
            var ground = GameObject.Find("Ground");
            Assert.IsNotNull(player, "场景里应有 PlayerModel");
            Assert.IsNotNull(ground, "场景里应有 Ground");

            var renderers = player.GetComponentsInChildren<Renderer>(true);
            Assert.Greater(renderers.Length, 0, "PlayerModel 应有可渲染网格");

            var bounds = ProtoSceneBuilder.CalculateBounds(player);
            Assert.That(bounds.size.y, Is.InRange(1.60f, 2.00f), "角色高度应为 1.8m 左右，实际 " + bounds.size.y);
            Assert.That(bounds.min.y, Is.InRange(-0.06f, 0.06f), "角色脚底应贴地，实际 min.y=" + bounds.min.y);

            Assert.AreEqual(0, Object.FindObjectsOfType<Camera>(true).Length, "动A2 场景里不能有镜头");
            foreach (var animator in player.GetComponentsInChildren<Animator>(true))
                Assert.IsNull(animator.runtimeAnimatorController, "动A2 不接动作状态机");

            string preview = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "artifacts", "proto_scene_preview.png"));
            ProtoSceneBuilder.RenderPreview(preview);
            Assert.IsTrue(File.Exists(preview), "应渲染出样机预览截图：" + preview);
            Debug.Log("[Proto] 场景=" + ProtoSceneBuilder.ScenePath
                      + " 高度=" + bounds.size.y.ToString("F2")
                      + " minY=" + bounds.min.y.ToString("F3")
                      + " 预览=" + preview);
        }
    }
}
#endif
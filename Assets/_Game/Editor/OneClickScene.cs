// ============================================================
// 【域】Editor（只在 Unity 编辑器里编译，不进游戏包）   【锁】L1 未锁定
// 职责：一键把"能点 Play 就跑"的场景建出来：GameRoot 上挂 时钟 + 总装 + 测试场地生成器。
// 用法：菜单栏 → 末日重生 → 生成可玩场景（生成后直接按 Play）。
// 规矩：这个文件用 #if UNITY_EDITOR 整体包住，正式打包时不会编译进去。
// ============================================================
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OneClickScene
{
    const string ScenePath = "Assets/_Game/Scenes/Game.unity";

    [MenuItem("末日重生/生成可玩场景 %#g")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var root = new GameObject("GameRoot");
        root.AddComponent<Game.Core.Clock.GameClock>();
        root.AddComponent<Game.Core.Bootstrap.GameBootstrap>();
        var playground = root.AddComponent<Game.View.PlaygroundBuilder>();
        if (playground != null) playground.BuildOnStart = true;
        root.AddComponent<Game.Core.MobileSetup>();        // v0.66：锁横屏、不黑屏、限帧
        root.AddComponent<Game.Control.TouchPadInput>();   // v0.67：采集手指/鼠标
        root.AddComponent<Game.UI.TouchPadView>();         // v0.67：画摇杆和按钮（有 UGUI 外壳时自动不画）
        root.AddComponent<Game.UI.MobileShell>();          // v0.68：UGUI 外壳（页签条/关闭键/摇杆/动作键）
        root.AddComponent<Game.UI.StartPage>();            // v0.77：开场层（选档/新游戏）
        root.AddComponent<Game.Core.GamePauseGate>();      // v0.77：切后台暂停 + 安卓返回键
        root.AddComponent<Game.UI.SettingsSheet>();        // v0.78：设置弹层
        root.AddComponent<Game.Core.Audio.SfxPlayer>();    // v0.79：程序合成音效
        root.AddComponent<Game.UI.TutorialHud>();          // v0.80：新手引导横幅

        if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes"))
            AssetDatabase.CreateFolder("Assets/_Game", "Scenes");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();

        Debug.Log("[末日重生] 场景已生成：" + ScenePath + "　直接按 Play。");
        EditorUtility.DisplayDialog("末日重生",
            "场景已生成并加入 Build Settings：\n" + ScenePath + "\n\n直接按 Play 就能玩。\nF1 看键位，Tab 开面板。", "好");
    }

    [MenuItem("末日重生/打安卓包（手机测试用）")]
    public static void BuildAndroid()
    {
        if (!System.IO.File.Exists(ScenePath)) Build();

        // v0.66：只做手机端、横屏
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;   // Android 7.0
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, PlayerSettings.Android.bundleVersionCode);

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Build/末日重生.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[末日重生] 打包结果：" + report.summary.result + "　输出：" + opts.locationPathName);
        EditorUtility.DisplayDialog("末日重生", "打包结果：" + report.summary.result + "\n输出：" + opts.locationPathName, "好");
    }

    static void AddToBuildSettings()
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < list.Count; i++)
            if (list[i].path == ScenePath) return;
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
#endif

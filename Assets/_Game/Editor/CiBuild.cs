// ============================================================
// 【域】Editor（只在 Unity 编辑器里编译，不进游戏包）   【锁】新建区，未锁定（v1.1.1 打包通道）
// 职责：GitHub Actions 无人值守打包入口——建场景、锁横屏、IL2CPP/ARM64、出 APK。
// 用法（云端）：Unity -batchmode -quit -projectPath . -executeMethod CiBuild.BuildAndroid -logFile -
// 规矩：整体 #if UNITY_EDITOR；不改任何玩法代码；版本号只读 UpdateConfig.Version，不另写一份。
// 说明：编辑器菜单「末日重生 / 打安卓包」还是走 OneClickScene，本文件只给 CI 用。
// ============================================================
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Game.Core.Update;
#if UNITY_ANDROID
using UnityEditor.Android;
using UnityEditor.Build;
#endif

public static class CiBuild
{
    const string ScenePath = "Assets/_Game/Scenes/Game.unity";
    const string OutputDir = "Build";
    const string OutputPath = "Build/末日重生.apk";
    const string IconPath = "Assets/_Game/Resources/Art/Icons/app_icon.png";

    /// <summary>GitHub Actions 的入口（workflow 里 buildMethod: CiBuild.BuildAndroid）。</summary>
    public static void BuildAndroid()
    {
        try
        {
            EnsureScene();
            ApplyPlayerSettings();

            if (Directory.Exists(OutputDir)) Directory.Delete(OutputDir, true);
            Directory.CreateDirectory(OutputDir);

            // 服务器模式做一次切换，别等 BuildPlayer 自己猜当前平台
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[CI] 打包结果：" + report.summary.result
                      + "　输出：" + OutputPath
                      + "　大小：" + report.summary.totalSize + " 字节"
                      + "　版本：" + UpdateConfig.Version);

            // 失败必须非 0 退出，不然 Actions 会把红灯当绿灯
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CI] 打包异常：" + e);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>场景没有就按「一键搭场景」那套组件现搭一个（不弹窗，能无人值守）。</summary>
    static void EnsureScene()
    {
        if (File.Exists(ScenePath)) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var root = new GameObject("GameRoot");
        root.AddComponent<Game.Core.Clock.GameClock>();
        root.AddComponent<Game.Core.Bootstrap.GameBootstrap>();
        var playground = root.AddComponent<Game.View.PlaygroundBuilder>();
        if (playground != null) playground.BuildOnStart = true;
        root.AddComponent<Game.Core.MobileSetup>();        // 锁横屏、不黑屏、限帧
        root.AddComponent<Game.Control.TouchPadInput>();   // 采集手指/鼠标
        root.AddComponent<Game.UI.TouchPadView>();         // 画摇杆和按钮
        root.AddComponent<Game.UI.MobileShell>();          // UGUI 外壳
        root.AddComponent<Game.UI.StartPage>();            // 开场层
        root.AddComponent<Game.Core.GamePauseGate>();      // 切后台暂停 + 安卓返回键
        root.AddComponent<Game.UI.SettingsSheet>();        // 设置弹层
        root.AddComponent<Game.Core.Audio.SfxPlayer>();    // 程序合成音效
        root.AddComponent<Game.UI.TutorialHud>();          // 新手引导横幅

        if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes"))
            AssetDatabase.CreateFolder("Assets/_Game", "Scenes");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[CI] 场景已生成：" + ScenePath);
    }

    static void ApplyPlayerSettings()
    {
        PlayerSettings.companyName = "MoRi";
        PlayerSettings.productName = "末日重生";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.mori.survive");
        PlayerSettings.bundleVersion = UpdateConfig.Version;   // 跟游戏里的版本号同一来源

        // 只做横屏（左右横屏，不要竖屏）
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;   // Android 7.0
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // versionCode 跟三位版本号走：1.1.1 → 1001001
        int code = UpdateConfig.VersionNum(UpdateConfig.Version);
        PlayerSettings.Android.bundleVersionCode = code > 0 ? code : 1;

        ApplyAndroidSigning();
        ApplyAndroidIcon();
    }

    /// <summary>
    /// v1.2.8 J1：workflow 把固定签名参数传进来时，启用自定义 keystore 并写入签名设置。
    /// 本机/未配签名时什么都不做，保持原来行为。名字只打 keystore 名和别名，不打印密码。
    /// </summary>
    static void ApplyAndroidSigning()
    {
        string keystoreName = System.Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_NAME");
        if (string.IsNullOrEmpty(keystoreName)) return;

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystoreName;
        PlayerSettings.Android.keystorePass =
            System.Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS") ?? "";
        PlayerSettings.Android.keyaliasName =
            System.Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME") ?? "";
        PlayerSettings.Android.keyaliasPass =
            System.Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS") ?? "";
        Debug.Log("[CI] 已启用固定签名：keystore=" + keystoreName
                  + "　alias=" + PlayerSettings.Android.keyaliasName);
    }

    /// <summary>把 A6 桌面图标写入安卓打包设置（旧版 / 圆形 / 自适应图标都用同一张图）。</summary>
    static void ApplyAndroidIcon()
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null)
            throw new System.Exception("[CI] 找不到安卓图标：" + IconPath);

#if UNITY_ANDROID
        ApplyPlatformIconKind(AndroidPlatformIconKind.Legacy, icon, false);
        ApplyPlatformIconKind(AndroidPlatformIconKind.Round, icon, false);
        ApplyPlatformIconKind(AndroidPlatformIconKind.Adaptive, icon, true);
#else
        int[] sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android);
        var icons = new Texture2D[Mathf.Max(1, sizes != null ? sizes.Length : 0)];
        for (int i = 0; i < icons.Length; i++) icons[i] = icon;
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
#endif
    }

#if UNITY_ANDROID
    static void ApplyPlatformIconKind(PlatformIconKind kind, Texture2D icon, bool adaptive)
    {
        var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
        for (int i = 0; i < icons.Length; i++)
        {
            if (adaptive) icons[i].SetTextures(new Texture2D[] { icon, icon });
            else icons[i].SetTexture(icon);
        }
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
    }
#endif
}
#endif
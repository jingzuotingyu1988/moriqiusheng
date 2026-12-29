# 打包与发版说明（v1.0.1）

这份文档只解决一件事：**怎么把工程变成能装到安卓手机/平板上的 APK**，以及以后每次发新版要动哪几处。

---

## 一、先说清楚：为什么现在这台打不出包

不是代码问题，是机器问题，两个硬门槛：

| 门槛 | 要求 | 现状 |
|---|---|---|
| 内存 | Unity 官方最低 8G，IL2CPP 编译安卓 64 位包实际要 12G 以上才不崩 | 你的电脑 4G |
| 磁盘 | Unity 本体约 5G + Android SDK/NDK 约 4G | 云端这台只剩 9.7G，塞不下 |

结论：**换机器，不是在代码里改什么就能绕过去的。**

三条路，选一条就行：

1. **加内存条** — 8G 约 150–250 元，16G 约 300–450 元（4G 主板是否支持加条要先查主板型号）
2. **找人代打** — 把 zip 发过去，对方装 Unity 出 APK 给你，几十块一次
3. **云端换大机器** — 8 核 16G 那种，按小时算钱

---

## 二、有了能跑 Unity 的机器之后，打包就这么几步

### 1. 装环境
Unity Hub → 装 **Unity 2022.3 LTS**（或更高）→ 勾选 **Android Build Support**，同时勾上它下面的 **Android SDK & NDK Tools** 和 **OpenJDK**。这三个必须一起勾，少一个就打不出包。

### 2. 打开工程（v1.0.8 起不用再新建了）

zip 里已经带了 `Packages/manifest.json`，所以它本身就是一个能直接打开的 Unity 工程：

**Unity Hub → Open → 选解出来的 `末日求生_v1.0.9` 文件夹 → 编辑器版本选 2022.3 LTS（或更高）→ 打开。**

第一次打开 Unity 会自动生成 `ProjectSettings/`、`Library/` 这些目录，等它跑完就行。

> 包里只挂了内置模块（`com.unity.modules.*` 和 `com.unity.ugui`，版本号全是 `1.0.0`），不联网下载任何东西，断网也能打开。

> **老办法也能用**：New Project 选 3D (Built-in)，把 `Assets/_Game` 拷进工程的 `Assets/` 下。这条路留着，万一整包打不开可以退回这个。

### 3. Player Settings 逐项（Edit → Project Settings → Player）

| 项 | 填什么 | 为什么 |
|---|---|---|
| Company Name | 随便，比如 `MoRi` | 影响包名，定了别改 |
| Product Name | `末日求生` | 桌面图标下的名字 |
| Package Name | `com.mori.survive`（自己定，反着写域名） | **上架后改了这个就等于换了个新 App，玩家存档全丢** |
| Version | `1.0.1` | 跟 `UpdateConfig.Version` **必须一模一样** |
| Default Orientation | **Landscape Left** 或 **Auto Rotation** 只勾 Landscape 两个 | 竖屏不做，这是定死的 |
| Minimum API Level | `Android 7.0 (API 24)` | 再低 Unity 会自己往上顶；再高会挡掉一批老机器 |
| Target API Level | `Automatic (highest installed)` | 谷歌商店有最低要求，跟它走 |
| Scripting Backend | **IL2CPP** | ARM64 只能用 IL2CPP，Mono 不支持 64 位 |
| Target Architectures | 只勾 **ARM64** | 2026 年了，ARMv7 没必要，包还小一半 |

> IL2CPP 就是那个吃内存的，它要把 C# 转成 C++ 再编译，4G 内存到这一步会直接崩。

### 4. 一键搭场景
菜单栏 → **末日求生 → 一键搭场景**（`Editor/OneClickScene.cs` 提供的）。点完场景里就有地面、玩家、相机、光照、UI 外壳，直接能按 Play 试。

### 5. 出包
File → Build Settings → 选 Android → **Build**（不是 Build And Run，第一次先出文件）→ 得到一个 `.apk`。

### 6. 装到平板
APK 拷到平板（数据线 / 网盘 / 微信文件传输助手都行）→ 点开装 → 系统会提示"未知来源"，允许一次即可。

---

## 三、远端版本检查怎么用（现在是关着的）

代码在 `Core/Update/UpdateChecker.cs`，第一行常量：

```csharp
public const string VersionUrl = "";   // ← 现在是空，等于不联网
```

**留空时**：进游戏不发出任何请求，更新全靠玩家自己去网盘看。这是当前状态，功能上是完整的，只是"不会自己提示"。

**想让它自己提示**，需要有一块能放纯文本的地方，内容是**一行版本号**：

```
1.0.2
```

拿到这个纯文本的直链（必须是能直接读到文字的那种，**不能是网盘分享页**——网盘分享页返回的是网页 HTML，取不到版本号），填进 `VersionUrl`，重新打包即可。

> 夸克网盘分享链接不能用来做这件事，它是网页。想免费托管这一行字，得另找地方（GitHub Gist 的 raw 地址、或者任意一个静态文件托管）。没有的话就保持留空，不影响游戏。

**版本比较的规则**（`UpdateConfig.IsNewer`）：三段数字逐个比，前面大的就新。`1.0.2 > 1.0.1`，`1.1.0 > 1.0.9`，`2.0.0 > 1.99.99`。所以在哪张图上，版本号大小关系天然是对的。

---

## 四、以后每次发新版，只动这几处

1. `Assets/_Game/Core/Update/UpdateConfig.cs` → `Version = "1.0.2"`（按编号规则，小改末位 +1）
2. Player Settings 里的 **Version** 改成同一个数
3. 重新 Build 出 APK
4. 把 APK 传进夸克网盘那个文件夹（**覆盖同名文件**，别新建文件夹——老玩家点的还是同一个分享链接）
5. 发一句公告

**只要第 4 步是覆盖同一个文件，网盘分享链接就永远有效，不用换链接、不用改代码。**

---

## 五、激活码这件事（当前不启用）

免费版，`Core/Licensing/StartupGate.cs` 里：

```csharp
public const bool RequireLicense = false;   // 免费版：永不拦
```

以后真要收费，**只改这一个 `false` 为 `true`**，全包立刻变成"启动必须先激活"，激活界面、设备绑定、解绑、试用天数全都已经写好了，不用再改别的。

生成激活码用编辑器菜单（`Editor/LicenseToolWindow.cs`）：填发行序号、设备数、月数，出一串 `LG-XXXX-XXXX-XXXX-XXXX`。

---

## 六、说句实话

这台机器打不出包，是内存不够，不是代码有问题。代码这边能做的我都做完了——**但"能编过"和"装到平板上能跑"是两件事**，没真机跑过就还有可能出现安卓特有的问题（比如权限、分辨率适配、返回键）。

要真想往平板上一装，绕不开先解决机器。

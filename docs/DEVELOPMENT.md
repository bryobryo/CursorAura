# 开发、验证与发布

## 当前状态

版本 v0.10.1：内存原生光标、10 组主题、整套 13 种指针应用、登录应用后退出、更新检查与安装，以及可缩放的三页界面均已实现。日常使用与开发说明分开维护，验证记录以实际执行结果为准。

## 工程结构

```text
src/          C# 源码与应用 manifest
assets/       编译嵌入的光标资源包和授权说明
third_party/  上游素材、配置、许可证与来源记录
tools/        资源转换和静态验证工具
docs/         开发文档与资源预览
build.ps1     编译根目录 CursorAura.exe
Prepare-Release.ps1  从源码快照构建发布资产
```

源码入口：`Program.cs`。`CombinedCursor.cs` 负责合成原生光标，`Themes.cs` / `CursorAssets.cs` 管理主题；`MainForm.cs` / `GalleryPage.cs` / `AppSettingsPage.cs` 提供界面；`Preferences.cs` 管理配置和登录自动应用；`UpdateService.cs` / `UpdateInstaller.cs` 管理更新。

## 编译

要求 Windows 10/11 x64、.NET Framework 4.8。编译脚本使用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 和系统框架程序集。目录名 v4.0.30319 也用于后续 Framework 4.x 版本。

```powershell
.\build.ps1
```

无 NuGet 依赖。Python 3.11+、Pillow 和 Inkscape 仅在重新生成上游素材时需要，见 [资源说明](RESOURCES.md)。

## 验证

编译后可运行：

```powershell
.\CursorAura.exe --self-test-updates | Out-Host
.\CursorAura.exe --self-test-assets | Out-Host
.\Verify-Layout.ps1
.\CursorAura.exe --self-test | Out-Host
```

- `--self-test-updates`：离线检查更新清单解析、版本比较、地址和校验字段，不访问网络或修改光标。
- `--self-test-assets`：检查 260 种主题/配色/角色的绘制与热点，不应用系统光标。
- `--self-test-layout`：检查四组逻辑窗口尺寸及三个页面的横向溢出和页眉/内容/底部区域相交。报告位于 `%TEMP%\CursorAura-layout-test.txt`，不联网或保存设置。
- `--self-test`：运行上述资源和更新检查，再验证原生光标创建、离屏透明混合、尺寸读回、恢复与资源回收；期间短暂设置普通系统箭头，随后恢复。离屏验证不替代实际显示和移动手感验证。
- `Verify-Exit.ps1`：需要先从 UI 应用一次设置；会独立应用保存的配置并退出，再验证系统指针尺寸和热点。它会保留已应用的光标。

## 发布

```powershell
.\Prepare-Release.ps1 -VerifyLayout
# 或双击 Build-Release.cmd
```

脚本检查版本一致性，从独立源码快照编译，再运行离线更新、资源自测；`-VerifyLayout` 额外运行布局检查。打包后核对清单、ZIP 内容和 EXE 的 SHA-256。

| 资产 | 用途 |
| --- | --- |
| `CursorAura.exe` | 自动更新的固定名称文件 |
| `latest.json` | 实际 EXE 的版本、字节数和 SHA-256 |
| `CursorAura-v0.10.1-portable.zip` | 首次安装或手动更新，包含运行时配置、恢复脚本及许可证 |
| `CursorAura-v0.10.1-source.zip` | 对应源码、构建脚本、资源、上游素材及授权资料 |

相同版本的输出目录已存在时，脚本会停止以防覆盖。先保留或移动旧发布目录，再重新生成。

创建 GitHub 正式 Release，标签与实际版本一致（当前 `v0.10.1`），将上述四个文件上传为同一 Release 的资产。源码根目录的 `latest.json` 只是版本模板，不能代替生成后的发布清单。

升级版本时同步修改 `src/UpdateService.cs` 的 CurrentVersion 与三个程序集版本、`src/app.manifest`、模板 `latest.json` 及文档。当前只支持正式数字版本，不支持预发布标签。

便携包用户更新后继续直接运行 EXE，避免再用旧源码的构建脚本覆盖它。

## 更新协议与回滚

官方仓库：https://github.com/bryobryo/CursorAura 。设置页无需填写仓库地址，打开软件时自动检查为可选项（首次默认关闭，兼容旧版设置）。登录自动应用光标时不联网。

检查地址：`https://github.com/bryobryo/CursorAura/releases/latest/download/latest.json`。发现正式新版时，可点击“下载并安装”，或在自动检查提示框确认安装。更新前请先应用需要保留的外观修改。

更新先下载对应版本标签 `vX.Y.Z` 下的固定资产 `CursorAura.exe`，验证大小、SHA-256 和 .NET 程序集名称及版本，然后由一次性的本地更新助手等待旧程序退出、原地替换 EXE、启动新程序。助手不常驻，不使用管理员权限，不执行远程脚本。程序目录必须可写，EXE 文件名必须为 `CursorAura.exe`，建议固定目录运行。旧版 EXE 会保留为 `CursorAura.<随机标识>.bak`，新程序无法启动时尝试恢复旧文件。该回滚不检测新版启动后的崩溃；可手工退出程序，将对应备份改名为 `CursorAura.exe` 来回退。成功的临时目录会在后续启动时尝试清理；失败时可能保留临时文件用于排查。

只接受 GitHub HTTPS 地址及其固定资产服务器的 HTTPS 重定向，下载上限 64 MiB。SHA-256 用于检测内容与发布清单是否一致，不是独立代码签名；仓库或发布凭据被攻破时并不能防止恶意更新。自动更新仅替换 EXE，不替换配置文件或源码；未来若增加其他必需文件，应调整更新协议。配置仍保存在 `%LOCALAPPDATA%\BeautiMouseNative`，以保留旧版设置。


## 配置兼容

- 配置位于 `%LOCALAPPDATA%\BeautiMouseNative\settings.xml`，兼容 v2/v3 配置。新版保存稳定的 family 和 variant 字段。旧柔和圆角迁移为圆角深色，经典浅色迁移为 Windows Classic 浅色，几何深色迁移为锐角几何深色，薄荷描边迁移为切面深色（旧薄荷描边配色不再保留）。自动应用使用同一个当前用户 Run 项 `BeautiMouseNative`，没有服务或任务计划。若此前已启用自动应用，正常启动新版会尝试刷新启动路径；也可重新应用或重新勾选设置。
- 修改当前登录会话的光标，不修改 Windows 指针主题文件；重启或主题变更可能重置。关闭窗口放弃未应用的修改。

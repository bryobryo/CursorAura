# 开发、验证与发布

## 当前状态

版本 v0.10.2：内存原生光标、10 组主题、整套 13 种指针应用、登录应用后退出、更新检查与安装，以及可缩放的三页界面均已实现。日常使用与开发说明分开维护，验证记录以实际执行结果为准。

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
python tools/verify_zip_update.py
```

- `--self-test-updates`：离线检查更新清单解析、版本比较、地址、ZIP 校验解压以及安装回滚，不访问网络或修改光标。
- `--self-test-assets`：检查 260 种主题/配色/角色的绘制与热点，不应用系统光标。
- `--self-test-layout`：检查四组逻辑窗口尺寸及三个页面的横向溢出和页眉/内容/底部区域相交。报告位于 `%TEMP%\CursorAura-layout-test.txt`，不联网或保存设置。
- `--self-test`：运行上述资源和更新检查，再验证原生光标创建、离屏透明混合、尺寸读回、恢复与资源回收；期间短暂设置普通系统箭头，随后恢复。离屏验证不替代实际显示和移动手感验证。
- `Verify-Exit.ps1`：需要先从 UI 应用一次设置；会独立应用保存的配置并退出，再验证系统指针尺寸和热点。它会保留已应用的光标。

`tools/verify_zip_update.py` 在独立临时目录构建模拟新版，实际运行本地更新助手，验证整包替换、旧文件备份、新版启动与用户文件保留，全程不联网。

## 发布

```powershell
.\Prepare-Release.ps1 -VerifyLayout
# 或双击 Build-Release.cmd
```

脚本检查版本一致性，从独立源码快照编译，再运行离线更新、资源自测；`-VerifyLayout` 额外运行布局检查。打包后核对清单、ZIP 内容和 ZIP 的 SHA-256。

| 资产 | 用途 |
| --- | --- |
| `latest.json` | 版本以及便携 ZIP 的文件名、字节数和 SHA-256 |
| `CursorAura-v0.10.2-portable.zip` | 首次安装或手动更新，包含运行时配置、恢复脚本及许可证 |

相同版本的输出目录已存在时，脚本会停止以防覆盖。先保留或移动旧发布目录，再重新生成。

创建 GitHub 正式 Release，标签与实际版本一致（当前 `v0.10.2`），将上述两个文件上传为同一 Release 的资产。源码通过对应 Git 标签获取，脚本不额外生成源码 ZIP。源码根目录的 `latest.json` 只是版本模板，不能代替生成后的发布清单。

升级版本时同步修改 `src/UpdateService.cs` 的 CurrentVersion 与三个程序集版本、`src/app.manifest`、模板 `latest.json` 及文档。当前只支持正式数字版本，不支持预发布标签。

便携包用户更新后继续直接运行 EXE，避免再用旧源码的构建脚本覆盖它。

## 更新协议与回滚

检查地址为 `https://github.com/bryobryo/CursorAura/releases/latest/download/latest.json`。新清单使用嵌套的 `package` 字段：

```json
{
  "version": "0.10.2",
  "package": {
    "asset": "CursorAura-v0.10.2-portable.zip",
    "sha256": "由发布脚本生成的64位SHA-256",
    "size": 123456
  }
}
```

下载固定版本标签下对应的便携包。下载上限 64 MiB，校验实际字节数和 SHA-256 后，按允许的文件清单解压；限制文件数量、总解压大小和路径，拒绝重复、越界或链接条目。再检查 EXE 的程序集名称与版本，以及运行时配置 XML。

一次性本地更新助手等待旧程序退出，再次校验包，替换程序、配置、恢复脚本及包内许可证/说明。旧文件保存在 `CursorAura-backup-*`；安装或 Process.Start 失败会回滚已替换文件。该机制不检测启动后的崩溃；需要时关闭程序后从备份目录手动复制原文件恢复。个人外观设置保存在 AppData，不属于替换范围。

只允许 GitHub 及固定资产服务器的 HTTPS 地址，哈希用于内容一致性校验，不代替独立代码签名。新客户端仍兼容旧版根级 `sha256` / `size` 的 EXE 清单。旧 v0.10.1 读取新清单时仅识别版本号，提示手动前往发布页，首次升级到 ZIP 协议需手动解压 v0.10.2。

修改便携包文件集合时同步更新 `UpdatePackage.Files` 与发布脚本。包内附带文件均参与替换与回滚，更新不会删除包外的用户文件。

## 配置兼容

- 配置位于 `%LOCALAPPDATA%\BeautiMouseNative\settings.xml`，兼容 v2/v3 配置。新版保存稳定的 family 和 variant 字段。旧柔和圆角迁移为圆角深色，经典浅色迁移为 Windows Classic 浅色，几何深色迁移为锐角几何深色，薄荷描边迁移为切面深色（旧薄荷描边配色不再保留）。自动应用使用同一个当前用户 Run 项 `BeautiMouseNative`，没有服务或任务计划。若此前已启用自动应用，正常启动新版会尝试刷新启动路径；也可重新应用或重新勾选设置。
- 修改当前登录会话的光标，不修改 Windows 指针主题文件；重启或主题变更可能重置。关闭窗口放弃未应用的修改。

# CursorAura · v0.10.1

Windows 原生柔光光标工具。不需要后台常驻，不生成 CUR 文件，不创建跟随窗口。

## v0.10.1 界面修订

- 主窗口可调整大小，按当前屏幕 DPI 和可用工作区布局。标题、标签与底部操作区独立于页面滚动。
- 主题页按可用宽度自动排列为 1–3 列，只有列表内部在需要时纵向滚动。移除重复标题、说明及白色选择状态栏；选中项通过蓝色边框表示。
- 外观页在窄窗口中将设置和预览改为上下排列；设置页的更新按钮在窄窗口中换行。保留必要的参数、操作反馈、错误提示和版本号。
- 指针资源、渲染、配置格式及更新协议不变。

Windows 布局自测（不应用系统光标、不联网、不保存设置）：编译后运行 `Verify-Layout.ps1`，它调用 `CursorAura.exe --self-test-layout`，检查四组逻辑窗口尺寸和三个页面的横向溢出、页眉/内容/底部区域相交。日志位于 `%TEMP%\CursorAura-layout-test.txt`。本次交付未在 Windows 运行该测试；仍需在实际显示缩放下检查文字、滑块及布局。

## 使用

1. 退出旧版软件，解压到固定目录。双击 `Build-and-Run.cmd`，使用 Windows 自带的 .NET Framework 4.x x64 C# 编译器编译并启动。要求 Windows 10/11、.NET Framework 4.8。之后直接打开 `CursorAura.exe`，保留旁边的 `.exe.config`。
2. 直接选择可用主题编号（01–10），明暗配色可独立切换。主题名称仅作为预览卡片的灰色描述。也可切换右上角“主题预览”标签页浏览全部形状，点击深色或浅色卡片即同步至待应用设置；切回“外观设置”继续调光晕。外观设置、主题预览共用底部应用和恢复按钮，设置页独立保存更新配置，切页和选卡片不会应用系统光标。六种光晕颜色可独立搭配；强度设为 0 可关闭光晕。
3. 在右侧切换指针类型，查看深浅背景预览；移入预览区域可体验实际指针。01–06 为原创矢量图形；07–10 为上游开源图片资源，编译嵌入 EXE。
4. 默认勾选“应用整套指针主题”，点击应用后替换 13 种系统光标。取消勾选则重新加载 Windows 当前指针主题，再仅替换普通箭头。应用前会先生成所有需要的光标；应用中途失败会尝试恢复 Windows 当前主题，而非上次 CursorAura 样式。
5. 点击应用保存设置，关闭窗口不会主动恢复光标。在“设置”页可选“登录 Windows 时自动应用”（先至少应用一次外观）。复选框即时保存；登录时应用已保存配置后退出，不联网。移动目录后应重新勾选自启动或应用外观以更新启动路径。
6. “恢复系统光标”或 `Restore-Cursor.cmd` 重新加载 Windows 当前指针主题并关闭登录自动应用，保留外观设置。

## 应用更新

官方仓库：https://github.com/bryobryo/CursorAura 。设置页无需填写仓库地址，打开软件时自动检查为可选项（首次默认关闭，兼容旧版设置）。登录自动应用光标时不联网。

检查地址：`https://github.com/bryobryo/CursorAura/releases/latest/download/latest.json`。发现正式新版时，可点击“下载并安装”，或在自动检查提示框确认安装。更新前请先应用需要保留的外观修改。

更新先下载对应版本标签 `vX.Y.Z` 下的固定资产 `CursorAura.exe`，验证大小、SHA-256 和 .NET 程序集名称及版本，然后由一次性的本地更新助手等待旧程序退出、原地替换 EXE、启动新程序。助手不常驻，不使用管理员权限，不执行远程脚本。程序目录必须可写，EXE 文件名必须为 `CursorAura.exe`，建议固定目录运行。旧版 EXE 会保留为 `CursorAura.<随机标识>.bak`，新程序无法启动时尝试恢复旧文件。该回滚不检测新版启动后的崩溃；可手工退出程序，将对应备份改名为 `CursorAura.exe` 来回退。成功的临时目录会在后续启动时尝试清理；失败时可能保留临时文件用于排查。

只接受 GitHub HTTPS 地址及其固定资产服务器的 HTTPS 重定向，下载上限 64 MiB。SHA-256 用于检测内容与发布清单是否一致，不是独立代码签名；仓库或发布凭据被攻破时并不能防止恶意更新。自动更新仅替换 EXE，不替换配置文件或源码；未来若增加其他必需文件，应调整更新协议。配置仍保存在 `%LOCALAPPDATA%\BeautiMouseNative`，以保留旧版设置。

### 发布新版本

双击 `Build-Release.cmd`，或在 Windows PowerShell 运行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Prepare-Release.ps1
```

发布脚本从干净源码副本编译 EXE，运行资源与更新模块离线自测，并生成 `release-v0.10.1` 目录（随版本变化），其中包含：

- `CursorAura.exe`：自动更新所需的固定名称资产。
- `latest.json`：由实际 EXE 自动计算 SHA-256 和字节数的发布清单。
- `CursorAura-v0.10.1-portable.zip`：首次安装或手动更新所用便携包，包含 EXE、配置、恢复脚本及许可证。
- `CursorAura-v0.10.1-source.zip`：对应版本的完整源码、构建脚本、资源及第三方授权资料。

在 GitHub 创建正式 Release，标签必须为 `v0.10.1`（对应实际版本），将上述四个文件上传为 Release 资产，而不是仅提交到 Git 仓库。源码中的 `latest.json` 是仅用于检查的模板，**不得代替生成后的正式清单**。下次发布前同步修改 `src/UpdateService.cs` 的版本常量与程序集版本、`src/app.manifest` 及模板中的版本。版本比较使用数字版本号，暂不支持预发布版本。

安装便携包后直接运行 `CursorAura.exe`，不要反复使用旧版源码的构建脚本覆盖已更新的 EXE。

### 验证

`CursorAura.exe --self-test-updates` 不访问网络、不修改光标，返回码 0 表示通过。应在 Windows 可写的测试目录中，以较低版本程序测试正式发布的新版本，验证下载、校验、替换、重启和备份。当前交付已验证全部 104 张 PNG、热点范围和资源格式，并进行了源码和压缩包静态检查，未在 Windows 编译或运行，未验证实际 GitHub Release 下载。

## 主题目录

| 编号 | 主题 | 状态 |
| --- | --- | --- |
| 01–05 | 原创设计 | 内置 |
| 06 | 经典箭头（原创） | 内置；不是微软原版 |
| 07 | Capitaine | 内置，上游深浅 SVG |
| 08 | Adwaita 48.1 | 内置，真实 GNOME 资源 |
| 09 | Breeze | 内置，上游 Breeze / Breeze Light Xcursor |
| 10 | Bibata Modern | 内置，上游 Classic / Ice 配色 |

08 来自本地 Debian adwaita-icon-theme 48.1-1，深色是上游原始图像，浅色是 RGB 反相衍生资源，不是 GNOME 官方浅色主题。保留每张图的热点和透明度；忙碌、后台工作采用第一帧。Windows 备用选择用上游 n-resize 近似映射。预览与实际应用共享同一渲染入口。旧版 07、09 编号恢复为真实开源资源，保留明暗与光晕配置；旧编号 06 保留但明确标为原创。

### 开源资源来源与再生成

07 Capitaine：使用用户提供的 `capitaine-cursors-master.zip` 中上游 dark/light SVG 和 `.spec` 热点，按 4 倍渲染到 96 px。精确选择、调整大小、移动等均采用上游形状；忙碌与后台工作采用 00 帧。

09 Breeze：使用用户提供的 `breeze-master.zip` 中 `Breeze` 与 `Breeze_Light` 的已生成 Xcursor，读取最接近 96 的规格（该版本最大 nominal size 为 72，实际画布 96 px），保留原始热点与透明度。

10 Bibata Modern：使用用户提供的 `Bibata_Cursor-main.zip` 中 Modern SVG，按 `render.json` 应用上游 Classic/Ice 配色，使用 `configs/normal/win_rg.build.toml` 的 Windows 角色及热点，将 256 px 基准坐标缩放至 128 px 并取整。备用选择和不可用使用上游 Windows 的 right_ptr 和 circle，而不是自行重绘。忙碌与后台工作使用 01 帧。

原始素材、授权文本、上游配置和逐帧来源及 SHA-256 清单位于 `third_party/`；对应资源包和许可位于 `assets/`，编译进 EXE。原始 ZIP 未包含 Git commit 标识，使用 ZIP SHA-256 标识快照。08 保持 v0.9.0 的原始数据。`docs/upstream-preview.png` 由实际嵌入资源生成，不是软件实机截图。

开发时如需从原始 ZIP 重新生成 07、09、10，安装 Python 3.11+、Pillow、Inkscape（PATH 中可调用），运行：

```sh
python tools/import_upstream.py /path/to/capitaine-cursors-master.zip /path/to/breeze-master.zip /path/to/Bibata_Cursor-main.zip
python tools/verify_asset_packs.py
```

Windows 日常编译不需要 Python 或 Inkscape，已生成的 `.bin` 即可直接使用。保留 `tools/import_xcursor.py` 以便以后扩展 Xcursor 导入。`--self-test-assets` 检查 10 个家族和全部 260 种组合的绘制与热点（Windows 下执行）；Linux 验证脚本仅验证 104 张资源图像与元数据。

### 许可与公开发布

- Capitaine：LGPL-3.0-or-later，附原始 COPYING。
- Breeze：上游 cursor 目录同时附 COPYING（GPLv2）和 COPYING-ICONS（LGPLv3+ 的 artwork 说明）；保留两份声明和 AUTHORS，公开发布前确认具体光标素材适用条款。
- Bibata：上游 GPL-3.0 许可证。保留素材、配色、热点配置与转换工具。
- Adwaita：沿用 08-notice.txt 中上游许可和衍生说明。

资源嵌入 EXE 不免除再分发义务。公开发布前需要确认 CursorAura 的整体授权与各素材的兼容性，并随 Release 提供相应源码、许可证、修改说明及适用的重新组合/替换条件；不得把所有第三方素材标成自己的原创。CursorAura 自身原创源码、脚本及原创资源采用 MIT（见根目录 `LICENSE`）；第三方资源不在 MIT 授权范围内（见 `NOTICE`）。包含第三方素材的完整二进制发行物并非当然仅受 MIT 约束，尚未完成正式发布的法律合规审查。请保留 `third_party/`、`assets/*-notice.txt`、转换脚本并公开对应版本源码。

## 资源和限制

- 10 个形状家族 × 2 种明暗配色 × 13 种类型 = 260 种可选组合（部分指针角色共享几何）。类型：普通选择、文本选择、忙碌、精确选择、备用选择、两种对角缩放、水平缩放、垂直缩放、移动、不可用、链接选择、后台工作。
- 忙碌与后台工作为静态指针，不包含动画。某些应用自行加载的指针，以及不在 SetSystemCursor 文档列表内的指针，不保证改变。
- 光标画布默认 512 px；如果裁切或移动不流畅，尝试 256 或 384 px。大尺寸驱动兼容性尚需实测。
- 配置位于 `%LOCALAPPDATA%\BeautiMouseNative\settings.xml`，兼容 v2/v3 配置。新版保存稳定的 family 和 variant 字段。旧柔和圆角迁移为圆角深色，经典浅色迁移为 Windows Classic 浅色，几何深色迁移为锐角几何深色，薄荷描边迁移为切面深色（旧薄荷描边配色不再保留）。自动应用使用同一个当前用户 Run 项 `BeautiMouseNative`，没有服务或任务计划。若此前已启用自动应用，正常启动新版会尝试刷新启动路径；也可重新应用或重新勾选设置。
- 修改当前登录会话的光标，不修改 Windows 指针主题文件；重启或主题变更可能重置。关闭窗口放弃未应用的修改。

## 开发与验证

```text
src/          C# 应用源码与 Windows manifest
assets/       编译用光标资源包及授权说明
third_party/  上游源码、许可证与来源记录
tools/        资源转换和验证工具
docs/         资源预览图片
LICENSE       MIT（仅原创部分）
NOTICE        第三方授权范围说明
```

构建、发布脚本及运行时配置保留在根目录；编译生成的 EXE 也仍位于根目录。此次仅整理源码结构和授权文件，应用版本保持 0.10.1。

`src/AppSettingsPage.cs` 提供自启动与更新设置；`src/UpdateService.cs` 提供 GitHub 版本检查与下载校验；`src/UpdateInstaller.cs` 提供一次性替换和备份逻辑；`Prepare-Release.ps1` 生成发布资产；`src/GalleryPage.cs` 提供编号主题目录、深浅对比和主题选择；`src/Themes.cs` 保存主题索引与原创矢量轮廓；`src/CursorAssets.cs` 读取嵌入的图片与热点；`src/CombinedCursor.cs` 将图形和柔光合成为原生光标。`build.ps1` 也可以编译。

- `--apply-saved`：应用保存的设置后退出；错误记录到配置目录 `last-apply-error.txt`。
- `--restore`：恢复系统主题并关闭自动应用。
- `--self-test`：原有普通箭头的原生创建、离屏渲染、恢复及资源循环测试，另检查所有可用组合能否创建且热点有效；不会安装其他类型。
- `Verify-Exit.ps1`：先在 UI 应用一次再关闭窗口，脚本将启动独立进程应用后退出，再检查保存配置对应的系统指针尺寸与热点。它会保留应用的光标；尺寸与热点一致不代表像素内容或实际显示完全一致。
- 实机建议：打开主题预览，验证各编号、深浅卡片、13 种角色切换、标签切换、双向选择同步以及仅在点击应用后替换光标的行为；切换所有可用主题编号，确认各变体的热点符合原资源；在文本框、超链接、窗口边缘验证指针切换；关闭窗口后确认进程退出和光标保留；恢复主题。

本次在 Linux 环境修改源码，未运行 Windows 编译器、Win32 API 或新版界面。交付源码与构建脚本，无预编译 EXE。测试脚本附带但未执行。

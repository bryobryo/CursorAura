# 主题与资源来源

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

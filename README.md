# S44 汉化补丁 v5.0

Squad 44 中文汉化补丁的一键安装器：**汉化文本 + CJK 字体 + PAK 仓库压缩**，单个 exe 双击即用。

> **可选「仓库压缩」：全量压缩约可释放 46 GB 磁盘空间；压缩后的 PAK 仍由游戏正常读取，对游戏运行几乎没有影响。**
>
> 开启备份时原始 PAK 暂存于 `Paks\_original_uncompressed`；确认游戏正常后删除备份目录即可收回空间。

当前版本：**v5.0**（2026-12-13）  
发布文件：[Squad44-CN-Patch-v5.0.exe](https://github.com/GT730/s44-cn-patch/releases/download/v5.0/Squad44-CN-Patch-v5.0.exe) — 112,059,768 B  
SHA-256：`C19D3B870477214DA4106690B8C2BF02A3539F9649CA3B21D637E09989DE0BD4`

## 功能

- 自动定位 Steam 版 Squad 44 的 Paks 目录，也可手动选目录
- 一键安装 **汉化文本补丁**（pakchunk999）和 **CJK 字体包**（pakchunk998）
- 可选 **仓库压缩**：Zlib 重压缩游戏 PAK，全量约可释放 **46 GB** 空间；压缩后正常读取，对游戏运行几乎没有影响；支持备份、取消、续跑与一键还原
- 安装记录、压缩日志、空间预检；游戏运行中会拦截
- 深浅色自动主题、Win11 风格圆角、Mica 材质、高 DPI 适配
- 汉化文本支持在线更新（启动时检查服务器 manifest）
- 可单独还原汉化、还原压缩，不改游戏可执行文件

## 安装使用

1. 完全退出游戏（包括后台进程）。
2. 运行 [Release v5.0](https://github.com/GT730/s44-cn-patch/releases/tag/v5.0) 里的 `Squad44-CN-Patch-v5.0.exe`（本地构建产物名仍为 `Squad44汉化补丁_v5.0_一键安装_压缩.exe`）。
3. 确认自动找到的 Paks 目录；找不到就点「更改目录」，选游戏根目录 / PostScriptum / Content / Paks 任意一层。
4. 勾选「汉化文本补丁」「CJK 字体包」和可选的「仓库压缩」，点「开始」。
5. 重启游戏生效。

**压缩前务必确认已关闭游戏并勾选「压缩前备份原 pak」。** 完整步骤、熔断/还原/卸载、日志和 FAQ 见 [中文使用说明](docs/Squad44汉化补丁_v5.0_使用说明.txt)。

## 源码结构（v5.0）

```text
Installer.cs            WinForms 安装器：界面、更新检查、汉化/字体安装、任务编排
CompressEngine.cs        PAK 仓库压缩引擎（UnrealPak + Zlib，64KB 块，备份/续跑/校验）
app.ico / app.manifest  图标与 Win32 manifest
build_v50.ps1           csc 编译 stub → 追加 CNPDATA2 资源包 → 生成单文件 exe
pakchunk999-...pak      汉化文本（7.9 MB）
pakchunk998-...pak      CJK 字体包（92.3 MB）
tools/unrealpak/        UnrealPak 工具链（16 个文件）
docs/                   使用说明
```

构建环境：Windows + .NET Framework 4.8（系统自带 `csc.exe`）+ PowerShell。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build_v50.ps1
```

构建输出为项目根目录的 `Squad44汉化补丁_v5.0_一键安装_压缩.exe`。脚本不再包含自动上架到个人网盘的步骤；需要发布时请自行复制产物。

## 在线更新

安装器启动后会请求一个 `manifest.json` 检查汉化文本更新；地址和下载逻辑在 `Installer.cs` 的 `ManifestUrl` 及附近代码。若你是二次部署，请把地址改成自己的发布源。

## 许可与声明

- 安装器与压缩引擎源码以 [MIT](LICENSE) 发布。
- `pakchunk998` / `pakchunk999` 和其中字体、文本资源仅用于 Squad 44 社区汉化补丁；不声称拥有游戏原有内容的版权。
- `tools/unrealpak/` 来自 Unreal Engine 4 工具链，版权归 Epic Games 及其许可方，不适用 MIT；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
- 本项目与 Squad 44 的开发商、发行商无关，属于非官方社区补丁。

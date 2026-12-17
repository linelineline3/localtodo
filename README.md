<h1 align="center">Todo</h1>

<p align="center">
  <b>轻量、专注的 Windows 桌面待办应用</b><br>
  纯本地存储，支持中文 / English 与自定义主题
</p>

<p align="center">
  <a href="./README.md"><img src="https://img.shields.io/badge/%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87-5B7CFA?style=flat-square" alt="简体中文"></a>
  <a href="./README_EN.md"><img src="https://img.shields.io/badge/English-E2E8F3?style=flat-square" alt="English"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-2.0.0-5B7CFA?style=flat-square" alt="Version">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-2EA44F?style=flat-square" alt="Platform">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square" alt=".NET">
  <img src="https://img.shields.io/badge/license-PolyForm%20Noncommercial-D93F45?style=flat-square" alt="License">
</p>

<p align="center">
  <a href="#功能特性">功能特性</a> ·
  <a href="#主题外观">主题外观</a> ·
  <a href="#下载">下载</a> ·
  <a href="#快捷键">快捷键</a> ·
  <a href="#开发与构建">开发与构建</a> ·
  <a href="#授权">授权</a>
</p>

<p align="center">
  <img src="docs/preview-zh.png" alt="Todo 主界面" width="880">
</p>

---

## 功能特性

- **双语界面**：跟随系统 / 简体中文 / English，切换立即生效，无需重启
- **智能清单与自定义清单**：今天 / 重要 / 计划中 / 全部任务 / 已完成，支持新建、重命名和删除清单
- **任务管理**：快速添加、勾选完成、笔记、到期日、优先级与所属清单
- **子任务 / 检查清单**：拆分长任务、单独设置优先级、显示完成进度，支持从笔记一键生成
- **图片附件**：多选上传、拖拽或 `Ctrl + V` 粘贴；卡片显示封面与数量，详情页画廊，支持全屏预览
- **卡片快速编辑**：直接在卡片上调整日期、优先级、清单与子任务进度
- **Markdown 导入 / 导出**：图片以 base64 内嵌，可同时另存原图；导入采用合并方式，不覆盖现有任务
- **本地自动保存**：每次修改即时写入磁盘；可在设置中切换数据保存文件夹
- **界面语言、外观主题和数据位置**统一放在侧边栏「设置」中

## 主题外观

支持 **跟随系统 / 浅色 / 深色 / 中国红 / 图片主题**，默认跟随系统并实时切换。

选择图片主题后，可自由拖动选区或四角，决定图片铺满窗口时显示的区域——横图、竖图都能得到合适构图。应用会自动提取壁纸的主强调色，按钮、选中态、进度条和卡片透明度会随主题或壁纸动态调整。

<p align="center">
  <img src="docs/settings-zh.png" alt="设置：界面语言与外观主题" width="820">
</p>

<p align="center">
  <img src="docs/wallpaper-crop-zh.png" alt="图片主题：选择显示区域" width="820">
</p>

## 下载

前往 [Releases](https://github.com/linelineline3/localtodo/releases/latest) 下载最新版本：

- `Todo-2.0.0-win-x64.exe`：Windows 10 / 11 x64 单文件版，已自带 .NET 运行时，无需安装
- 首次运行若出现 SmartScreen 提示，选择「仍要运行」即可
- 程序未做代码签名；数据默认保存在 `%APPDATA%\TodoApp`

### 2.0.0 更新说明

1. 支持英语。
2. 支持自定义主题功能。
3. 其余细节优化。

## 快捷键

| 快捷键 | 作用 |
| --- | --- |
| `Enter` | 在添加框内创建任务 / 确认弹窗 |
| `Ctrl + N` | 聚焦添加任务输入框 |
| `Ctrl + F` | 聚焦搜索框 |
| `Ctrl + V` | 文本框中粘贴文本；点击图片附件区域后粘贴剪贴板图片 |
| `←` / `→` | 图片预览时切换上一张 / 下一张 |
| `Esc` | 关闭图片预览、日历或取消弹窗 |

## 数据位置

默认保存在 `%APPDATA%\TodoApp`：

```text
%APPDATA%\TodoApp\
├─ data.json     # 清单与任务数据
├─ images\       # 上传的图片附件
├─ theme\        # 图片主题裁剪后的壁纸（在配置目录中）
├─ error.log     # 仅发生异常时生成
└─ settings.json # 数据目录、语言与主题设置
```

在「设置」中可切换数据文件夹：空文件夹会复制现有数据，已有 Todo 数据的文件夹则直接加载，重启后生效。首次启动会生成示例清单和任务，可直接删除。

## 开发与构建

使用 **.NET 10 + WPF**，纯手写界面、无第三方 UI 依赖。

```powershell
# 本地运行
dotnet run

# 编译 Release
dotnet build -c Release

# 打包 Windows x64 单文件 exe（自包含 .NET 运行时）
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist
```

产物为 `dist\todo.exe`，首次启动解压运行时可能需要几秒。调试时可设置 `TODOAPP_DATA_DIR` 指定独立数据目录，或设置 `TODOAPP_CONFIG_DIR` 指定配置目录，避免影响日常数据。

## 授权

本项目采用 [PolyForm Noncommercial License 1.0.0](LICENSE)，属于源码公开（source-available），并非 OSI 认可的开源协议。

- **个人及非商业用途免费**：个人学习、业余项目等非商业用途可自由使用、修改和分发，分发时需保留版权声明与协议文本。
- **商业用途需授权**：在公司或商业项目中使用、集成到商业产品、提供收费服务等，需另行获得商业授权，请联系 `minor_ant@163.com`。
- 协议包含专利许可与专利防御条款，完整条款以 [LICENSE](LICENSE) 为准。

<p align="center">
  <a href="#todo">回到顶部 ↑</a>
</p>
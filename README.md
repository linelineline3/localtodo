# Todo · 本地待办 / Local To-Do

一款轻量的 Windows 桌面待办应用，支持简体中文与 English。使用 **.NET 10 + WPF** 纯手写界面，无任何第三方 UI 依赖，打包为单文件 exe。

A lightweight Windows desktop to-do app with Simplified Chinese and English UI support. Built with **.NET 10 + WPF** and hand-written UI, with no third-party UI dependencies, packaged as a single-file executable.

[简体中文](#简体中文) | [English](#english)

> 当前版本：**2.0.0**  
> Current version: **2.0.0**

### 2.0.0 更新说明

1. 支持英语。
2. 支持自定义主题功能。
3. 其余细节优化。

### 2.0.0 Release Notes

1. English support.
2. Custom theme support.
3. Other detail improvements.

![全部任务视图](docs/preview-all.png)

![任务详情与图片附件](docs/preview-detail.png)

![子任务清单与完成进度](docs/subtasks.png)

![子任务全部完成后的提示](docs/subtask-complete.png)

---

## 简体中文

### 功能

- **智能清单**：今天 / 重要 / 计划中 / 全部任务 / 已完成，实时数量角标
- **自定义清单**：新建、重命名、删除（自绘右键菜单），自动分配配色
- **任务管理**：Enter 快速添加、勾选完成、标题、笔记、删除；“删除任务”按钮固定在详情面板顶部右上角，不用滚到底部
- **子任务 / 检查清单**：把一天做不完的长任务拆成可单独勾选的小项；支持手动添加、编辑、删除，或把笔记里的编号行、每行一项、分号分隔内容一键转成子任务；任务卡片显示 `1/4` 进度，详情标题旁的进度标签保持紧凑不撑高；每个子任务可单独设置高 / 中 / 低 / 无优先级；点开子任务标题后再勾选，也会正常显示灰色删除线；全部子项完成后会询问是否同步完成主任务；勾选主任务完成时会把所有子任务一并标记完成，反过来取消主任务完成则把所有子任务恢复为未完成
- **到期日**：快捷「今天 / 明天 / 下周」+ 自绘月历选择；未完成任务按天数提示逾期，已完成任务只显示日期、不再标红逾期
- **优先级**：无 / 低 / 中 / 高，详情里的四项选择器分别用灰、蓝、橙、红区分；任务卡片和子任务也会以同色小旗帜显示
- **卡片快速编辑**：卡片上的日期、优先级、清单、图片数量、子任务进度都可直接点击；无日期 / 无优先级时，悬停或选中卡片会出现 `+ 日期` / `+ 优先级` 入口，不必先打开任务详情
- **图片附件**（重点）：
  - 「添加图片」多选上传、把图片文件拖进详情面板，或点击“图片附件”区域后直接 `Ctrl + V` 粘贴剪贴板图片
  - 兼容部分应用只提供 24 位 DIB 的剪贴板图片，自动补全透明通道，避免粘贴后显示为空白
  - 任务卡片显示封面缩略图与图片数量，**点击缩略图直接看大图**
  - 详情页九宫格式画廊，悬停显示删除按钮，删除按钮与预览关闭按钮都有红色悬停反馈
  - 全屏预览支持左右切换、页码计数，点击空白处或 Esc 关闭
  - 支持 JPG / PNG / BMP / GIF / TIFF / TIF
- **Markdown 导入 / 导出**：
  - 图片会压缩后以 base64 嵌入，单个 `.md` 文件即可查看，不再丢图
  - 导出时可选择同时把原图另存到指定目录，适合需要保留原始画质的场景
  - 导入支持恢复图片、清单、完成状态、到期日、优先级、笔记与子任务
  - 导入采用合并方式，不会删除已有任务；缺失的清单会自动创建
- **搜索**：输入即搜，跨全部清单查找标题与笔记
- **数据位置设置**：侧边栏「设置」可选择数据保存文件夹；新文件夹为空时会复制 `data.json` 和 `images`，已有 Todo 数据则直接加载，重启后生效
- **界面语言**：侧边栏「设置」中可选择「跟随系统 / 简体中文 / English」，切换后立即生效、无需重启；界面文案、日期格式、优先级名称、对话框、示例数据以及 Markdown 导入导出（中英文元信息键互相兼容）都会跟随语言变化
- **外观主题**：侧边栏「设置」中可选择「跟随系统 / 浅色 / 深色 / 中国红 / 图片主题」，默认跟随系统，切换后立即生效、无需重启；选择「图片主题」时会提示选择壁纸，选图后可拖动选区或四角调整要显示的图片区域，已选图片后再次点击「图片主题」即可更换；壁纸整窗铺满，自动从壁纸提取主强调色，按钮、选中态、进度条、卡片透明度等配色随主题/壁纸动态变化；跟随系统时监听 Windows 应用深浅色变化；每次更换壁纸都会刷新配色与画面；壁纸会复制到配置目录的 `theme` 文件夹，图片丢失时自动回退浅色并给出提示
- **本地自动保存**：任何修改即时落盘，关闭窗口不丢失
- **体验细节**：自定义无边框标题栏、Win11 圆角窗口、今日进度条、单实例运行、异常自动写日志；复制走独立剪贴板通道，复制后切换、粘贴到笔记/子任务不再卡顿
- **统一视觉**：删除确认、异常提示、清单菜单、日期选择均为自绘界面；仅选择导入/导出文件、更改数据文件夹时使用系统文件/文件夹对话框

### 快捷键

| 快捷键 | 作用 |
| --- | --- |
| `Enter` | 在添加框内创建任务 / 确认弹窗 |
| `Ctrl + N` | 聚焦添加任务输入框 |
| `Ctrl + F` | 聚焦搜索框 |
| `Ctrl + V` | 文字输入框内正常粘贴文本；点击“图片附件”区域后，把剪贴板图片粘贴为当前任务图片 |
| `←` / `→` | 图片预览时切换上一张 / 下一张 |
| `Esc` | 关闭图片预览 / 日历弹窗 / 取消确认弹窗 |

### 目录结构

```
todo/
├─ App.xaml / App.xaml.cs        # 启动、单实例、全局异常
├─ MainWindow.xaml / .cs         # 主界面与交互逻辑
├─ Models/
│  ├─ TodoItem.cs                # 任务模型（含子任务集合与进度）
│  ├─ SubTask.cs                 # 子任务 / 检查清单模型
│  └─ TodoList.cs                # 清单模型
├─ Services/
│  ├─ AppStore.cs                # JSON 持久化、图片导入、首次示例数据
│  ├─ AppSettings.cs             # 数据目录、语言与主题配置
│  ├─ Localization.cs            # 中英文文案字典与 XAML 本地化扩展
│  ├─ ThemeManager.cs            # 主题解析、壁纸取色/裁剪保存、动态资源与系统主题监听
│  ├─ ThemePalette.g.cs          # XAML 动态主题颜色键列表
│  ├─ DataDirectoryService.cs    # 数据目录切换与复制
│  ├─ ImageCompressor.cs         # 图片压缩与 base64 data URI
│  └─ MarkdownService.cs         # Markdown 导出、解析与原图另存
├─ Converters/
│  └─ Converters.cs              # 日期/优先级/图片等值转换器
├─ Themes/
│  └─ Theme.xaml                 # 配色、控件样式、圆角与图标
├─ Dialogs/
│  ├─ InputDialog.xaml(.cs)      # 新建/重命名清单弹窗
│  ├─ ConfirmDialog.xaml(.cs)    # 自绘确认 / 提示弹窗
│  ├─ WallpaperCropDialog.xaml(.cs) # 壁纸显示区域选择弹窗
│  └─ SettingsDialog.xaml(.cs)   # 数据保存位置、界面语言与外观主题设置
├─ Assets/
│  ├─ app.ico                    # 应用图标
│  └─ sample.jpg                 # 首次启动的示例图片附件
└─ dist/todo.exe                 # 已打包的单文件程序
```

### 开发与构建

```powershell
# 本地运行
dotnet run

# 编译 Release
dotnet build -c Release

# 打包单文件 exe（自带 .NET 运行时，目标机器无需安装环境）
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist
```

产物：`dist\todo.exe`（约 60 MB）。首次启动解压运行时，可能需要几秒。

> 调试时可通过环境变量 `TODOAPP_DATA_DIR` 指定独立的数据目录，避免影响日常使用的数据。

> 也可以设置 `TODOAPP_CONFIG_DIR` 指定配置文件目录，便于测试或便携使用。

> 未做代码签名，部分机器首次运行可能出现 SmartScreen 提示，选择「仍要运行」即可。

### Markdown 格式

![Markdown 导入导出](docs/markdown-menu.png)

![导出图片选项](docs/export-options.png)

导出的文件可以直接用任意 Markdown 编辑器查看和修改，再导回 Todo。图片会压缩到约 300 KB 后以 base64 内嵌，因此单个 `.md` 文件就能带走图片；图片多时文件会相应变大。

```markdown
## 工作

- [ ] 写周报
  - 到期：2026-12-20
  - 优先级：高
  > 第一行笔记
  > 第二行笔记
    - [ ] 收集本周数据
      - 优先级：高
    - [x] 写完初稿
  ![图片](data:image/jpeg;base64,...)

- [x] 已完成的任务
  - 完成：2026-12-09 18:00
```

- `## 标题` 作为清单名，任务会归入对应清单（不存在则自动创建）
- `- [ ]` 为未完成，`- [x]` 为已完成
- 可选元信息：`到期`、`优先级`、`创建`、`完成`
- `> ` 开头的行会作为任务笔记
- 任务下缩进 4 个空格的 `- [ ]` / `- [x]` 会作为子任务，子任务完成状态会一起写出和恢复；子任务也支持在其下方再缩进 6 空格写 `- 优先级：高/中/低`（无优先级不写）
- 详情页「从笔记生成」支持三种写法：`1、/1./1)/一、` 编号行、每行一项、分号分隔；原笔记会完整保留，方便对照和撤销
- 图片行使用标准的 `![说明](data:image/...;base64,...)`，导入时会自动还原到图片附件
- 导出时选择「同时导出原图」，原图会保存到所选目录下的 `文件名-原图` 子文件夹

### 数据存放位置

默认保存在：

```
%APPDATA%\TodoApp\
├─ data.json     # 清单与任务数据
├─ images\       # 上传的图片（文件名随机化，删除任务时同步清理）
├─ theme\        # 图片主题裁剪后的壁纸文件
├─ error.log     # 仅发生异常时生成
└─ settings.json # 保存数据目录、语言或主题设置后生成
```

在侧边栏「设置」中可以选择其他文件夹。新文件夹为空时，会复制现有的 `data.json` 和 `images`，原文件夹保留；如果新文件夹里已有 Todo 数据，则直接加载其中的任务，不会覆盖。复制或切换完成后应用会自动重启，加载新位置的数据。同一设置窗口也可切换界面语言（跟随系统 / 简体中文 / English）或外观主题（跟随系统 / 浅色 / 深色 / 中国红 / 图片主题），选择后立即切换生效，无需重启。

![数据保存位置设置](docs/settings.png)

首次启动会生成「工作 / 生活」两个示例清单和 4 个示例任务（其中一个带示例图片），可以直接删除，不会影响使用。

### 授权

本项目采用 [PolyForm Noncommercial License 1.0.0](LICENSE)，属于源码公开（source-available），并非 OSI 认可的开源协议。

- **个人及非商业用途免费**：个人学习、娱乐、业余项目等非商业用途可自由使用、修改和分发，分发时需保留版权声明与协议文本。
- **商业用途需授权**：在公司或商业项目中使用、集成到商业产品或提供收费服务等商业用途，需另行获得商业授权，请联系 minor_ant@163.com。
- 协议包含专利许可与专利防御条款，完整条款以 [LICENSE](LICENSE) 文件为准。

---

## English

### Features

- **Smart lists**: Today / Important / Planned / All Tasks / Completed, with live count badges
- **Custom lists**: Create, rename, and delete lists through a custom context menu, with automatic color assignment
- **Task management**: Quick add with Enter, complete checkbox, title, notes, and delete; the Delete Task button is fixed at the top-right of the details panel so you don't have to scroll down
- **Subtasks / checklists**: Split long tasks into individually checkable items; add, edit, and delete manually, or convert numbered lines, one-item-per-line text, or semicolon-separated notes into subtasks in one click; task cards show `1/4` progress and the progress badge next to the detail title stays compact; each subtask can have its own High / Medium / Low / None priority; checking a subtask after opening its title also shows the completed strikethrough correctly; when all subtasks are completed, the app asks whether to complete the main task as well; completing the main task marks all subtasks complete, and un-completing the main task restores all subtasks to incomplete
- **Due dates**: Quick choices for Today / Tomorrow / Next Week plus a custom calendar picker; incomplete tasks show overdue days, while completed tasks only show the date without red overdue styling
- **Priority**: None / Low / Medium / High, shown with gray, blue, orange, and red in the detail selector; task cards and subtasks show matching colored flags
- **Quick card editing**: Click due date, priority, list, image count, or subtask progress directly on a task card; when no due date / priority is set, hovering or selecting a card shows `+ Date` / `+ Priority` shortcuts without opening task details
- **Image attachments**:
  - Add multiple images with Add Image, drag image files into the details panel, or click the Image Attachments area and press `Ctrl + V` to paste an image from the clipboard
  - Handles clipboard images from apps that only provide 24-bit DIB data by filling in the alpha channel automatically
  - Task cards show a cover thumbnail and image count; click a thumbnail to view the full image
  - Nine-grid gallery in the details panel, with delete buttons on hover and red hover feedback on both delete and preview close buttons
  - Fullscreen preview supports previous / next navigation, page counter, and closing by clicking blank space or pressing Esc
  - Supports JPG / PNG / BMP / GIF / TIFF / TIF
- **Markdown import / export**:
  - Images are compressed and embedded as base64 so a single `.md` file remains self-contained
  - Optionally export original images to a separate folder when original quality is needed
  - Import restores images, lists, completion state, due dates, priorities, notes, and subtasks
  - Import merges data without deleting existing tasks; missing lists are created automatically
- **Search**: Search as you type across all lists for titles and notes
- **Data location settings**: Choose the data folder from Settings in the sidebar; if the new folder is empty, `data.json` and `images` are copied to it; if it already contains Todo data, that data is loaded directly; changes take effect after restart
- **Interface language**: Choose Follow System / 简体中文 / English in Settings; changes apply immediately without restart. UI text, date formats, priority names, dialogs, sample data, and Markdown import/export (with bilingual metadata key compatibility) all follow the selected language
- **Appearance themes**: Choose Follow System / Light / Dark / China Red / Image in Settings, with Follow System as the default; changes apply immediately without restart. Choosing Image prompts you to pick a wallpaper, then lets you choose the visible area by dragging the selection or its corners for both portrait and landscape images; click the Image theme button again to replace the wallpaper. The wallpaper fills the whole window and its main accent color is extracted automatically, so buttons, selected states, progress bars, and card transparency adapt to the theme or wallpaper. Follow System listens for Windows app light/dark changes; replacing the wallpaper refreshes colors and visuals; wallpapers are cropped and saved in the `theme` folder under the config directory, with automatic fallback to Light and a notice if the image is missing
- **Local autosave**: Every change is written to disk immediately and survives closing the window
- **Polish details**: Custom frameless title bar, rounded Windows 11 window, today's progress bar, single-instance mode, automatic error logging, and a dedicated clipboard path so copying and pasting into notes or subtasks stays responsive
- **Consistent visuals**: Delete confirmations, error dialogs, list menus, and date pickers are all custom-drawn; system file/folder dialogs are used only when choosing import/export files or changing the data folder

### Keyboard Shortcuts

| Shortcut | Action |
| --- | --- |
| `Enter` | Create a task in the add box / confirm a dialog |
| `Ctrl + N` | Focus the add-task input |
| `Ctrl + F` | Focus the search box |
| `Ctrl + V` | Paste text normally in text fields; after clicking the Image Attachments area, paste a clipboard image as a task image |
| `←` / `→` | Previous / next image in preview |
| `Esc` | Close image preview / calendar popup / cancel a confirmation dialog |

### Project Structure

```
todo/
├─ App.xaml / App.xaml.cs        # Startup, single instance, global exception handling
├─ MainWindow.xaml / .cs         # Main UI and interaction logic
├─ Models/
│  ├─ TodoItem.cs                # Task model (including subtasks and progress)
│  ├─ SubTask.cs                 # Subtask / checklist model
│  └─ TodoList.cs                # List model
├─ Services/
│  ├─ AppStore.cs                # JSON persistence, image import, initial sample data
│  ├─ AppSettings.cs             # Data directory, language, and theme settings
│  ├─ Localization.cs            # Chinese/English dictionary and XAML localization extension
│  ├─ ThemeManager.cs            # Theme resolution, wallpaper color/crop saving, dynamic resources, system theme listener
│  ├─ ThemePalette.g.cs          # Generated XAML dynamic theme color keys
│  ├─ DataDirectoryService.cs    # Data directory switching and copying
│  ├─ ImageCompressor.cs         # Image compression and base64 data URI
│  └─ MarkdownService.cs         # Markdown export, parsing, and original image export
├─ Converters/
│  └─ Converters.cs              # Date / priority / image value converters
├─ Themes/
│  └─ Theme.xaml                 # Palette, control styles, corner radii, and icons
├─ Dialogs/
│  ├─ InputDialog.xaml(.cs)      # Create / rename list dialog
│  ├─ ConfirmDialog.xaml(.cs)    # Custom confirmation / info dialog
│  ├─ WallpaperCropDialog.xaml(.cs) # Wallpaper visible-area selection dialog
│  └─ SettingsDialog.xaml(.cs)   # Data folder, language, and appearance settings
├─ Assets/
│  ├─ app.ico                    # Application icon
│  └─ sample.jpg                 # Sample image attachment for first launch
└─ dist/todo.exe                 # Packaged single-file executable
```

### Development & Build

```powershell
# Run locally
dotnet run

# Build Release
dotnet build -c Release

# Publish a single-file exe (self-contained .NET runtime, no runtime install needed on target machines)
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist
```

Output: `dist\todo.exe` (about 60 MB). The first launch may take a few seconds while the runtime is extracted.

> For debugging, set `TODOAPP_DATA_DIR` to use an isolated data directory without touching your daily data.

> You can also set `TODOAPP_CONFIG_DIR` to use a separate config directory for testing or portable use.

> The executable is not code-signed, so Windows SmartScreen may appear on first run. Choose "Run anyway".

### Markdown Format

![Markdown import and export](docs/markdown-menu.png)

![Export image options](docs/export-options.png)

Exported files can be viewed and edited in any Markdown editor, then imported back into Todo. Images are compressed to about 300 KB and embedded as base64, so a single `.md` file can carry its images; files grow larger when there are many images.

```markdown
## Work

- [ ] Write weekly report
  - Due: 2026-12-20
  - Priority: High
  > First note line
  > Second note line
    - [ ] Collect weekly data
      - Priority: High
    - [x] Finish first draft
  ![Image](data:image/jpeg;base64,...)

- [x] Completed task
  - Completed: 2026-12-09 18:00
```

- `## Heading` is used as the list name; tasks are placed in that list (created automatically if missing)
- `- [ ]` means incomplete and `- [x]` means completed
- Optional metadata: Due (`到期`), Priority (`优先级`), Created (`创建`), Completed (`完成`); Chinese and English metadata keys are both accepted on import
- Lines starting with `> ` become task notes
- `- [ ]` / `- [x]` indented by 4 spaces under a task become subtasks; subtask completion state is written and restored; subtasks can also have a line indented by 6 spaces with `- Priority: High/Medium/Low` (omitted when no priority)
- "Generate from notes" in the details panel supports numbered lines (`1、` / `1.` / `1)` / `一、`), one item per line, and semicolon-separated items; the original notes are kept intact for comparison and undo
- Image lines use standard `![description](data:image/...;base64,...)` and are restored to image attachments on import
- Choosing "Also export original images" saves originals into a `filename-originals` subfolder under the selected directory

### Data Location

Default location:

```
%APPDATA%\TodoApp\
├─ data.json     # Lists and tasks
├─ images\       # Uploaded images (randomized names, cleaned up with task deletion)
├─ theme\        # Cropped wallpaper files for Image theme
├─ error.log     # Created only when an exception occurs
└─ settings.json # Created after saving data folder, language, or theme settings
```

You can choose another folder from Settings in the sidebar. If the new folder is empty, the existing `data.json` and `images` are copied while the original folder is kept. If the new folder already contains Todo data, that data is loaded directly without overwriting it. After copying or switching, the app restarts automatically and loads data from the new location. The same Settings window also switches interface language (Follow System / 简体中文 / English) and appearance theme (Follow System / Light / Dark / China Red / Image); changes apply immediately without restart.

![Data location settings](docs/settings.png)

On first launch, two sample lists (Work / Life) and four sample tasks (one with a sample image) are created. You can delete them safely.

### License

This project uses the [PolyForm Noncommercial License 1.0.0](LICENSE). It is source-available and is not an OSI-approved open-source license.

- **Free for personal and noncommercial use**: You may use, modify, and distribute it for personal study, hobby projects, and other noncommercial purposes, provided the copyright notice and license text are retained when redistributing.
- **Commercial use requires a license**: Use in a company or commercial project, integration into a commercial product, or providing paid services requires a separate commercial license. Contact minor_ant@163.com.
- The license includes patent grant and patent defense clauses. The full terms in the [LICENSE](LICENSE) file prevail.
# 胡闹厨房 2 · DLC 页面优化

**EMC DLC Grid** 把《胡闹厨房 2》的「可下载内容」改成全屏卡片列表。想玩哪张图，直接搜名字。经常和朋友一起玩的内容，可以拖进同一个分组，下次打开就能找到。

**[下载 v2.1.1 安装包](https://github.com/emomc/Overcooked-2-MOD-DLC-Grid/releases/download/v2.1.1/EMC.DlcGrid-2.1.1.zip)**　·　[版本记录](https://github.com/emomc/Overcooked-2-MOD-DLC-Grid/releases)　·　[完整操作说明](使用说明.txt)　·　[反馈问题](https://github.com/emomc/Overcooked-2-MOD-DLC-Grid/issues)

![全屏卡片列表，按分类浏览已安装的关卡、厨师和扩展](docs/images/grid.png)

> 实机截图取自早期版本。v2.1.1 已将「EMC扩展」与「社区扩展」分开，并加入「新建分组」「我的收藏」和「最近查看」。截图里的晴湾冰淇淋店、更多关卡等扩展需另行安装。

## 安装

适用于 Windows 版《胡闹厨房 2》，需要 BepInEx 5。插件可独立使用，无需安装晴湾或 DIYLevel。

1. 退出游戏，下载 **`EMC.DlcGrid-2.1.1.zip`**。GitHub 自动生成的 `Source code` 压缩包仅供开发使用。
2. 在 [OC2ModManager](https://github.com/CH3NGYZ/Overcooked-2-MOD-Manager) 2.6.3 中打开「MOD 安装 → 安装 MOD → 本地文件」，选择完整 ZIP 并应用。
3. 确认管理器中只启用了一份 **EMC DLC Grid**。启动游戏，从主菜单进入「可下载内容」。

手动安装时，将 ZIP 内的 `EMC.DlcGrid` 文件夹解压到游戏目录下的 `BepInEx/plugins/`，最终路径应为 `BepInEx/plugins/EMC.DlcGrid/EMC.DlcGrid.dll`。选择一种安装方式即可。

## 把常玩的内容放到一起

- **搜索**　按 `Ctrl + F` 或 `/`，在当前分类输入中文、英文或别名。找不到时先切回「全部」。
- **分组**　点右上角「新建分组」，输入「周末四人局」等名称。把卡片拖到组名上，标签变黄后松手。同一张卡可以加入多个组。
- **排序**　直接拖动卡片或顶部分类。各分类的卡片顺序互相独立。搜索期间暂停排序，清空关键词即可继续。
- **批量整理**　右键卡片选「批量选择」，勾选多张后一并拖入分组。误操作可用 `Ctrl + Z` 撤销，当前页面最多保留 32 步。
- **隐藏与恢复**　按 `Delete` 隐藏暂时不玩的内容。搜索仍能找到它，也可以按 `M` 打开「查看已隐藏」并恢复。分组和原有位置会保留。

| 搜索「冰淇淋」 | 打开官方 DLC 详情 |
|:---:|:---:|
| [![按关键词筛选晴湾冰淇淋店](docs/images/search.png)](docs/images/search.png) | [![海岛度假保留继续、新游戏和加载游戏入口](docs/images/official.png)](docs/images/official.png) |

点击卡片后，继续、新游戏、加载游戏等操作由对应内容的原有入口提供。插件不会添加或解锁 DLC，也不会改写游戏存档。

## 常用操作

| 操作 | 键鼠 | 手柄 |
| --- | --- | --- |
| 选择卡片 | 方向键或 WASD | 方向键 |
| 打开详情 | 单击、空格或回车 | 确认键 |
| 切换分类 | Tab / Shift + Tab | 肩键 |
| 更多操作 | 右键卡片或 M | 上方面键 |
| 返回 | Esc 或右键空白处 | 取消键 |

按 `F` 收藏或取消收藏。按 `R` 从当前结果中随机选中一张未隐藏的卡片，确认后才会打开。

## 设置和升级

分组、排序、收藏、隐藏和最近查看记录保存在本机 `BepInEx/config/EMC.DlcGrid.layout`，上一份备份为 `EMC.DlcGrid.layout.bak`。从 2.0.0 或 2.1.0 升级时可以沿用这些设置。停用插件并重启游戏即可恢复原菜单。

**v2.1.1** 修复切换卡片后详情移出屏幕的问题。若详情仍无法正常显示，插件会退回列表，避免停留在空白页。

## 从源码构建

在 Windows 上准备 .NET Framework 4.x 编译器和已安装 BepInEx 5 的游戏。仓库不包含游戏程序集。打开 PowerShell，在仓库根目录运行以下命令，将路径换成本机的游戏安装目录。

```powershell
.\package.ps1 -Game 'D:\Steam\steamapps\common\Overcooked! 2'
```

`package.ps1` 会调用 `build.ps1`，运行布局、分类、模拟输入及卡片切换测试，再编译插件并校验 ZIP 内的 DLL。只需构建和测试时，单独运行 `build.ps1` 并传入相同的 `-Game` 参数。

| 位置 | 内容 |
| --- | --- |
| [src/](src/) | 插件入口、卡片浏览、分组与本地设置 |
| [tests/](tests/) | 测试用例和模拟界面 |
| `dist/BepInEx/plugins/EMC.DlcGrid/` | 本地编译生成的 DLL |
| `发布/` | 可导入管理器的 ZIP |

遇到问题时，请在 [Issues](https://github.com/emomc/Overcooked-2-MOD-DLC-Grid/issues) 中附上插件版本、操作步骤、相关截图及日志片段。请先遮盖账号、个人路径等隐私信息。

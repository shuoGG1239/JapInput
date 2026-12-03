# Jap Input

罗马音转日文假名（平假名 / 片假名）的小工具。

> 最初用 PyQt5 实现，现已迁移到 **.NET 8 + WPF**。旧的 Python 源码保留在 git 历史中。

## 效果

![japInput_show.gif](https://i.loli.net/2019/02/01/5c53efcfb4628.gif)

## 使用

* 无需联网，单文件 exe 可独立运行
* 输入规则与主流日文输入法基本一致，例外：长音符用 `yy`
* 举例

```text
ka か
wa わ
i  い
lo ぉ (小お)
le ぇ (小え)
nn ん
yy ー
```

### 操作

| 操作 | 说明 |
| --- | --- |
| 直接输入 | 罗马音自动转成当前类型的假名（平 / 片） |
| `↓` | 进入候选列表并选中第一项 |
| `↑`（列表首项时） | 回到输入框 |
| `Enter` / 鼠标点击 | 采纳选中候选，并把输出类型同步为该候选的类型 |
| `Esc` | 收起候选列表 |
| `ア` / `あ` 按钮 | 平假名 ⇄ 片假名切换（已输入内容一起转换） |
| `⊙` 按钮 | 窗口置顶开关 |
| 拖动空白处 | 移动窗口 |
| `－` / `×` | 最小化 / 关闭 |

## 构建

需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)。

```powershell
# 开发运行（产物直接输出到 .\bin\）
dotnet run
# 或双击 run.bat

# 发布单文件 exe（自包含，无需装运行时）
# 输出 publish\JapInput.exe
.\publish.bat
```

编译产物统一落在 `.\bin\`，不再有 `Debug\net8.0-windows\` 这样的多级子目录；
发布过程走 `obj\publish-build\` 中转，不会污染 `bin`。

## 项目结构

```text
JapInput/
├── JapInput.sln / JapInput.csproj
├── App.xaml (.cs)            应用入口与主题色
├── MainWindow.xaml (.cs)     UI 与交互逻辑
├── Core/KanaConverter.cs     罗马音 ⇄ 假名转换（核心）
├── tool/
│   ├── jp.data               "假名 = 罗马音" 表 (278 条)
│   └── hira_kake.data        "平假名 片假名" 对照表
├── assert/shuoGG_re.ico      图标
├── run.bat                   开发运行
└── publish.bat               打单文件 exe
```

`tool/*.data` 由项目作为**嵌入资源**编译进去，所以发布的 exe 是真正单文件、零依赖的。

## 实现说明

* `KanaConverter` 逐行解析数据表，行为与原 `jap_dict.py` 严格一致：
  同一罗马音重复录入时后者覆盖前者；判断假名用 `U+0800..U+4E00` 区间。
* 转换逻辑与 PyQt 版做过逐条比对：全部 278 条罗马音 + 80 条混合输入用例，输出 **0 差异**。
* UI 用 WPF 的 `WindowStyle=None` + `AllowsTransparency=True` 实现无边框悬浮窗口，
  样式（圆角、配色、悬停/选中效果）对应原 `style.qss`。

## 代码

* [https://github.com/shuoGG1239/JapInput](https://github.com/shuoGG1239/JapInput)

## 吐槽

* 理想状况是想做一个日文输入法, 奈何假名转汉字那块不知怎么搞定, 不知是否有什么离线库或者免费的api可以用?

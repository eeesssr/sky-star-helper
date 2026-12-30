# 光遇徽章助手（Sky STAR Helper）

《光·遇》STAR 徽章的 Windows 本地管理工具。C# / .NET 10 / WPF 。

⚠️⚠️⚠️徽章使用功能依靠内存读写，会修改游戏数据，存在封号风险，请自行判断是否使用。⚠️⚠️⚠️

## 修复分支说明

`fix/badge-data-safety` 基于上游 [`0787c5b`](https://github.com/LianYu-Ya/sky-star-helper/commit/0787c5be34b296a567254aaf791fe4c467b95b1a)，优先处理徽章丢失、误覆盖和误操作。可直接查看[修复提交 `9d713cd`](https://github.com/eeesssr/sky-star-helper/commit/9d713cd2afcabb2fde06bee29fc9d73e1a60bae9)。本次改动保留原有数据目录和文件格式，未修改 `sky_hook.dll`。

### 数据保存与恢复

| 触发场景 | 修复后的行为 |
| --- | --- |
| `badges.txt` 被占用、损坏或末尾记录不完整 | 保留上次成功载入的列表，暂停写入并自动重试，避免把空列表写回原文件或误用工作目录下的同名文件。 |
| 编辑期间，其他程序改写了徽章或分组文件 | 保存前比对磁盘内容，发现冲突就取消覆盖。若列表已重新载入，旧编辑窗口会提示重新打开徽章。 |
| 删除时无法写入“最近删除” | 先保存恢复副本，再更新主列表。副本写入失败时保留原徽章、顺序、分组和快捷键。 |
| 在“最近删除”中彻底删除已编辑过的徽章 | 同步清理该徽章的历史版本，避免旧链接残留在历史记录中。 |
| 切换到已有分组的数据目录 | 重新载入目标目录的分组并清空旧选择，防止下一次保存把旧目录的分组写入新目录。 |
| 多选属于不同分组的徽章，打开“放入分组”后直接确认 | 用横线表示部分选中。保持横线的分组会保留每枚徽章原来的归属。 |

### 快捷键、导入与预览

| 功能 | 具体改动 |
| --- | --- |
| 数字快捷键 | 区分主键盘和小键盘的 0–9。修复 `Ctrl+3` 被解析成 `Ctrl+Tab`、`Ctrl+Num1` 无法识别等问题。 |
| 链接与名称 | 新增、编辑和批量导入统一检查主机名及非空的 `s` 参数，允许参数换序。重新打开存档后保留“《晨岛》”等名称中的标点。 |
| 冷却与定时 | 冷却计时不再依赖按钮动画结束。修复操作在暂停期间完成后，恢复定时却一直不触发的问题。 |
| 调试模式 | 使用徽章时只在本地预览动画和计时，预览次数不写入使用记录。**编辑、分组和删除仍会保存。** |
| 诊断与日志 | “只读诊断”仅检查状态，不再尝试加载模块或导出内存。助手显示和复制日志时会隐藏链接，原始日志文件保持不变。 |

### 如何复测

在 Windows x64 上安装 .NET 10 SDK 后，从仓库根目录运行[回归测试](tests/SkyBadge.Tests/Program.cs)。

```powershell
dotnet run --project tests/SkyBadge.Tests -c Release
```

修复提交的 62 项检查均已通过，成功时最后一行显示 `Passed 62 checks`。测试使用临时目录和示例链接，覆盖文件锁、写入冲突、删除恢复、分组、快捷键解析和预览计时等场景。未验证真实游戏交互或系统级热键注册。

程序自检（`--selftest`）也改用临时数据，并检查 6 个页面能否创建。解析数量或保存后重读的名称、链接、ID 与预期不符时，自检会报告失败。

## 功能概览

- 本地徽章列表：添加、编辑、删除、批量导入、最近删除恢复
<img width="1120" height="820" alt="image" src="https://github.com/user-attachments/assets/4514d67a-7789-45f1-8bd3-69031c4ea028" />

- 从徽章链接自动识别 SKU，填中文名并匹配图标
<img width="440" height="318" alt="image" src="https://github.com/user-attachments/assets/af348e05-f8b4-4dd6-896b-82523e4e1a9b" />

- 徽章冷却 / 持续时长按文档预填，可自定义；带倒计时与进度显示
- 每个徽章可设全局快捷键（Ctrl / Alt / Win 开头）
<img width="417" height="628" alt="image" src="https://github.com/user-attachments/assets/b04937b0-dced-4288-8396-29e8af0bca17" />
<img width="800" height="57" alt="image" src="https://github.com/user-attachments/assets/0ebb4dea-45a7-4b66-91e4-16e562f10c3d" />

- 快捷轮盘：游戏中快速使用徽章，且附带冷却指示
<img width="1120" height="820" alt="image" src="https://github.com/user-attachments/assets/6ad3c230-d7af-46e4-85e8-f84c47017404" />

- 自动使用：告别手动反复使用，到达定时自动使用
<img width="186" height="122" alt="image" src="https://github.com/user-attachments/assets/0a521146-aa78-4cc4-9c4c-eeab85deae96" />

## 使用

从 [Releases](https://github.com/LianYu-Ya/sky-star-helper/releases) 下载安装包 `sky-star-helper-Setup-*.exe` 安装即可。安装向导默认使用简体中文，也可以改成英文。程序需要管理员权限才能向游戏进程加载模块。

首次启动需要先同意免责声明。

## 从源码构建

需要 .NET 10 SDK。

```powershell
dotnet build src\SkyBadge\SkyBadge.csproj -c Release
```

单文件发布：

```powershell
dotnet publish src\SkyBadge\SkyBadge.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist
```

## 打包安装程序

需要 [Inno Setup 6](https://jrsoftware.org/isinfo.php)。

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
ISCC.exe installer\SkyBadge.iss
```

产物在 `installer\output\sky-star-helper-Setup-*.exe`。安装脚本带简体中文和英文，中文系统会默认用中文界面。


## 免责声明

徽章使用功能依靠对游戏进程的内存读写实现，会修改游戏运行中的数据。因此产生的账号封禁、限制或其他后果由使用者自行承担，开发者概不负责。

# 星图归位 OrbitShift 1.0.0

把每颗蓝色星星送进圆环，试着用最少的步数完成整张星图。

## 开始

在 Windows x64 上安装 .NET 8 Desktop Runtime x64。完整解压运行包，保留四个程序文件在同一目录，双击 OrbitShift.exe。游戏离线运行。

点击棋盘四周的箭头，将整行或整列移动一格。移出边界的星星从另一侧回来，圆环始终留在原地。所有星星都一样，落在任意圆环里都算归位。灰色箭头代表移动不会改变棋面。第一关是教学关，点击第一行左侧箭头即可完成。

## 关卡与成绩

- 3×3、4×4、5×5 棋盘各 15 关，可以随时选关。深蓝底标出当前关，浅蓝底表示已完成，勾号代表未点提示并走出最短路线。
- 「每日一图」按北京时间的日期选题。点「近七天」补玩，查看已完成数量和各天的最佳成绩。每日题可能重复，进度按日期单独保存，不计入 45 关。
- 「最短还需」是从当前棋面到完成的最少步数。点击提示会高亮下一步，不会自动移动。已走步数和提示次数分开统计。撤销不会抹去已用的提示。
- 「回看最佳路线」可逐步回看自己最短的一次通关。相同步数保留首次路线，无提示最佳成绩单独统计。回看不会改动原棋局。重玩会重置本局，保留历史成绩。

## 键盘

| 按键 | 操作 |
| --- | --- |
| 主键盘 1、2、3、4、5 | 从上到下选择对应行，左移一格 |
| Q、W、E、R、T | 从左到右选择对应列，上移一格 |
| 按住 Shift 再按行列键 | 改为向右或向下移动 |
| Ctrl+Z、Ctrl+Y | 撤销、重做 |
| H | 提示 |
| 回看时按左右键、Esc | 前后查看、退出回看 |

小棋盘只使用与棋盘尺寸相符的按键。若字母键无响应，可切换英文输入或使用屏幕箭头。

## 本地进度

默认保存至 `%LOCALAPPDATA%\OrbitShift\data`。主存档为 progress.json，上一版为 progress.json.bak。备份或迁移前先关闭游戏。可通过进程环境变量 ORBITSHIFT_DATA 指定其他存档目录。读取损坏存档时会尝试备份，保存前保留损坏的原文件。


## 构建与验证

在 Windows x64 安装 .NET 8 SDK，从仓库根目录使用 PowerShell 运行。无需发布者证书，生成的本地副本不包含原发布签名。

```powershell
dotnet publish .\src\OrbitShift.csproj -c Release -r win-x64 --self-contained false -o .\publish
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
$report = Join-Path $env:TEMP ("OrbitShift-" + [guid]::NewGuid() + ".txt")
.\publish\OrbitShift.exe --self-test $report | Out-Null
Get-Content -LiteralPath $report -Encoding UTF8
if ($LASTEXITCODE -ne 0) { throw "Self-test failed" }
```

自检仅创建隔离的临时数据。覆盖 9 张目标图的全部布局、移动与最短距离，另测试 45 关、730 天的每日题、键盘操作映射、回看数据和存档恢复。

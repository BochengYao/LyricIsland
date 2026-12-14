# 回归测试基线

在仓库根目录按风险选择 `./tools/verify.ps1 <范围>`。准备好对应 SDK 或 website 锁文件依赖。脚本输出每条命令、耗时和退出码，首个失败即停止，未运行项需单列。依赖已还原且未变时可加 `-NoRestore` 用于桌面端。按目标工作树确认脚本和测试存在。

| 范围 | 覆盖 | 适用场景 |
| --- | --- | --- |
| WebChecks | ESA API、官网行为、支持系统安全静态检查、构建暂存保护、歌曲彩蛋契约 | 官网快速复现 |
| Web | WebChecks、tsc --noEmit、ESA 静态构建 | 官网功能交付 |
| Translation | 解决方案外的 Core 翻译契约 | 翻译定位 |
| Fullscreen | Release 构建及 --fullscreen-feature-fixture | 全屏定位 |
| Desktop | Release 构建、同配置 --no-build 完整回归、翻译契约 | 桌面功能交付 |

官网通过 Node 直接执行本地脚本与 TypeScript，依赖或 package.json 命令变化时检查等价性。ESA 构建会重建 out、临时移走 app/api 并可能写入含密钥的 esa-dist/entry.js。使用独立副本或空闲工作树，不与开发服务、类型检查或其他写入并行，不提交产物。若出现 esa-source-staging/build.lock 或残留 api，先确认进程已结束，备份并比对两处源码。仅在确认目标缺失时恢复暂存的 api，冲突先合并，确认源码完整后才移除失效空锁。

记录工作树、HEAD、本地差异、环境、命令和失败证据。先区分环境、输入与实现，再按相同条件复现。没有同条件基线时标注原因未定。UI 补充截图与交互，性能比较使用相同场景、采样时长和指标。发布另见[清单](../release/RELEASE_CHECKLIST.md)。

## 历史失败与解除记录

2026-08-06，在未修改的 `origin/main` 基线上复现以下两项失败：

1. `translation mode explains why single line is unavailable`
2. `mouse avoidance settings fit without scrolling`

这两项在后续变更中仍应单独报告：若失败信息、数量或关联行为改变，则视为需要调查的回归，而不是自动忽略。其他失败、超时、编译错误或环境错误都不是本基线的一部分。

### 2026-08-21 基线解除记录

上述两项失败已在 V3 任务栏歌词分支（`codex/feature/v3-taskbar-lyrics`）上定位并解除，均为测试自身缺陷而非产品行为缺陷，未为绿灯修改无关业务代码：

1. `translation mode explains why single line is unavailable`：断言全文件不得出现 `MessageBox.Show(`，被徽章刻字与任务栏歌词确认弹窗等无关合法确认误中；已收窄为仅约束翻译单行限制提示路径（`SingleLineRadioButton_PreviewMouseLeftButtonDown` 至 `FadeOutTranslationModeToast` 区域）。
2. `mouse avoidance settings fit without scrolling`：断言依赖 LF 换行的跨行精确匹配，在 CRLF 检出环境下必然失败；已先归一化换行再断言，断言语义不变。

解除证据：同一 Release 构建下 `dotnet run --project LyricHover.Tests -c Release --no-build` 输出 192 项全部 PASS、0 项 FAIL。自本记录起，桌面端不再存在已登记的失败基线；后续失败均需调查，不自动豁免。

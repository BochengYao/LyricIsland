# LyricHover 项目约定

以当前工作树为准。涉及版本时核对 HEAD、未提交差异和 Directory.Build.props，发布前再核实目标引用与产物。不同工作树可能对应不同版本，勿混合验证结果。保留已有修改、资产、证据和其他工作树，提交只选本次文件。新功能分支沿用 codex/feature/ 前缀，保持 main 可发布。

按任务选择相关 [模块章程](docs/coordination/01-THREAD-DIRECTORY.md) 的边界与验收项。跨模块可在授权内一并解决，接口变化同步核对调用方及 docs/api 契约。并发编辑或移交时看[协作入口](docs/coordination/00-READ-ME-FIRST.md)。品牌、存储、单实例、任务栏和商店身份遵守[既定决策](docs/coordination/04-DECISIONS.md)。

从仓库根目录运行 `./tools/verify.ps1 <范围>`，按[验证矩阵](docs/testing/REGRESSION_BASELINE.md)选择。桌面用 Desktop，官网用 Web。Translation、Fullscreen、WebChecks 仅作定向检查。文档核对引用及规则一致性。UI 核验真实窗口或页面，后台写入核验授权与回读。未经验证的行为注明缺口。

发布遵守[清单](docs/release/RELEASE_CHECKLIST.md)。publish.ps1 会影响版本和产物，日常验证不用它。保护密钥和用户数据，未经授权不部署、推送或提交商店。

# 官网后台接口与数据边界

本页是官网接口的协作契约，不替代路由实现。变更任一接口时，官网后台与数据线程须在同一提交更新本页、调用方和测试。

## 边界

- 路由位于 `website/app/api/`；公开展示与管理后台页面不得直接绕过其授权和数据边界。
- 密钥、管理员口令、会话值、第三方服务令牌和真实用户数据不得进入仓库、截图或交接记录。
- 数据结构以实现和迁移为准；新增字段必须声明兼容策略、默认值和回滚方式。

## 当前路由面

| 路由 | 方法 | 用途 | 权限边界 |
| --- | --- | --- | --- |
| `/api/access` | `POST` | 访问/登记类提交 | 公开输入，服务端校验 |
| `/api/features` | `GET` | 功能展示数据 | 公开只读 |
| `/api/app-update` | `GET` | 桌面端更新弹窗配置 | 公开只读 |
| `/api/incentives/public` | `GET` | 激励活动公开数据 | 公开只读 |
| `/api/incentives/submissions` | `POST` | 激励活动提交 | 公开输入，服务端校验 |
| `/api/song-nominations` | `POST` | [彩蛋歌曲提名](../../website/docs/song-nominations.md) | 匿名写入，服务端限频与校验，不公开读取；仅存储确认后返回 201 |
| `/api/incentives/likes` | `POST` | 点赞交互 | 公开输入，服务端限权 |
| `/api/incentives/admin/login` | `POST` | 建立管理员会话 | 管理员认证 |
| `/api/incentives/admin/logout` | `POST` | 结束管理员会话 | 已认证会话 |
| `/api/incentives/admin/access-logs` | `GET`、`PATCH` | 管理访问记录 | 管理员 |
| `/api/incentives/admin/features` | `GET`、`PUT` | 管理功能数据 | 管理员 |
| `/api/incentives/admin/app-update` | `GET`、`PUT` | 管理桌面端更新弹窗 | 管理员 |
| `/api/incentives/admin/previews` | `GET`、`POST`、`PATCH` | 管理预览内容 | 管理员 |
| `/api/incentives/admin/submissions` | `GET`、`PATCH`、`DELETE` | 审核提交 | 管理员 |
| `/api/incentives/admin/song-nominations` | `GET`、`PATCH` | [歌曲提名搜索、未读提醒及批量审核](../../website/docs/song-nominations.md) | 管理员，同源，不缓存 |
| `/api/incentives/admin/translate` | `POST` | 管理端翻译辅助 | 管理员，依赖服务端配置 |

## 本地化内容字段

桌面端更新提示由独立的 `update_prompt` 配置管理，不依赖新功能页条目的可见性。`GET /api/app-update` 返回 `enabled`、完整 `release_version` 以及 `content_zh`、`content_en`、`content_zh_tw`、`content_ja`；旧记录默认 `enabled=false`。管理员通过 `GET/PUT /api/incentives/admin/app-update` 维护该配置，启用时必须填写规范 `vX.Y.Z` 版本号和简中、英文内容。桌面端只在配置已启用、该版本高于本机版本，且 Microsoft Store 接口确认完全相同的版本已可更新时显示弹窗。保存新功能页内容必须保留已存的 `update_prompt`，避免两个后台面板互相覆盖。

`/api/features` 的 `content` 与 `/api/incentives/public` 的 `previews` 均返回简中、英文、繁中和日文内容。繁中字段以 `_zh_tw` 结尾，日文字段以 `_ja` 结尾；新功能内容使用 `label_*`、`title_*`、`body_*`、`items_*`，功能预告使用 `title_*`、`body_*`、`highlights_*`。管理端上传表单可编辑全部四种语言字段。每个公开预告还返回 `major_version`（如 `V2`、`V3`），供前台按大版本分组。

版本预告的 `target_date` 继续以 `YYYY-MM-DD` 或 `null` 作为兼容的数据/API 格式，但管理端只提供“今天”“明天”“本周内”“两周内”“本月内”“自定义 N 天内”“待定”等粗略范围。范围在保存时换算成目标日期；公开页面根据访问当天重新计算本地化文案，因此不需要定时写数据库，例如保存“两周内”后会依次显示“两周内”“13天内”等。过期、空值或非法日期统一按“待定”展示，公开页面不得直接显示精确日期。

新功能条目（`content.sections[]`）必须以 `release_version` 保存完整发布版本（规范为 `vX.Y.Z`，例如 `v3.3.8`），这是该条目的唯一可编辑版本来源；公开 `/api/features` 会同时返回由它派生的 `major_version`（如 `V3`），前台只能使用该派生字段分组，不得另存或编辑大版本号。`content.versions` 是新功能内容独立维护的版本元数据，允许存在尚无条目的空版本；历史记录缺少该字段时，服务端从已有 sections 恢复规范版本，未标版本只回退为 `早期更新` / `OTHER`。`PUT /api/incentives/admin/features` 对每条非兼容条目要求填写并归属 `content.versions` 中的完整版本。

管理端“新功能内容”按版本编辑：版本下拉候选仅来自 `content.versions` 与仍有条目的 `早期更新` 兼容组，完全独立于“版本预告”。管理员可在同一页创建、重命名和删除版本；重命名由服务端原子级联该版本下全部 sections，非空版本删除必须显式确认级联。后台会明确显示当前版本的隐藏条目数量，并提供“全部设为前台显示”；隐藏条目即使保存成功也不会进入公开页版本选择器。版本操作通过同一 `PUT /api/incentives/admin/features` 的 `operation` 字段提交：`{type:"create",release_version}`、`{type:"rename",from,to}`、`{type:"delete",release_version,delete_sections?}`、`{type:"migrate-legacy",to}`。版本预告继续独立管理未来预告，不再作为新功能版本来源。

为兼容既有数据库记录，繁中缺失时服务端回退简中；日文缺失时依次回退英文、简中。管理端 `POST`/`PATCH /api/incentives/admin/previews` 可选接收 `body_zh_tw`、`body_ja`；未传字段不会在更新时被清空。`POST /api/incentives/admin/translate` 支持同一次请求指定 `en`、`zh-tw`、`ja` 目标语言，并按目标语言键分别返回翻译结果。公开预告接口支持游标分页：`preview_limit` 可选（默认 20，最大 50），`preview_cursor` 使用上一页返回的 `next_preview_cursor`；响应始终返回 `next_preview_cursor`（无下一页时为 `null`）。分页只作用于预告，建议数据保持原有返回方式。公开页面必须继续经上述接口读取，且由官网前台线程负责将 `zh-TW`、`ja` 路由映射到对应字段并在分页结果中按 `major_version` 分组。

版本预告的结构化正文继续复用 `release_previews` 表，不新增数据库列：版本级 Development Note 写入既有四语 `body_*`；预计发布时间继续复用 `target_date`，由前台的既有四语时间格式化器生成自然语言 `releaseTimeText`，不重复存储可漂移的翻译文本。`highlights_zh` JSONB 写入兼容数组，首项为 `{ "schema_version": 3, "features": [...] }` 元数据，其后继续双写中文功能字符串供旧运行时读取。每条 feature 的业务字段为稳定唯一 `id`、版本、`sort_order`、`progress`、`stage`（`development`、`testing` 或 `ready`）及四语 `title_*` / `description_*`；在现有存储中，当前版本由父级 `release_previews.version` 表示，其他版本继续复用 `target_version`。`display_group`（`featured`、`improvement`、`future`）仅保留为旧 schema/API 兼容字段，不再表达功能优先级。`content_*` 仍由标题和描述派生返回，供旧调用方兼容读取。开发阶段只允许 `progress=0/10/30/50/65/80/90/95`；“测试中”和“待上线”分别保存为 `stage=testing/ready` 与 `progress=100`。公开和管理接口规范化返回 `note_zh`、`note_en`、`note_zh_tw`、`note_ja` 与 `features[]`，并继续派生旧的 `body_*` / `highlights_*` 字段。

公开页只按解析后的版本分层，不读取 `display_group` 决定视觉样式：`target_version` 为空时归入父级当前版本，非空时归入对应后续版本；同一版本中的功能全部平级，并在版本内按 `sort_order` 稳定显示。管理端不再暴露“核心功能 / 其他改进 / 稍后推出”或 `display_group` 选择器，只提供“所属版本”和批量“导入到版本”。保存时当前版本在兼容层派生为 `featured + target_version=""`，其他版本派生为 `future + target_version=<版本>`；历史 `improvement` 继续由 API 接受和保存，不强制批量改写数据库。

旧数组与 schema v2 信封记录仍可读：只有 `content_*` 时将其视作无标题 description，默认归入 `featured`，缺失进度按 0 读取，历史非锚点进度向下归入相邻锚点，历史 100% 记录按“测试中”读取。前台在 title 为空时显示旧版整句 fallback。指定的 V3.2/V3.3 中文功能文案只在版本与整句均精确匹配时安全拆分标题、描述和分组，不对未知用户内容做启发式改写，也不自动写回数据库。

管理端结构化保存必须拒绝缺失/重复 feature ID、历史适配器保留的 `legacy-` ID 前缀、非指定开发锚点、非法 stage、testing/ready 状态但 progress 非 100、development 状态但 progress 为 100、future 缺少 `target_version`，以及缺失中英文 description；title 为兼容旧记录允许为空。后台的上移/下移只交换同一版本内的相邻功能；存储层仍使用兼容的全局 `sort_order` 序列，但查询和 UI 按版本分组后保持组内稳定顺序，不改变 ID 和多语言对应关系。翻译请求以 `note`、`feature.<稳定ID>.title` 与 `feature.<稳定ID>.description` 为键，分别保持标题和描述的语义职责；版本、进度、排序和兼容分组不进入翻译 payload。`releaseTimeText` 由 `target_date` 通过确定性的四语时间格式化器生成，而不是交给 AI 改写。服务端要求每个目标语言完整返回同一键集合，拒绝缺失、重复或额外键。任一翻译批次失败时，管理端不得覆盖现有译文；“仅翻译缺失内容”只填空字段。

已保存为 schema v2 或 v3 的预告不接受旧版维护者客户端仅携带 `body_*` 的正文 PATCH；接口返回 `409` 并要求刷新后台，避免旧表单静默清空稳定 ID、标题/描述、分组、progress 与逐语翻译。状态切换 PATCH 不受影响，尚未结构化的历史记录仍可按旧格式更新。

## 鉴权与变更规则

管理端接口必须在每个请求路径验证管理员会话；登录、退出和会话 cookie 的具体实现以相邻路由和服务端工具函数为准。公开接口不等于无限制接口：应验证输入、限制写入权限，并避免泄露内部字段。

若接口有破坏性变更，先保留兼容读法或明确迁移窗口；更新调用者、`npm run test:esa-api` 覆盖和任务交接，再由发布线程验证真实生产路由。

## 验收

在 `website/` 执行：

```powershell
npm run typecheck
npm run build:esa
npm run test:esa-api
```

详见 [官网后台与数据章程](../coordination/charters/02-web-admin-data.md) 与 [发布清单](../release/RELEASE_CHECKLIST.md)。

## Codex 内容维护

在 Windows 仓库根目录执行 `./website/scripts/content.ps1 previews`（自动读取当前用户的 DPAPI 凭据），其他环境执行 `node website/scripts/content.mjs previews` 读取线上内容。将资源名换成 `features` 或 `app-update` 可读取更新日志或应用更新弹窗。追加 UTF-8 JSON 文件路径即写入，脚本随后 GET 核对保存结果。写入超时或回读不一致时先查现状，避免重复创建。

| /api/incentives/admin/ 下的资源 | 写入方式 |
| --- | --- |
| previews | 无 id 用 POST，工具默认 draft。有 id 用 PATCH，必须明确 status。只改状态可传 id 和 status。编辑正文须带完整版本、日期、备注和功能列表。 |
| features | PUT，传完整的 content 或后台支持的 operation。可以覆盖现有内容，先读取并保留无关条目。 |
| app-update | PUT，传完整的 update，注意 enabled 会影响客户端。 |

预告草稿请求示例

```json
{"version":"v4.1.0","status":"draft","features":[{"id":"sync","title_zh":"歌词同步优化","title_en":"Improved lyric sync","stage":"development","progress":30}]}
```

仅在用户授权发布时使用 published 或修改公开内容。发布已有预告时沿用草稿 id。先核对草稿与用户意图，回读后检查公开展示。

一次性配置时用安全随机数生成 32 字节，编码成 64 位小写十六进制字符串。客户端通过 LYRIC_HOVER_CONTENT_TOKEN 注入该字符串，服务端 CONTENT_TOKEN_SHA256 仅保存该字符串 UTF-8 字节的 SHA-256 小写十六进制摘要。Next 在运行时读取，ESA 在构建时注入，启用或撤销需重新构建部署。不要把令牌写入仓库、命令参数或聊天。ESA 默认使用构建脚本内的正式校验摘要。撤销时将环境变量设为空字符串或移除默认摘要后重新部署。Next 未配置摘要时关闭令牌入口，原管理员会话继续可用。无需数据迁移。

这三个资源的 GET 和表中写入方法支持 Authorization Bearer 令牌，调用时不带 Cookie 或 Origin。令牌不授予预告 DELETE 或其他后台接口权限。更新日志整页替换和版本操作可能移除条目。

ESA 支持用 Bearer 请求 POST previews 并带 X-Content-Probe: draft 测试存储。服务端仅操作本次随机生成的临时草稿，执行修改、回读、清理和复查。
新功能页新增或修改的公开大点，每种显示语言至少要有 3 条不同的非空分条。空行和重复项不计数。未改动的历史内容、隐藏草稿、摘要及独立更新弹窗不受此限制。

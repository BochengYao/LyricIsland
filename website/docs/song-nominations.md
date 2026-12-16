# 彩蛋歌曲提名：上线与验收

入口：`/songs/`、`/zh-hant/songs/`、`/en/songs/`、`/ja/songs/`。提名只写入私有表，不自动公开、不触发激励计划，不需要用户邮箱。

## 上线顺序

1. 登录原有的**激励计划** Supabase 项目（用于 `incentive_submissions` 的项目，不是支付/支持计划项目）。在 SQL Editor 新建查询，完整运行 [2026-12-14-song-nominations.sql](../supabase/2026-12-14-song-nominations.sql) 一次。新项目也要单独执行此增量脚本。它仅创建提名表、索引、写入函数与访问限制；重复执行不会清空数据。
2. 现有 ESA 站点构建环境需提供服务端的 `SUPABASE_URL`、`SUPABASE_SERVICE_ROLE_KEY` 和 `ADMIN_SESSION_SECRET`，沿用现有项目配置。不要加 `NEXT_PUBLIC_` 前缀或将值提交到版本控制。前置代理须覆盖客户端 IP 头，建议在 ESA 同时限制该路径的高频请求。
3. 从仓库根目录运行 `./tools/verify.ps1 Web`。ESA 构建同时生成 `website/out` 与私有函数入口 `website/esa-dist/entry.js`，请按 `website/esa.jsonc` 在 ESA 的构建环境构建并发布。单独上传静态目录不能处理表单；入口文件可能含服务密钥，不能上传到公开静态目录。确认域名下 `/api/song-nominations` 由函数处理，而非静态回退。
4. 仅在获得写入授权后进行真实验收。先用受控测试环境提交一首具有唯一标题的测试曲目，观察 `201 {"ok":true}`，在 Supabase 的 **Table Editor → public → song_nominations** 核对标题、歌手、可选字段及创建时间。1 分钟内重复同一提名，期望 429 且表中不增加重复行；GET 不应返回提名列表。线上回滚只需恢复原站点版本，保留数据表，不删除提名。

## 管理员查看

已建表的项目也需重新执行上面的幂等 SQL，添加 `read_at`、未读索引和列更新权限。已有提名初始为未读。登录 `/admin/#nominations` 后可筛选未读、逐条标为已读或未读、将本页未读项标为已读。状态由维护者共享，查看列表不会自动修改。后台可见时每 30 秒检查未读，切回页面时立即检查。红点仅在后台导航中显示。

同源管理员接口 `/api/incentives/admin/song-nominations` 不缓存响应。GET 的 `view=badge` 只返回 `{unread: boolean}`。普通 GET 使用 `page`（从 1 开始）、`filter=unread`（可选），按提交时间倒序返回 `{items, more}`，每页最多 25 条，不返回来源哈希。PATCH 接收 `{ids: string[], read: boolean}`，只更新指定的 1 到 25 条记录，避免误标同时到达的新提名。

也可在 SQL Editor 运行以下查询（不要把查询结果公开）：

```sql
select created_at, title, artist, link, reason
from public.song_nominations
order by created_at desc
limit 100;
```

## 接口

同源 `POST /api/song-nominations`，`Content-Type: application/json`。Next 与 ESA 使用同一个处理函数。请求体不超过 8 KiB。仅接受下列字符串字段：

- `title`、`artist`：必填，去掉首尾空白后各不超过 120 个 UTF-16 单元，不接受换行。
- `link`：可选，最多 500 个单元，必须是无用户名或密码的 HTTP(S) 绝对链接。只存储，不主动打开或抓取。
- `reason`：可选，最多 500 个单元，可换行。
- `company`：反垃圾蜜罐，省略或留空；不入库。

存储确认后才返回 201。400 表示输入无效，403 表示来源不匹配，413/415 分别表示超出大小上限和非 JSON 请求，429 表示短时间内重复或过于频繁，503 表示尚未配置、缺少数据库迁移或持久化未获确认。没有公开读接口。未获写入确认时不要清空输入或显示已成功。

数据表启用 RLS，拒绝 `anon` 与 `authenticated` 对表及写入函数的访问。对来源地址按 UTC 日期和专用前缀计算 HMAC 作为限频标识，提名表不记录原始 IP、浏览器信息、邮箱或姓名。每个标识 10 分钟最多 5 条，1 分钟内同一首歌和歌手不重复写入；同一出口网络可能共享限额，无可用地址时共享保守限额。

## 本地验证

在 `website` 运行 `node scripts/test-esa-api.mjs`，使用合成的 Supabase 响应验证写入参数、错误分支和私有性；不接触真实数据库。本地未设置服务端变量时有效 POST 应返回 503。模拟测试不能替代真实项目上的数据库验收。

## 提名审核

发布新版前在激励计划库执行 [审核状态迁移](../supabase/2026-12-16-nomination-review.sql)。GET 支持 q（歌名、歌手、理由，最多 120 字符）和 status。PATCH 可传 {ids,status}，与 read 互斥，状态为 pending、accepted、declined 或 archived，处理同时标记已读。归档可恢复，采纳不会自动改变公开歌单。

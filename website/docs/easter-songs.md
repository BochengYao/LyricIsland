# 彩蛋歌曲页面

路由：`/songs/`、`/zh-hant/songs/`、`/en/songs/`、`/ja/songs/`。

## 当前功能

- 01 彩蛋歌单：17 首歌曲（13 首普通彩蛋、4 首超级彩蛋）。按歌名、歌手别名和彩蛋名称筛选，计数与列表同步。每行只显示序号、歌名、歌手和彩蛋名称，不是按钮，不播放网页背景动画。
- 提名歌曲：从歌单搜索框旁的按钮或搜索空状态打开同一个表单，详见 [提名接口与部署](song-nominations.md)。
- 02 抽一张今日彩蛋：位于歌单下方，点击唱片封套揭晓歌曲与彩蛋名称，可再抽，连续两次不重复。抽取范围始终为完整歌单，不受搜索影响。
- 客户端触发步骤：在歌词岛全屏歌词的「氛围」中开启「普通彩蛋」或「超级彩蛋」。

## 客户端事实来源

歌曲与效果参数来自本机 4.0.2 客户端的 `LyricHover.App/Assets/SongEffects/catalog.json`，完整同步到 `data/song-effects-catalog.json`。`data/song-effect-facts.json` 按效果类型与素材组合定义四语名称，由歌单和抽卡共用。

4 首超级彩蛋：Lady Gaga《Poker Face》、Madonna《Vogue》、Taylor Swift《Lover》和《You Need to Calm Down》，对应扑克棋盘、黑白画报、粉蓝云海和彩虹泳池。

来源记录在 `data/song-effect-source.json`。核对脚本能发现歌曲目录、素材或原渲染源码的变化。页面不再加载彩蛋渲染器或素材；桌面端的动画和匹配规则不变。

## 验证

```powershell
node scripts/sync-song-effects.mjs <release-source>/LyricHover.App/Assets/SongEffects/catalog.json --check
node scripts/test-easter-song-contract.cjs
# 静态站在 http://127.0.0.1:3218 提供服务时：
# $env:PLAYWRIGHT_MODULE = '<path-to-playwright-or-playwright-core>'
node tests/easter-songs.cjs
node tests/easter-song-preview.cjs
node tests/easter-song-motion.cjs
```

数据契约覆盖全部歌曲的对应关系、四语名称和抽取不重复。浏览器检查覆盖静态列表、导航及模块顺序、搜索与计数、提名弹窗、抽卡、键盘导航、减少动态、禁用存储、四种语言和 1440/1024/768/390/320 像素布局。截图在被忽略的 `.screenshots-easter-songs/`。

# Narrative Companion · 方案 B / 0.1

[可编辑的 Figma 统计页与游戏面板](https://www.figma.com/design/25OQ7POJGyXMkeSfjtNlRf)

## 本地体验

直接打开 Website/index.html。单页四区，切换故事或节点会重置模拟数据。+1 仅改变本页计数。Chart.js 需要联网，离线仍有进度条和数字。下载包为源码。

1. 新建 Unity 2022.3 LTS 的 2D 项目，保留 Main Camera。Package Manager → Add package from disk 选择 Plugin/package.json。Window → TextMeshPro → Import TMP Essential Resources。
2. 将 Demo 文件夹复制到 Assets。在空对象上添加 StoryDemo 和 NarrativeCompanion，按 Play。建议横屏。游戏按钮使用 IMGUI，辅助面板使用 UGUI/TMP。
3. 取消 Enable companion 再进入故事，可验证无辅助通关。侦探 N07 超时直接进入 N10，不上报。恋爱使用独立的状态转移规则，另外两个读取 JSON 的 next（从 0 开始）。
4. 接入其他 Unity 游戏时绑定 panel，开局 ResetPath，展示节点时 NotifyStateChange(gameId,nodeId,Option[],hint)，确认后在切换节点前 RecordChoice(gameId,nodeId,choiceId)。分支由宿主决定。同步更新合法选项表、网站数据及版本。

## 联网与验证

在空 Supabase 项目启用匿名登录，SQL Editor 执行 Database/setup.sql 一次。把 HTTPS 项目 URL（无末尾斜杠）和 publishable key 填入 Website/app.js 首行及 Unity 组件同名字段。不要使用 secret 或 service_role。网站切换 Supabase 手动刷新，游戏进入节点自动查询。仅勾选 Share 时上传。

按数据库首次成功收到的事件计数。事件 UUID 和玩家/游戏/版本/节点双重去重。身份和失败队列仅在内存中，失败在下一次选择时重试，退出或禁用组件可能丢失待发事件。重启会创建新匿名账户，因此不能据此统计独立自然人。正式实验前需持久化身份、完善撤回及数据保留流程并配置防滥用措施。

运行 python check.py 校验剧情、SQL 种子和下载包。联网验收时，确认未同意无写入、同一运行内重玩不增加票数、不同游戏分别计数、非法选项及冒用身份写入失败、客户端不能读原始记录。断网检查本地提示和通关。

## 发布

可将 Website 内容单独作为 Pages 站点根目录，两个 ZIP 可作为 Releases 附件。更新插件或场景后重新压缩对应目录，保留顶层 Plugin 和 Demo 文件夹。此目录独立于仓库根项目，无需 npm。


# 发布指南：上传到 Steam 创意工坊 + 发布到 GitHub

> 适用版本：v1.0.7。本仓库目录 `D:\SteamLibrary\Mod\ColonyTaskList` 已完成文件准备与本地 `git init` + 首次提交；下面从「上传创意工坊」开始一步步做即可。

---

## 0. 先确认成品是好的

- 成品目录（已构建）：`D:\SteamLibrary\Mod\TaskListMod\v1.0.7\build\ColonyTaskList`  
  里面应有 `ColonyTaskList.dll`、`mod.yaml`、`mod_info.yaml`、`preview.png` 四个文件。
- 进游戏实测过：能显示面板、能折叠、能跳转。
- 若以后改了源码：在 `D:\SteamLibrary\Mod\ColonyTaskList` 里运行 `Build.cmd`，会重新编译并安装到 `文档\Klei\OxygenNotIncluded\mods\Local\ColonyTaskList`，产物在 `build\ColonyTaskList\`。

---

## 1. 上传到 Steam 创意工坊

**前提**：Steam 客户端已启动并登录你**拥有《缺氧》的账号**；游戏以 Steam 正版方式运行；第一次上传需同意 Steam 创意工坊协议（界面会有提示）。

1. 启动《缺氧》，停在**主菜单**。
2. 进入「**模组**」（Mods）界面，点「**上传模组**」（Upload Mod）。
3. 按下表逐项填写（路径可点输入框的浏览按钮选，也可以直接粘贴）：

| 游戏内字段 | 填写内容 |
|---|---|
| 模组名称 | `任务列表 · Colony Task List` |
| 模组描述 | 打开 `docs\workshop-description.txt`，**全选复制**粘贴（中文简介 + 功能 + 用法 + FAQ） |
| 内容文件夹路径 | `D:\SteamLibrary\Mod\TaskListMod\v1.0.7\build\ColonyTaskList` |
| 预览图文件路径 | `D:\SteamLibrary\Mod\TaskListMod\v1.0.7\preview.png`（或仓库根 `D:\SteamLibrary\Mod\ColonyTaskList\preview.png`，同一张 512×512 封面） |
| 共享类型 | `公开`（Public，所有玩家可见） |
| 版本号 | `1.0.7` |

4. 点「**上传**」，等出现「模组上传成功」。
5. 用浏览器打开 Steam → 社区 → 创意工坊 → **我的物品**（Your Workshop Files）：
   - 找到刚上传的物品，确认可见性是「公开」；
   - 点「编辑标题和描述」，把描述再核对一遍（可补上 GitHub 仓库链接）；
   - 添加标签/分类：`模组`（Mods）相关即可；
   - 复制物品的网页链接（形如 `https://steamcommunity.com/sharedfiles/filedetails/?id=数字ID`），后面要填回 GitHub。

**上传失败排查**：
- 字段里出现“无法上传模组。请检查所有字段是否输入正确，检查文件路径是否有效” → 九成是路径写错或文件被占用：确认四个文件都在、路径是英文且无多余空格、暂时关掉杀毒拦截；也可先把 `build\ColonyTaskList` 整个复制到桌面英文路径（如 `C:\ONIUpload\ColonyTaskList`）再上传。
- 卡住/报网络错误 → 确认 Steam 客户端在线、没有开代理冲突，重开游戏再试。
- 上传成功后，玩家订阅即自动下载本模组；他们在「模组」里勾选启用的体验与本地一致。

---

## 2. 发布到 GitHub

### 2.1 在网页上新建空仓库

1. 登录 GitHub，右上角 **+** → **New repository**。
2. 填写：
   - **Repository name**: `ColonyTaskList`（也可以用 `oni-colony-task-list`，记住后面的地址要对应）
   - **Description**: `《缺氧》单机任务列表面板模组：按优先级排序、分类折叠、悬停高亮、点击跳转、无法完成原因标注。`
   - 可见性选 **Public**
   - **不要**勾选 “Add a README file”“Add .gitignore”“Choose a license”（我们本地已经全部准备好，勾了会冲突）
3. 点 **Create repository**。

### 2.2 把本地仓库推上去

仓库已经在本机初始化并完成首次提交（`git init` + `git commit`），你只需要加远程地址并推送。在 cmd 或 PowerShell 里：

```bat
cd /d D:\SteamLibrary\Mod\ColonyTaskList
git log --oneline
git remote add origin https://github.com/<你的GitHub用户名>/ColonyTaskList.git
git branch -M main
git push -u origin main
```

> 把 `<你的GitHub用户名>` 换成你自己的（例如 `https://github.com/Zaozaozao/ColonyTaskList.git`）。
> 如果第 3 行提示 `remote origin already exists`，说明之前加过，改用：`git remote set-url origin https://github.com/<用户名>/ColonyTaskList.git`。

**关于密码**：GitHub 早已不允许用账号密码做 git 推送。推送时如果弹出登录框或要求密码，用 **Personal Access Token（PAT）** 当密码：
1. GitHub 网页右上角头像 → **Settings** → 左侧最下 **Developer settings** → **Personal access tokens** → **Tokens (classic)** → **Generate new token (classic)**；
2. Note 随便写（如 `push-colonytasklist`），Expiration 选 30 天或更长，勾选 **repo** 权限；
3. 点 **Generate token**，立刻复制生成的 `ghp_...` 字符串（只显示一次）；
4. 回到终端重新 `git push`，用户名填 GitHub 用户名，密码处粘贴该 token。
   （也可以直接装 GitHub Desktop 或用 `gh auth login` 登录，效果相同。）

推送成功后刷新 GitHub 仓库页面，应能看到 README、src、LICENSE 等文件。

### 2.3 装修仓库页面

仓库页右侧 **About** 齿轮 → 填入 Description，并把 Topics 加上：`oxygen-not-included`、`oni`、`oni-mod`、`klei`、`harmony`、`csharp`、`game-mod`、`mod`。  
保存后，把创意工坊物品链接也补进这里，两边互相引流。

### 2.4 发布 Release（挂成品包）

1. 仓库页右侧 **Releases** → **Create a new release**（或 Draft a new release）。
2. **Choose a tag**：输入 `v1.0.7` → 点 “Create new tag: v1.0.7 on publish”。
3. **Release title**：`v1.0.7 · 首个公开版`
4. **描述**：可以复制 README 的「更新日志」中 1.0.7 以上各条。
5. **Attach binaries**：把 `D:\SteamLibrary\Mod\ColonyTaskList\release\ColonyTaskList-v1.0.7.zip` 拖进上传框。
6. 点 **Publish release**。
7. 回到仓库根 `README.md`，把其中的“创意工坊链接占位注释”和 `docs\workshop-description.txt` 里 GitHub 链接占位处替换为真实地址，然后：

```bat
cd /d D:\SteamLibrary\Mod\ColonyTaskList
git add README.md docs\workshop-description.txt
git commit -m "docs: add workshop and GitHub links"
git push
```

---

## 3. 以后更新版本怎么做

1. 在 `D:\SteamLibrary\Mod\TaskListMod` 里新建下一个版本目录（沿用 `v1.0.x` 结构），改源码；
2. 把 `mod_info.yaml` 的 `version` 改成新版本号（`mod.yaml` 的 `staticID: "ColonyTaskList"` **永远不要改**）；
3. 运行 `Build.cmd`，确认 `build\ColonyTaskList\ColonyTaskList.dll` 已更新；
4. 创意工坊：重新到主菜单「模组 → 上传模组」，内容文件夹指向新版本构建目录，版本号填新号，名称保持一致；若上传器把它当作新物品创建，请在「我的物品」核对，保留一个条目并通知玩家订阅最新版；
5. GitHub：把新源码同步到 `D:\SteamLibrary\Mod\ColonyTaskList`（更新 `src/`、`mod.yaml`、`mod_info.yaml`、README 更新日志）→ 提交推送 → 新建 `vX.Y.Z` 的 Release 并挂上新 zip。

---

## 4. 小提醒

- **许可证**：仓库目前用 MIT（`LICENSE`），别人可自由使用/修改，只需保留版权声明；若你希望衍生作品必须开源，可换成 GPL-3.0（替换 `LICENSE` 内容并告知即可）。
- **不要把 `TaskListMod` 整个历史目录（含多个 `v1.0.x` 和旧 `README`）提交到仓库**；发布仓库就是 `D:\SteamLibrary\Mod\ColonyTaskList` 这一份干净目录，历史版本走 Git 提交记录 + Releases。
- `.gitignore` 已忽略 `build/`、`release/`、`*.zip`：源码进仓库，成品走 Release 附件。
- 提交历史里包含你的作者信息（当前本机 git 配置为 `Zaozaozao <18168926320@163.com>`），如不想公开邮箱，先在仓库目录执行  
  `git config user.email "你的GitHub noreply 邮箱"`，再重置首次提交作者：`git commit --amend --reset-author --no-edit`。

# 发布指南：上传到 Steam 创意工坊 + 发布到 GitHub

> 适用版本：v1.0.11。本仓库 `D:\SteamLibrary\Mod\ColonyTaskList` 已完成文件准备、本地 git 提交、新的 1600×900 封面（`preview.png`，由最新 UI 截图 `docs/screenshot-ui.png` 合成）。  
> **说明**：Steam 创意工坊上传用的是官方独立工具 **Oxygen Not Included Uploader**（Steam 库 → 工具，AppID `636750`）：游戏主菜单「模组」界面里**没有**上传入口，Steam 网页端也不能直接新建/上传创意工坊物品，必须用这个工具提交；下面的步骤已压缩到最少。

---

## 0. 先确认成品是好的

- 成品目录（已构建）：`D:\SteamLibrary\Mod\TaskListMod\v1.0.11\build\ColonyTaskList`  
  里面应有 `ColonyTaskList.dll`、`mod.yaml`、`mod_info.yaml`、`preview.png` 四个文件（封面已同步为最新 1600×900 版）。
- 进游戏实测过：能显示面板、能折叠、能跳转。
- 也可以在本仓库根目录 `D:\SteamLibrary\Mod\ColonyTaskList` 运行 `Build.cmd`：会用仓库里的 `src\` 与 `preview.png` 重新编译并安装，产物在 `build\ColonyTaskList\`（与 `TaskListMod\v1.0.11\build\ColonyTaskList` 等价，二选一即可）。
- 想换封面：替换 `docs\screenshot-ui.png`（最新的面板实机截图）后运行 `powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-preview.ps1`，会重新生成 1600×900 的 `preview.png`。

---

## 1. 上传到 Steam 创意工坊（官方独立工具 Oxygen Not Included Uploader）

**为什么游戏里没有「上传模组」？** 缺氧主菜单「模组」界面只负责开关模组/管理订阅，不提供上传入口；Steam 网页端也不能直接新建或上传创意工坊物品。官方把上传功能做成了独立的免费工具 **Oxygen Not Included Uploader**（Steam AppID `636750`，拥有《缺氧》即可在 Steam 库里安装）。

**准备：安装并启动上传工具**

1. 保持 Steam 客户端在线并登录拥有《缺氧》的账号，先**完全退出《缺氧》游戏**（避免 DLL 被占用）。
2. 安装上传工具（任选一种）：
   - 在 Steam 库左上角把筛选切到「**工具**」（Tools），搜索 `Oxygen Not Included Uploader` → 点「安装」；
   - 或按 `Win + R`，输入 `steam://install/636750` 回车，Steam 会直接弹出安装。
3. 从 Steam 库（筛选「工具」）启动 **Oxygen Not Included Uploader**；第一次使用按提示同意 Steam 创意工坊协议。

**上传步骤**

1. 先双击 `D:\SteamLibrary\Mod\ColonyTaskList\tools\upload-prep.cmd`：它会把工坊描述复制到剪贴板，并打开仓库与成品文件夹（省得手动找路径、手动全选复制）。
2. **更新已有物品（1.0.11 起）**：在上传工具左侧「Your mods on Steam Workshop」列表里点选已发布的「缺氧：任务列表…」（即 `id=3863500315` 那个），它会打开同一个 Edit Mod 窗口；**不要点 Add**（会新建重复物品；若误建，请到创意工坊「我的物品」删掉新条目，保留 `3863500315`）。首次发布才点「Add」。按下表逐项填写：

| 上传工具字段 | 填写内容 |
|---|---|
| 模组名称 / Mod Name | `缺氧：任务列表 \| Oxygen Not Included: Colony Task List` |
| 模组描述 / Mod Description | 直接 **Ctrl+V 粘贴**（`tools\upload-prep.cmd` 已把 `docs\workshop-description.txt` 放进剪贴板；也可手动打开该文件全选复制） |
| 内容文件夹路径 / Content Folder Path | `D:\SteamLibrary\Mod\TaskListMod\v1.0.11\build\ColonyTaskList`（若跑过仓库的 `Build.cmd`，也可用 `D:\SteamLibrary\Mod\ColonyTaskList\build\ColonyTaskList`） |
| 预览图文件路径 / Preview Image Path | `D:\SteamLibrary\Mod\ColonyTaskList\preview.png`（**1600×900 封面**）；如果工具报尺寸不符/要求正方形，改用 `D:\SteamLibrary\Mod\ColonyTaskList\preview-512.png`（512×512） |
| 共享类型 / Share Type | `公开`（Public，所有玩家可见） |
| 版本号 / Version Number | `1.0.11` |

3. 点「上传 / Submit」，等出现「模组上传成功」。
4. 用浏览器打开 Steam → 社区 → 创意工坊 → **我的物品**（Your Workshop Files）：
   - 找到刚上传的物品，确认可见性是「公开」；
   - 点「编辑标题和描述」，把描述再核对一遍（可补上 GitHub 仓库链接）；
   - 添加标签/分类：`模组`（Mods）相关即可；
   - 复制物品的网页链接（形如 `https://steamcommunity.com/sharedfiles/filedetails/?id=数字ID`），后面要填回 GitHub。

**上传失败排查**：
- 字段里出现“无法上传模组。请检查所有字段是否输入正确，检查文件路径是否有效” → 九成是路径写错或文件被占用：确认四个文件都在、路径是英文且无多余空格、暂时关掉杀毒拦截；也可先把 `build\ColonyTaskList` 整个复制到桌面英文路径（如 `C:\ONIUpload\ColonyTaskList`）再上传。
- 卡住/报网络错误 → 确认 Steam 客户端在线、没有开代理冲突，重开上传工具再试。
- 上传工具打不开/提示 Steam 未运行 → 确认 Steam 已登录；工具是 Windows 64 位（`OniUploader64.exe`），从 Steam 库启动让它自行更新。
- 上传成功后，玩家订阅即自动下载本模组；他们在「模组」里勾选启用的体验与本地一致。

---

## 2. 发布到 GitHub

### 2.1 在网页上新建空仓库

1. 登录 GitHub，右上角 **+** → **New repository**。
2. 填写：
   - **Repository name**: `Oxygen-Not-Included-Colony-Task-List`（也可以用 `oni-colony-task-list`，记住后面的地址要对应）
   - **Description**: `《缺氧》单机任务列表面板模组：按优先级排序、分类折叠、悬停高亮、点击跳转、无法完成原因标注。`
   - 可见性选 **Public**
   - **不要**勾选 “Add a README file”“Add .gitignore”“Choose a license”（我们本地已经全部准备好，勾了会冲突）
3. 点 **Create repository**。

### 2.2 把本地仓库推上去

仓库已经在本机初始化、完成提交，提交身份已设为 `Zaozao-zao <wangzaozao222@qq.com>`，并且已经绑定好远程地址 `https://github.com/Zaozao-zao/Oxygen-Not-Included-Colony-Task-List.git`。建好空仓库后，在 cmd 或 PowerShell 里直接推送即可：

```bat
cd /d D:\SteamLibrary\Mod\ColonyTaskList
git log --oneline
git push -u origin main
```

> 弹窗要求登录时：用户名填 `Zaozao-zao`，密码处粘贴 Personal Access Token（见下方“关于密码”）。
> 如果以后仓库改名/改用户名：`git remote set-url origin https://github.com/<用户名>/<仓库名>.git`。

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
2. **Choose a tag**：输入 `v1.0.11` → 点 “Create new tag: v1.0.11 on publish”。
3. **Release title**：`v1.0.11 · 性能与交互修正：暂停刷新、高分屏坐标、点击手感`
4. **描述**：复制 [CHANGELOG.md](../CHANGELOG.md) 的 v1.0.11 条目（或直接用下面给好的 Release 说明）。
5. **Attach binaries**：把 `D:\SteamLibrary\Mod\ColonyTaskList\release\ColonyTaskList-v1.0.11.zip` 拖进上传框。
6. 点 **Publish release**。
7. 链接已回填完成（v1.0.11）：工坊物品 `https://steamcommunity.com/sharedfiles/filedetails/?id=3863500315`（visibility=0 公开）已写入 `README.md` 顶栏与安装段；`docs\workshop-description.txt` 末尾已写入 GitHub 仓库地址 `https://github.com/Zaozao-zao/Oxygen-Not-Included-Colony-Task-List`。本次 v1.0.11 发布前已验证：Build 出 `v1.0.11\build\ColonyTaskList`、`ColonyTaskList-v1.0.11.zip` 已打包（workshop 内容文件夹改指 `v1.0.11\build\ColonyTaskList`，版本号 1.0.11）。
8. 提交并推送：

```bat
cd /d D:\SteamLibrary\Mod\ColonyTaskList
git add -A
git commit -m "docs: add workshop and GitHub links"
git push
```

---

## 3. 以后更新版本怎么做

1. 在 `D:\SteamLibrary\Mod\TaskListMod` 里新建下一个版本目录（沿用 `v1.0.x` 结构），改源码；
2. 把 `mod_info.yaml` 的 `version` 改成新版本号（`mod.yaml` 的 `staticID: "ColonyTaskList"` **永远不要改**）；
3. 运行 `Build.cmd`，确认 `build\ColonyTaskList\ColonyTaskList.dll` 已更新；
4. 创意工坊：退出游戏，打开 Steam 库 → 工具 → **Oxygen Not Included Uploader**，编辑/更新已有条目（或点「添加」新建），内容文件夹指向新版本构建目录，版本号填新号，名称保持一致；若上传器把它当作新物品创建，请在「我的物品」核对，保留一个条目并通知玩家订阅最新版；
5. GitHub：把新源码同步到 `D:\SteamLibrary\Mod\ColonyTaskList`（更新 `src/`、`mod.yaml`、`mod_info.yaml`、README 更新日志）→ 提交推送 → 新建 `vX.Y.Z` 的 Release 并挂上新 zip。

---

## 4. 小提醒

- **许可证**：仓库目前用 MIT（`LICENSE`），别人可自由使用/修改，只需保留版权声明；若你希望衍生作品必须开源，可换成 GPL-3.0（替换 `LICENSE` 内容并告知即可）。
- **不要把 `TaskListMod` 整个历史目录（含多个 `v1.0.x` 和旧 `README`）提交到仓库**；发布仓库就是 `D:\SteamLibrary\Mod\ColonyTaskList` 这一份干净目录，历史版本走 Git 提交记录 + Releases。
- 封面合成脚本是 `tools\make-preview.ps1`（PowerShell 5.1 + System.Drawing，脚本必须保持 UTF-8 **带 BOM**，否则中文会乱码）；脚本同时输出 `preview-512.png`（512×512 正方形备用预览，上传工具要求方图时用它）。更早的旧封面已归档为 `docs\preview-legacy-512.png`。
- `tools\upload-prep.cmd` 只做两件事：把工坊描述放进剪贴板、打开相关文件夹，不会上传任何东西。
- `.gitignore` 已忽略 `build/`、`release/`、`*.zip`：源码进仓库，成品走 Release 附件。
- 本仓库（`D:\SteamLibrary\Mod\ColonyTaskList`）已把 git 身份统一为 `Zaozao-zao <wangzaozao222@qq.com>`（包括此前的本地提交，作者/提交者都已是这个身份），可直接推送；其他目录不受影响。

# 贡献指南

欢迎提交 Issue 与 Pull Request。

## 报告问题

- 缺陷请用 Bug Report 模板，附版本、命令与日志（可加 `--debug`）
- 功能建议请用 Feature Request 模板

## 环境

- .NET SDK 版本以仓库 `global.json` 为准（当前 `11.0.100`）
- 构建：`dotnet build -c Release`
- 测试：`dotnet test`（运行器为 Microsoft Testing Platform）

## 代码规范

- 遵守根目录 `.editorconfig` 与 `AGENTS.md` 的约定
- 单文件不超过 384 行，单方法不超过 128 行（测试除外），用 `just tokei` 检查
- 依赖方向单向无环，用 `just check-deps` 检查
- 注释用中文，只解释代码无法表达的设计
- 改到逻辑时运行对应范围的测试，纯外观改动只需编译

## 提交信息

```text
<type>(<domain>): <简短描述>

<详细说明>
```

- `type`：`feat` / `fix` / `refactor` / `chore` / `docs` / `test` / `style` 等
- `domain`：修改的模块，如 `download` / `cli` / `mux` / `parser` / `serve` / `gui`
- 正文用中文，不附加 `Co-authored-by` 等元数据

## 提交前

- 有用户可见变化时更新 `CHANGELOG.md` 与 `README.md` 的最后一节
- 确保相关测试通过

## 发布

`v*` 标签触发的 `release.yml` 负责发版，同时向 nuget.org 推送 `BBDownNext`（全局工具）与 `BBDownNext.Core`（库）。

- 采用 nuget.org 可信发布：`NuGet/login@v1` 用 GitHub OIDC 换取一小时有效的临时 key，不保存长期 API key
- 仓库 secret 需配置 `NUGET_USER`（nuget.org 账号名，不是邮箱）
- nuget.org 侧的可信策略须指向本仓库与工作流文件 `release.yml`；策略留空环境时不要给作业加 `environment`

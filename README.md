# Tasksmith

タスク管理SaaS(Linear/Jiraの簡易版)を段階的に育てる学習プロジェクト。
設計方針・開発ステージ・規約は [.claude/CLAUDE.md](.claude/CLAUDE.md) を参照。

## 必要環境

- .NET 10 SDK
- Node.js 24+
- Docker(PostgreSQL 用)

## セットアップ

```bash
# DB 起動
docker compose up -d

# マイグレーション適用
dotnet ef database update -p src/Backend/Infrastructure -s src/Backend/Api

# API 起動 (http://localhost:5009, API ドキュメント: /scalar)
dotnet run --project src/Backend/Api

# フロントエンド起動 (http://localhost:5173, /api は API へプロキシ)
npm install --prefix src/Frontend
npm run dev --prefix src/Frontend
```

## テスト

```bash
dotnet test                          # バックエンド(ユニット + 統合)
npm run test --prefix src/Frontend   # フロントエンド
```

## CI

`.github/workflows/ci.yml` が push (main) と Pull Request で実行される。

- **backend**: `dotnet build` (Release) / `dotnet format --verify-no-changes` / `dotnet test`
- **frontend**: `npm ci` / `npm run lint` / `npm test` / `npm run build`

統合テストは SQLite (in-memory) を使うため、CI では PostgreSQL コンテナを起動しない。

GitHub へ push 後、以下のバッジを追加できる(`OWNER` を自分のアカウント名に置換):

```markdown
![CI](https://github.com/OWNER/Tasksmith/actions/workflows/ci.yml/badge.svg)
```

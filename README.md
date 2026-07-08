# Tasksmith

![CI](https://github.com/kuuuya/Tasksmith/actions/workflows/ci.yml/badge.svg)

タスク管理SaaS(Linear/Jiraの簡易版)を段階的に育てる学習プロジェクト。
機能追加の圧力で設計を進化させることを目的とし、モジュラーモノリスで構築している。
汎用の開発方針・規約は [.claude/CLAUDE.md](.claude/CLAUDE.md)、設計判断の記録は [docs/adr/](docs/adr/) を参照。

## 設計の学習ステージ

1. 単純なタスクCRUD(あえて素朴に作る)
2. ワークフロー/状態遷移(遷移ルールを Domain に置く)
3. 繰り返しタスク・期限・リマインダー(時刻の抽象化、バックグラウンドジョブ)
4. チーム・権限・共有(認可の配置、集約境界の見直し)
5. アクティビティログ・通知(ドメインイベント、Outbox パターン)
6. 監査履歴・Undo(部分的なイベントソーシング)

各ステージで下した設計判断は `docs/adr/` に ADR として記録している。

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

> **注意(セキュリティ)**: `appsettings.json` の JWT 署名鍵と DB パスワードは
> 開発用のデフォルト値。本番では環境変数(`Jwt__SigningKey`、接続文字列)や
> user-secrets で上書きし、リポジトリの値は決して使わないこと。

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

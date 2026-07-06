# 0001: Stage 1 初期アーキテクチャ

日付: 2026-07-06
ステータス: 採用

## 背景

設計力向上を目的とした学習プロジェクトとして、タスク管理SaaSを段階的に育てる。
Stage 1(単純なタスクCRUD)の出発点となる構成を決める必要がある。
後続ステージで設計が壊れる圧力を受けることが目的なので、最初から作り込みすぎないこと。

## 決定

- レイヤー構成は Api / Application / Domain / Infrastructure の4プロジェクト
- リポジトリパターンは使わず、Application が `IAppDbContext` 経由で EF Core を直接利用する
  (DbContext 実装は Infrastructure に置き、参照方向は Infrastructure → Application に保つ)
- エラー処理は `Result<T>` パターン。NotFound などの業務上の失敗を例外で表現しない
- エンティティ(`TaskItem`)は private setter + メソッド経由の状態変更で不変条件を守る
- 現在時刻は `TimeProvider` を DI し、エンティティのメソッドには `now` を引数で渡す
- Stage 1 の完了状態は `IsCompleted`(bool)のみ。Stage 2 で `TaskStatus` へ置き換える前提
- 統合テストは WebApplicationFactory + SQLite in-memory で実行する。
  SQLite は `DateTimeOffset` の並べ替えを直接サポートしないため、
  SQLite 使用時のみ `DateTimeOffsetToBinaryConverter` を適用する(本番の PostgreSQL には影響しない)

## 検討した代替案

- **リポジトリパターン**: CLAUDE.md の方針どおり不採用。EF Core 自体が Unit of Work + Repository であり、抽象化の重複になる
- **統合テストに Testcontainers(PostgreSQL)**: 本番同等の検証ができるが、Stage 1 では Docker 依存の重さが見合わない。DB 固有機能を使い始めた段階で再検討する
- **完了状態を最初から enum にする**: Stage 2 の「素朴な設計が壊れる」体験を消してしまうため、あえて bool にする

## 影響

- Stage 2 で `IsCompleted` → `TaskStatus` の移行(スキーマ変更 + データ移行)が必要になる(意図した負債)
- SQLite と PostgreSQL の挙動差はコンバータで吸収しているが、DB 固有機能(JSON列、全文検索など)を使う場合は統合テスト戦略の見直しが必要

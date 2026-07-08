# CLAUDE.md

汎用の開発方針・規約。個々のプロジェクト固有の情報(概要・技術スタック・
ディレクトリ構成・コマンド・ドメイン用語など)は `CLAUDE.local.md` を参照する。

## 設計判断の記録(ADR)

* アーキテクチャに関わる判断をしたら、実装前に ADR を書く
* 1判断1ファイルで記録する(構成: 背景 / 決定 / 検討した代替案 / 影響)
* ファイル名: `NNNN-<kebab-case-title>.md`
* 機能追加の圧力で既存設計が破綻したら、それは失敗ではなく学習機会。
  リファクタリング前に必ず ADR で判断を記録する

## アーキテクチャのルール

### バックエンド

* ユースケースは Application Service として実装する
* API 層はスリムに保ち、エンドポイント定義、認証・認可、入出力の変換に集中する
* Application 層はユースケースの流れを制御する
* Domain 層はビジネスルールを表現し、外部依存を持たない
* Infrastructure 層は DB、外部サービス、通知、メール送信などを実装する
* DB アクセスは EF Core の DbContext を経由する
* トランザクション境界は Application Service 単位で管理する
* ビジネスロジックを Minimal API のエンドポイントに書かない
* モジュール間の参照は公開インターフェース経由とする

### フロントエンド

* React コンポーネントは関数コンポーネントで実装する
* API 通信は feature または shared の API モジュールに集約する
* サーバー状態は TanStack Query、フォーム状態は React Hook Form で管理する
* 入力バリデーションは Zod で定義する
* ページ固有ロジックは `pages/`、機能固有ロジックは `features/` に配置する
* 共通 UI、hooks、utils、types は `shared/` に配置する
* コンポーネントにビジネスロジックを詰め込まない

## バックエンド設計方針

### Application Service

* ユースケースごとにサービスメソッドを定義する
* 例: `ProjectService.CreateAsync`、`TaskService.ChangeStatusAsync`
* 入力には Request DTO、出力には Response DTO または Result<T> を使用する
* DbContext を直接利用してデータ取得・更新を行う
* 複雑なビジネス判断は Domain オブジェクトへ委譲する

### Domain

* エンティティは業務上の不変条件を守る(状態遷移ルールは Domain に置く)
* 状態変更はメソッド経由で行う
* 値オブジェクトは不正な値を生成できないようにする
* ドメインイベントは重要な状態変化を表現する
* 現在時刻は `TimeProvider` を注入して取得し、`DateTime.Now` を直接使わない
* 永続化や通知などの実装詳細を含めない

### Infrastructure

* DbContext、EntityTypeConfiguration、外部サービス実装を配置する
* メール、通知、ファイル保存などは Application のインターフェースを実装する
* EF Core の設定は Fluent API を優先する

## コーディング規約

### バックエンド命名規則

* Application Service: `[Entity]Service`
* Request DTO: `Create[Entity]Request`、`Update[Entity]Request`
* Response DTO: `[Entity]Response`、`[Entity]DetailResponse`
* Validator: `[Request]Validator`
* Entity: 業務用語に合わせた単数形

### フロントエンド命名規則

* コンポーネント: `PascalCase`、hooks: `useXxx`
* 型定義: `Xxx`, `XxxDto`, `XxxFormValues`
* API 関数: `fetchXxx`, `createXxx`, `updateXxx`
* ファイル名は原則 `kebab-case` とする

### 共通方針

* DTO には record を使用する
* DI にはプライマリコンストラクタを使用する
* TypeScript では `any` を避け、明示的な型定義を優先する
* エラー処理には Result<T> パターンを使用し、フロー制御に例外を使わない
* ファイルスコープ namespace を使用する
* 非同期メソッドには CancellationToken を渡す
* AutoMapper は使用せず、明示的にマッピングする

## 採用しないパターン

現時点の方針。要件の変化に伴い ADR を書いた上で見直してよい。

* CQRS / Mediator
* リポジトリパターン
* AutoMapper
* ビジネスロジックの例外制御
* ストアドプロシージャ
* React class component
* グローバル状態への過度な依存

## バリデーション

* バックエンドのリクエスト検証は FluentValidation、フロントエンドは Zod で行う
* バックエンドの検証を正とし、フロントエンド検証は UX 向上目的とする
* フロントエンドとバックエンドの検証ルールに差異が出ないよう注意する

## テスト

* バックエンドのユニットテストは Domain と Application Service を中心に行う
* バックエンドの統合テストは WebApplicationFactory を使用する
* フロントエンドのテストは Vitest + React Testing Library を使用する
* 状態遷移ルールと権限制御は必ずユニットテストで網羅する
* テスト名は `[対象]_[シナリオ]_[期待結果]` とする

## Git ワークフロー

* ブランチ名: `feature/`、`bugfix/`、`hotfix/`
* コミット形式: `type: description`(`feat`, `fix`, `refactor`, `test`, `docs`)
* 変更前にブランチを作成し、コミット前にテストと `dotnet format` を実行する

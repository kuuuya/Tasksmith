# 0005: ドメインイベントとOutboxパターン

日付: 2026-07-07
ステータス: 採用

## 背景

Stage 5 でアクティビティログと通知を導入する。「タスクが作成/完了された」という事実に
反応する処理が増えるため、TaskService に直接書くと肥大化する。ドメインイベントで
関心を分離しつつ、イベントの処理タイミング(同期/非同期)を段階的に進化させる。

学習目的のため、**2段階でコミットを分ける**:

1. **同期版**: ハンドラをタスク更新と同一トランザクション内で即時実行する
2. **Outbox版**: イベントを同一トランザクションで Outbox テーブルへ保存し、
   バックグラウンドプロセッサが非同期にハンドラを実行する

## 決定

### ドメインイベントの表現

- `IDomainEvent`(マーカー + OccurredAt)と `Entity` 基底クラス(イベント収集)を Domain に置く
- エンティティのメソッドがイベントを Raise する: `TaskItem.Create` → `TaskCreatedEvent`、
  `TryChangeStatus` → `TaskStatusChangedEvent`
- 誰が操作したかをイベントに含めるため、`TryChangeStatus` は actorUserId を引数で受け取る
- イベントは過去形で命名し、不変の record で表現する

### ハンドラとディスパッチ

- MediatR は使わない(CLAUDE.md の方針)。`IDomainEventHandler<TEvent>` と
  自前の `IDomainEventDispatcher` を Application に定義する
- ハンドラ:
  - ActivityLog 書き込み(作成・状態変更)
  - Notification 書き込み(作成時と完了時に、操作者以外のワークスペースメンバーへ)
- Application Service が SaveChanges の**前に**ディスパッチし、ハンドラが追加した
  エンティティも同じ SaveChanges で永続化する(同期版 = 完全に同一トランザクション)

### 同期版 → Outbox 版の差し替え(コミット2)

- `IDomainEventDispatcher` の実装を `InlineDomainEventDispatcher`(即時実行)から
  `OutboxDomainEventDispatcher`(OutboxMessages へ JSON 保存)へ差し替える
- `OutboxProcessor` が未処理メッセージをポーリング(5秒間隔)し、デシリアライズして
  **同じハンドラ**を実行する。ハンドラのコードは一切変わらない
- 失敗したメッセージは Error を記録して先へ進む(リトライ回数制限・バックオフは今後の課題)
- 配信保証は at-least-once。ハンドラは再実行され得る前提で設計する

### 同期のまま残すもの

- 繰り返しタスクの次回生成はイベントに載せず TaskService に残す。
  「完了したら次回分が即座に存在する」ことは業務ルールであり、結果整合で遅れて
  現れてよい副作用(通知など)とは性質が違う。同期/非同期の境界の判断基準として記録する

## 検討した代替案

- **MediatR の INotification**: CLAUDE.md で不採用。仕組みを自作することで
  ディスパッチの中身(ハンドラ解決・実行順)を学ぶ
- **SaveChanges インターセプタで自動ディスパッチ**: 暗黙的すぎて追いにくい。
  Application Service がユースケースの流れを制御する方針に合わせ、明示的に呼ぶ
- **最初から Outbox**: 同期版の「トランザクションは簡単だが、処理が増えるほど
  リクエストが遅く・壊れやすくなる」問題を先に体験するため、段階を踏む
- **メッセージブローカー (RabbitMQ 等)**: プロセス外配信が必要になるまで DB ポーリングで十分

## 影響

- 通知・アクティビティは Outbox 版では数秒遅れて現れる(結果整合)。
  フロントエンドはポーリングで取得する
- タスク削除のログは今回対象外(タスク参照が消えるため、スナップショット設計が必要になったら追加)
- Outbox のイベント型解決は型名文字列に依存する。イベント record のリネーム時は注意

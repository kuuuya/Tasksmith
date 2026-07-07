# 0003: 繰り返しタスクとリマインダーの設計

日付: 2026-07-07
ステータス: 採用

## 背景

Stage 3 で繰り返しタスクとリマインダーを導入する。決めることは3つ:
繰り返しをどうモデリングするか、次回タスクをいつ生成するか、
リマインダー送信という「時間で動く処理」をどこに置くか。

## 決定

### 繰り返しのモデリング

- `RecurrenceType` enum(None / Daily / Weekly / Monthly)を `TaskItem.Recurrence` に持たせる
- 「繰り返しタスクには期限が必須」を Domain の不変条件とする(次回の期限が計算できないため)
- DB には文字列で保存する(ADR 0002 と同じ理由)

### 次回タスクの生成タイミング

- **完了時に次回タスクを1件生成する**(`TaskItem.CreateNextOccurrence`)
- 生成は Application Service(`TaskService.ChangeStatusAsync`)が Done 遷移の成功後に行う。
  エンティティは自分自身のコレクションに追加できないため、生成物の永続化は Application の責務
- 次回の期限は現在の期限からの単純加算(Daily +1日 / Weekly +7日 / Monthly +1ヶ月)。
  期限をだいぶ過ぎてから完了した場合、次回タスクが最初から期限切れになり得るが、
  「予定していたリズムを守る」挙動として許容する

### リマインダー

- `IReminderNotifier` インターフェースを Application に定義し、Infrastructure がログ出力で実装する
  (Stage 5 で本物の通知に差し替えるポート)
- 対象: 期限が24時間以内(または超過)、Done 以外、未送信のタスク
- 送信済み管理は `TaskItem.ReminderSentAt` で行い、期限が変更されたらリセットする
- 定期実行は `ReminderBackgroundService`(`BackgroundService` + `PeriodicTimer`、5分間隔)。
  ホスティングの関心事なので Api プロジェクトに置く。判定ロジックは Application の
  `ReminderService` に置き、`TimeProvider` 注入で時刻を操作したテストを可能にする
- BackgroundService はスコープを作って Scoped な `ReminderService` を解決する
  (シングルトンから DbContext を直接掴まない)

## 検討した代替案

- **RRULE(iCalendar)や間隔付きの値オブジェクト**: 表現力は高いが現要件は4種で足りる。
  「隔週」等が必要になった時点で `RecurrenceRule` 値オブジェクトへ昇格させる
- **次回タスクの事前生成(N件先まで作る)**: 一覧に未来のタスクが並んでノイズになる。
  生成数の管理も必要になるため見送り
- **仮想オカレンス(実体を作らず表示時に展開)**: 読み取りは綺麗だが、個々のタスクの
  編集・完了の扱いが一気に複雑になる。カレンダー表示が必要になったら再検討
- **リマインダー送信履歴を別テーブルに持つ**: 複数回リマインドや監査が必要なら適切だが、
  現状は「1タスク1回」なので列で足りる。Stage 5(通知)で再検討する
- **Quartz.NET / Hangfire**: cron 式やジョブ永続化が必要になるまで標準の
  `BackgroundService` で十分

## 影響

- 完了(Done)への遷移が「タスクが増える」副作用を持つようになった。
  Stage 5 でドメインイベント(TaskCompleted)に整理する候補
- テストでは Hosted Service を無効化し、`ReminderService` を直接テストする
- マイグレーション: `Recurrence`(text, 既定 'None')と `ReminderSentAt`(nullable)を追加

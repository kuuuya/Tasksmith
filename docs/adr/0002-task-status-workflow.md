# 0002: タスク状態遷移の設計

日付: 2026-07-07
ステータス: 採用

## 背景

Stage 2 で `IsCompleted`(bool)を `TaskStatus`(Todo / InProgress / InReview / Done)へ
置き換える。「どの状態からどの状態へ遷移できるか」というルールをどこに置くかを決める必要がある。

## 決定

- `TaskStatus` enum と遷移ルールは Domain 層に置く
- 遷移ルールは `TaskWorkflow` 静的クラスの遷移マップ(`Dictionary<TaskStatus, TaskStatus[]>`)で表現する
  - Todo → InProgress
  - InProgress → InReview / Todo(着手の取り消し)
  - InReview → Done / InProgress(差し戻し)
  - Done → InProgress(再開)
- `TaskItem.TryChangeStatus` は遷移可否を bool で返す。不正遷移を例外で表現しない
  (CLAUDE.md「フロー制御のために例外を使用しない」に従う)
- Application 層は false を `Result` の Conflict エラーへ変換し、API は 409 Conflict を返す
- API は `POST /api/tasks/{id}/status` の1エンドポイントに集約する
  (`/complete` `/reopen` のような遷移ごとのエンドポイントは状態が増えると爆発するため廃止)
- DB には enum を文字列(`"Todo"` など)で保存する。数値保存は enum の並び替えで壊れ、
  SQL を直接読むときの可読性も低いため
- JSON では camelCase 文字列(`"inProgress"` など)でシリアライズする
- フロントエンドにも遷移マップを複製する(セレクタに遷移可能な選択肢だけを出すため)。
  バリデーション同様「バックエンドが正、フロントは UX 目的の複製」という既存方針に従い、
  双方のマップに同期コメントを残す

## 検討した代替案

- **エンティティ内の switch 式で遷移判定**: 遷移が増えると `TaskItem` が肥大化する。
  マップなら一覧性があり、テストも表駆動にできる
- **State パターン(状態ごとのクラス)**: 状態ごとに振る舞いが大きく異なる場合は有効だが、
  現状は「遷移の可否」しか差がないため過剰
- **フロントに遷移ルールを持たせず、API が遷移可能な状態一覧を返す(HATEOAS 風)**:
  重複は消えるが、Stage 2 の学習範囲を超える。ルールが複雑化したら再検討する
- **不正遷移で例外を投げる**: 不正遷移は「起こり得る業務上の失敗」であり、
  プログラミングエラーではないため Result で表現する

## 影響

- `IsCompleted` 列は廃止。マイグレーションで `false → Todo` / `true → Done` にデータ移行する
- 既存の `/complete` `/reopen` エンドポイントは削除(破壊的変更だが、利用者はまだ自分だけ)
- `System.Threading.Tasks.TaskStatus` と名前が衝突するため、Domain 名前空間の外では
  `using TaskStatus = Tasksmith.Domain.Tasks.TaskStatus;` のエイリアスが必要になる

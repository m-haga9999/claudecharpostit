# claudecharpostit

明日の予定などを書いておける、Windows 用の付箋アプリ「Clawd めも」です。
主役はメモで、右下の角に小さなオレンジの Clawd がチャームとして（動かない絵で）座っています。

## つかいかた

| 操作 | 動き |
|---|---|
| メモの部分をクリックして入力 | 入力すると自動で保存。閉じて開き直しても残っている |
| 上の濃い黄色の帯をドラッグ | 付箋を移動 |
| ふちや角をドラッグ | 大きさを変える |
| 右上の ●（オレンジ） / ○ | 最前面に表示のオン / オフ（最初はオン） |
| 右上の － | 最小化（タスクバーのボタンで元に戻る） |
| 右上の × | 閉じる（メモは保存される） |
| 上の帯を右クリック | 最前面に表示・文字の大きさ（小 / 中 / 大）・Windows の起動時に表示・閉じる |

左下には最後に更新した日時が出ます。貼り付けは書式なしの文字だけになります。

メモは `%LOCALAPPDATA%\ClawdMemo\memo.txt`（UTF-8）に保存されます。
初めて起動したときは「明日の予定：契約台帳の作成タスク」が入った状態で始まります。

## ビルド

Windows に標準で入っている C# コンパイラ（.NET Framework 4）を使うので、追加のインストールは不要です。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

`bin\ClawdMemo.exe` ができます。

## インストール / アンインストール

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

`%LOCALAPPDATA%\Programs\ClawdMemo` に配置し、スタートメニューに「Clawd めも」を追加して起動します。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1
```

※ アンインストールすると、保存したメモも消えます。残したい内容は先にコピーしてください。

※ ファンが作った非公式のアプリです。

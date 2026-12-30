# 会議室予約アプリ 作成手順書(Power Apps + SharePoint)

客先のMicrosoft 365環境で、自社用SharePointサイトと Power Apps を使って作るための手順です。上から順に進めてください。

- 画面の名称は、更新により多少違うことがあります。
- 名前(リスト、列、コントロール)は**半角英字で、書かれているとおり**に付けてください。数式が名前で参照しています。
- この手順書の画面と数式は、サンプル環境の Power Apps と SharePoint で、所有者1人のアカウントを使って登録、重複確認、変更、削除まで動作を確認済みです。同じ枠への20件同時の書き込みで1件だけ残ること(5回とも)と、開始がずれて重なる同時予約が自動で取り消されることも確認しました。所有者以外の権限と、複数人が別々のPCから同時に使う場合は未確認なので、手順7のテストを必ず行ってください。
- 数式は、左上のプロパティ欄で対象を選び、数式バーの中身を**すべて消してから**貼り付けます。

## 1. できあがるもの

| 画面 | 内容 |
|---|---|
| scrDay | 空き状況。縦に時刻、横は「1日(全室)」なら会議室、「週」なら1室の月〜日。空き枠を押すと予約、予約を押すと内容表示 |
| scrAsk | 定期予約を押したとき、「この回のみ」か「定期的なアイテム全体」かを選ぶ |
| scrEdit | 予約の登録、変更、削除。定期予約もここで登録 |

- 予約は30分単位、8:00〜20:00(手順3の数式の数字で変更可)。空き枠を押したときの長さは30分で、終了時刻を選び直せる
- 予約者には、操作している人の姓が自動で入る。同じ姓の人がいる場合は、画面で書き足して区別できる
- 定期予約の種類は次のとおり。1度に最大100回、1年以内

| 種類 | 間隔 | 内容 |
|---|---|---|
| 毎日 | 1〜12日ごと | |
| 毎週 | 1〜12週ごと | 曜日を複数選べる。週は月曜始まりで数える。平日すべてなら月〜金を選ぶ |
| 毎月(同じ日) | 1〜12か月ごと | 31日など、その日がない月は月末 |
| 毎月(第N曜日) | 1〜12か月ごと | 日付から自動で決まる。第5がない月は飛ばす |
| 毎月(最終曜日) | 1〜12か月ごと | 日付と同じ曜日の、その月の最後の日 |

- 終わり方は「終了日」か「回数」。「終了日なし」はない。続ける場合は期限前に登録し直す
- 最初の日付が曜日などの条件に合わない場合は、その後の最初に合う日から始まる
- 祝日は考慮しない。不要な回は個別に削除する
- 「全体」の変更は、用件、予約者、会議室、時刻を今日以降の全回に反映する。個別に変えた回も同じ内容にそろう。1回でも他の予約と重なれば何も変更しない
- 日付、曜日、間隔をまとめて変えるときは、「今日以降をすべて削除」してから登録し直す

## 2. SharePointリストを作る

自社用サイトで「新規」→「リスト」→「空白のリスト」を選びます。

> 日本語のサイトでは、最初からある列が「タイトル」と表示されます。**両方のリストで、列名を `Title` に変えてください。** 列の見出し →「列の設定」→「名前の変更」(なければ「リストの設定」で「タイトル」列を開いて列名を変更)。数式が `Title` という名前で参照しているためです。

### 2-1. Rooms(会議室)

| 列名 | 種類 | 備考 |
|---|---|---|
| Title | 最初からある列 | 会議室名 |
| RoomNo | 数値 | 小数点以下0桁 |

次の3件を登録します。RoomNoは**1からの連番**にしてください(画面の列の位置に使います)。

| Title | RoomNo |
|---|---|
| 会議室A | 1 |
| 会議室B | 2 |
| 会議室C | 3 |

### 2-2. Reservations(予約)

| 列名 | 種類 | 内容 |
|---|---|---|
| Title | 最初からある列 | 用件 |
| RoomNo | 数値(小数0桁) | 会議室の番号 |
| DateKey | 数値(小数0桁) | 日付。2027年1月6日 → 20270106 |
| StartMin | 数値(小数0桁) | 開始。0時からの分数。9:00 → 540 |
| EndMin | 数値(小数0桁) | 終了。同上 |
| Organizer | 1行テキスト | 予約者名 |
| OwnerEmail | 1行テキスト | 登録した人のアカウント |
| SeriesId | 1行テキスト | 登録ごとの番号。R- で始まれば定期予約 |
| SlotKey | 1行テキスト | 会議室-日付-開始。例: 1-20270106-540。同じ枠への2件目をSharePointに拒否させるための列 |

日付と時刻を数値にしているのは、時差によるずれを防ぎ、件数が増えても正しく検索できるようにするためです。

### 2-3. Reservationsの設定

「設定(歯車)」→「リストの設定」を開きます。

1. **インデックス付きの列**: `DateKey` と `SeriesId` をそれぞれ追加する(件数が5,000件を超えても検索できるようにするため)。
2. **固有の値**: `SlotKey` 列を開き、「固有の値を適用する」を「はい」にして「OK」。インデックスを作るか聞かれたら「OK」を押す。**同時予約による重複を防ぐ要なので、必ず設定してください。**
3. **詳細設定 → アイテムごとの権限**:
   - 読み取りアクセス権: すべてのアイテム
   - 作成/編集のアクセス権: ユーザー自身のアイテムを作成/編集
4. 利用者の権限は「投稿」にする。「編集」やフルコントロールの人は、3の制限を受けず他人の予約を変更できることがあります。

> 予約は必ずアプリから登録してください。リストに直接入力すると、重複チェックが働きません。

## 3. アプリを作り、起動時の処理を入れる

1. Power Apps(make.powerapps.com)を開き、右上の**環境**が客先で許可されたものか確認する。
2. 「作成」→「空のキャンバス アプリ」→ 形式は**タブレット**、名前は「会議室予約」。
3. 左の「データ」→「データの追加」→ SharePoint → 自社用サイト → `Rooms` と `Reservations` を選ぶ。
4. 「設定」→「全般」→「データ行の制限」を **2000** にする。
5. 画面を3つにし、名前を `scrDay`、`scrAsk`、`scrEdit` にする。`App` の `StartScreen` に `scrDay` と入れると、並び順に関係なく `scrDay` から始まる。
6. 左のツリーで `App` を選び、OnStart に貼り付ける。**管理者のアドレスを書き換える**こと。表示名(Teamsなどに出る名前)が「太郎 山田」のように名が先の環境では、`gFamilyFirst` を `false` にする。

`App.OnStart`

```powerfx
Set(gReady, false); // 準備が終わるまで表を作らない
Set(gOpen, 480);   // 開始 8:00 (分)
Set(gClose, 1200); // 終了 20:00 (分)
Set(gStep, 30);    // 予約の単位 (分)
Set(gMe, Lower(User().Email));
Set(gIsAdmin, gMe in ["admin1@example.com", "admin2@example.com"]); // 管理者。小文字で書く
Set(gFamilyFirst, true); // 表示名が「姓 名」の順なら true、「名 姓」の順なら false
Set(gMyName, With({names: Split(Trim(Substitute(User().FullName, "　", " ")), " ")},
    If(gFamilyFirst, First(names).Value, Last(names).Value)));
Set(gDate, Today());
Set(gView, 0);     // 0 = 1日(全室)、1以上 = その番号の会議室の週表示
ClearCollect(colRooms, ForAll(Sort(Rooms, RoomNo) As r, {RoomNo: r.RoomNo, Name: r.Title}));
ClearCollect(colViews, {V: 0, Label: "1日(全室)"});
Collect(colViews, ForAll(colRooms As m, {V: m.RoomNo, Label: "週: " & m.Name}));
ClearCollect(colTimes,
    ForAll(Sequence((gClose - gOpen) / gStep + 1),
        With({m: gOpen + (Value - 1) * gStep},
            {T: m, Label: Text(RoundDown(m / 60, 0)) & ":" & Text(Mod(m, 60), "00")})));
Set(gReady, true)
```

7. `App` の「…」→「OnStart を実行します」を押す。**以後、アプリを開き直したときも、作業前に必ず押してください。**

> コントロールは、「挿入」の中の**「クラシック」**にあるものを使ってください。新しい(モダン)コントロールはプロパティ名が違い、数式がそのままでは動きません。

### 画面をまとめて貼り付ける方法(おすすめ)

手順4〜6の画面は、`会議室予約_画面定義.yaml` を貼り付けると一度に作れます。

1. 手順3の1〜4、6、7を済ませる(画面はまだ作らない。データの追加と OnStart の実行が先)。
2. `会議室予約_画面定義.yaml` をメモ帳などで開き、すべて選んでコピーする。
3. Power Apps の左のツリーで、最初からある画面(Screen1)を選び、Ctrl + V を押す。`scrAsk`、`scrDay`、`scrEdit` が追加される。
4. `App` の `StartScreen` に `scrDay` と入れる。空の Screen1 は、「…」→「削除」で消す。
5. 右のアプリ チェッカー(聴診器の形)で、「数式」にエラーがないことを確認し、手順7のテストに進む。

貼り付けがうまくいかない場合は、手順4〜6のとおり1つずつ作ってください。

## 4. 空き状況の画面(scrDay)

### 4-1. 上部の操作

| 種類 | 名前 | X | Y | 幅 | 高さ | Text |
|---|---|---|---|---|---|---|
| ボタン | btnPrev | 20 | 15 | 60 | 40 | "<" |
| 日付の選択 | dpDay | 90 | 15 | 200 | 40 | |
| ボタン | btnNext | 300 | 15 | 60 | 40 | ">" |
| ボタン | btnToday | 370 | 15 | 90 | 40 | "今日" |
| ボタン | btnReload | 470 | 15 | 90 | 40 | "更新" |
| ドロップダウン | ddView | 580 | 15 | 260 | 40 | |
| ラベル | lblRange | 860 | 15 | 400 | 40 | (下の数式) |
| タイマー | tmrReload | 0 | 0 | 1 | 1 | |
| タイマー | tmrStart | 0 | 0 | 1 | 1 | |

`btnReload.OnSelect`

```powerfx
Refresh(Reservations);
Set(gTodayKey, Year(Today()) * 10000 + Month(Today()) * 100 + Day(Today()));
Set(gMonday, DateAdd(gDate, 1 - Weekday(gDate, StartOfWeek.Monday), TimeUnit.Days));
// 表の列。1日表示は会議室ごと、週表示は月〜日
ClearCollect(colCols,
    If(gView = 0,
        ForAll(colRooms As m,
            {Col: m.RoomNo, Title: m.Name, RoomNo: m.RoomNo, DKey: Year(gDate) * 10000 + Month(gDate) * 100 + Day(gDate)}),
        ForAll(Sequence(7),
            With({d: DateAdd(gMonday, Value - 1, TimeUnit.Days)},
                {Col: Value, Title: Month(d) & "/" & Day(d) & "(" & Mid("月火水木金土日", Value, 1) & ")",
                 RoomNo: gView, DKey: Year(d) * 10000 + Month(d) * 100 + Day(d)}))));
Set(gViewFrom, Min(colCols, DKey));
Set(gViewTo, Max(colCols, DKey));
ClearCollect(colDay,
    ForAll(Filter(Reservations, DateKey >= gViewFrom && DateKey <= gViewTo) As r,
        {Id: r.ID, Title: r.Title, RoomNo: r.RoomNo, DateKey: r.DateKey, StartMin: r.StartMin,
         EndMin: r.EndMin, Organizer: r.Organizer, OwnerEmail: r.OwnerEmail, SeriesId: r.SeriesId}));
// 時間が重なっている予約(通常は0件)。表で赤く示す
ClearCollect(colDup,
    ForAll(Filter(colDay As a, CountRows(Filter(colDay As b, b.Id <> a.Id && b.RoomNo = a.RoomNo && b.DateKey = a.DateKey
            && b.StartMin < a.EndMin && b.EndMin > a.StartMin)) > 0) As d, {Id: d.Id}));
Set(gCols, CountRows(colCols) + 1);
ClearCollect(colGrid,
    ForAll(Sequence(((gClose - gOpen) / gStep + 1) * gCols),
        With({cRow: RoundDown((Value - 1) / gCols, 0), cCol: Mod(Value - 1, gCols)},
            With({cT: gOpen + (cRow - 1) * gStep, cRoom: LookUp(colCols, Col = cCol).RoomNo, cKey: LookUp(colCols, Col = cCol).DKey},
                {Row: cRow, Col: cCol, T: cT, RoomNo: cRoom, DKey: cKey,
                 R: LookUp(colDay, cRow > 0 && cCol > 0 && RoomNo = cRoom && DateKey = cKey && StartMin <= cT && EndMin > cT)}))))
```

`btnPrev.OnSelect`

```powerfx
Set(gDate, DateAdd(gDate, If(gView = 0, -1, -7), TimeUnit.Days)); Select(btnReload)
```

`btnNext.OnSelect`

```powerfx
Set(gDate, DateAdd(gDate, If(gView = 0, 1, 7), TimeUnit.Days)); Select(btnReload)
```

`btnToday.OnSelect`

```powerfx
Set(gDate, Today()); Select(btnReload)
```

`dpDay.DefaultDate`

```powerfx
gDate
```

`dpDay.OnChange`

```powerfx
If(!IsBlank(dpDay.SelectedDate) && dpDay.SelectedDate <> gDate, Set(gDate, dpDay.SelectedDate); Select(btnReload))
```

`ddView.Items` (右側の「値」は Label)

```powerfx
colViews
```

`ddView.Default`

```powerfx
LookUp(colViews, V = gView).Label
```

`ddView.OnChange`

```powerfx
If(ddView.Selected.V <> gView, Set(gView, ddView.Selected.V); Select(btnReload))
```

`lblRange.Text`

```powerfx
If(gView = 0,
    Month(gDate) & "/" & Day(gDate) & "(" & Mid("月火水木金土日", Weekday(gDate, StartOfWeek.Monday), 1) & ")",
    LookUp(colCols, Col = 1).Title & "〜" & LookUp(colCols, Col = 7).Title)
```

`scrDay.OnVisible`

```powerfx
If(gReady, Select(btnReload))
```

tmrStart は、起動時の準備(OnStart)が終わったら表を作るためのものです。これがないと、画面が先に開いたとき、最大1分ほど表が崩れます。`Duration` を `100`、`Repeat` を `false`、`AutoStart` を `false`、`Start` を `gReady`、`Visible` を `false` にします。

`tmrStart.OnTimerEnd`

```powerfx
Select(btnReload)
```

tmrReload は、他の人の予約を1分ごとに反映するためのものです。`Duration` を `60000`、`Repeat` を `true`、`AutoStart` を `true`、`Visible` を `false` にします。

`tmrReload.OnTimerEnd`

```powerfx
If(gReady, Select(btnReload))
```

### 4-2. 予約の表

1. 「挿入」→「ギャラリー」→「空の垂直ギャラリー」。名前は `galGrid`。
2. X=20、Y=65、幅=1326、高さ=695、`TemplateSize`=27、`TemplatePadding`=0。
3. ギャラリーの中(鉛筆アイコン)にクラシックのボタンを**1つだけ**入れ、名前を `btnCell` にする。X=0、Y=0、幅=`Parent.TemplateWidth`、高さ=`Parent.TemplateHeight`、`Size`=11、`BorderThickness`=1、`BorderColor`=`RGBA(221,225,231,1)`、角の半径(Radius)4つは0。

`galGrid.Items`

```powerfx
colGrid
```

`galGrid.WrapCount`

```powerfx
gCols
```

`btnCell.Text`

```powerfx
If(
    ThisItem.Row = 0, LookUp(colCols, Col = ThisItem.Col).Title,
    ThisItem.Col = 0, LookUp(colTimes, T = ThisItem.T).Label,
    IsBlank(ThisItem.R.Id), "",
    // 最初の段に「用件 (予約者)」を出す。長いと折り返して欠けるので、列の幅に合わせて切る
    ThisItem.T = ThisItem.R.StartMin,
        With({n: If(gView = 0, 18, 7), m: If(gView = 0, 9, 4), title: ThisItem.R.Title, org: ThisItem.R.Organizer},
            With({who: If(Len(org) > m, Left(org, m - 1) & "…", org)},
                If(StartsWith(ThisItem.R.SeriesId, "R-"), "↻ ", "")
                    & If(Len(title) + Len(who) > n, Left(title, n - 1 - Len(who)) & "…", title)
                    & " (" & who & ")")),
    "")
```

`btnCell.Fill`

```powerfx
If(
    // 週表示では、今日の見出しに色を付ける
    ThisItem.Row = 0 && gView > 0 && ThisItem.DKey = gTodayKey, RGBA(255, 236, 170, 1),
    ThisItem.Row = 0 || ThisItem.Col = 0, RGBA(245, 246, 248, 1),
    // 重複している予約は赤
    !IsBlank(ThisItem.R.Id) && !IsBlank(LookUp(colDup, Id = ThisItem.R.Id).Id), RGBA(245, 170, 165, 1),
    !IsBlank(ThisItem.R.Id), RGBA(190, 215, 240, 1),
    ThisItem.DKey < gTodayKey, RGBA(235, 236, 238, 1),
    RGBA(255, 255, 255, 1))
```

予約の長さにかかわらず、最初の段に「用件 (予約者)」が出ます。長い用件や予約者名は途中で切れます。マウスを合わせると、時刻、用件、予約者の全文が出るようにします。

`btnCell.Tooltip`

```powerfx
If(IsBlank(ThisItem.R.Id), "",
    LookUp(colTimes, T = ThisItem.R.StartMin).Label & "-" & LookUp(colTimes, T = ThisItem.R.EndMin).Label
        & " " & ThisItem.R.Title & " (" & ThisItem.R.Organizer & ")")
```

`btnCell.HoverFill` には `btnCell.Fill`、`btnCell.Color` と `btnCell.HoverColor` には `RGBA(31,39,51,1)` を入れます。

`btnCell.OnSelect`

```powerfx
If(
    ThisItem.Row = 0 || ThisItem.Col = 0, false,
    !IsBlank(ThisItem.R.Id),
        Set(gSel, ThisItem.R);
        Set(gScope, "one");
        // 変更できる定期予約だけ、「この回のみ」か「全体」かを確認する
        If(StartsWith(gSel.SeriesId, "R-") && ThisItem.DKey >= gTodayKey && (gSel.OwnerEmail = gMe || gIsAdmin),
            Navigate(scrAsk), Navigate(scrEdit)),
    ThisItem.DKey < gTodayKey, Notify("過去の日付には予約できません。", NotificationType.Warning),
    Set(gSel, {Id: 0, Title: "", RoomNo: ThisItem.RoomNo, DateKey: ThisItem.DKey, StartMin: ThisItem.T,
        EndMin: Min(ThisItem.T + 30, gClose), Organizer: gMyName, OwnerEmail: gMe, SeriesId: ""});
    Set(gScope, "new");
    Navigate(scrEdit))
```

ここで一度プレビュー(▶)し、時刻と3つの会議室名が表に出ること、上の切り替え欄で「週: 会議室A」を選ぶと月〜日が出ることを確認します。出ない場合は OnStart を実行してから「更新」を押します。

## 5. 確認の画面(scrAsk)

定期予約を押したときに、この回だけを扱うか、全体を扱うかを選ぶ画面です。

| 種類 | 名前 | X | Y | 幅 | 高さ | Text |
|---|---|---|---|---|---|---|
| ラベル | lblAsk | 200 | 50 | 900 | 40 | `"「" & gSel.Title & "」は定期予約です。どちらを開きますか？"` |
| ボタン | btnAskOne | 200 | 120 | 260 | 50 | `"この回のみ"` |
| ボタン | btnAskAll | 480 | 120 | 320 | 50 | `"定期的なアイテム全体"` |
| ボタン | btnAskBack | 820 | 120 | 120 | 50 | `"戻る"` |
| ラベル | lblAskNote | 200 | 200 | 900 | 40 | `"全体の変更は、今日以降の回にまとめて反映されます。終わった回は変わりません。"` |

`btnAskOne.OnSelect`

```powerfx
Set(gScope, "one"); Navigate(scrEdit)
```

`btnAskAll.OnSelect`

```powerfx
Set(gScope, "all"); Navigate(scrEdit)
```

`btnAskBack.OnSelect`

```powerfx
Navigate(scrDay)
```

## 6. 予約の画面(scrEdit)

### 6-1. 入力欄

左側(X=40)にテキスト ラベルで項目名を付けてください。高さはすべて40です。

| 種類 | 名前 | 項目名 | X | Y | 幅 |
|---|---|---|---|---|---|
| テキスト入力 | txtTitle | 用件 | 200 | 40 | 500 |
| テキスト入力 | txtOrg | 予約者 | 200 | 95 | 500 |
| ドロップダウン | ddRoom | 会議室 | 200 | 150 | 300 |
| 日付の選択 | dpDate | 日付 | 200 | 205 | 300 |
| ドロップダウン | ddStart | 時刻 | 200 | 260 | 140 |
| ドロップダウン | ddEnd | (ddStartの右) | 380 | 260 | 140 |
| ドロップダウン | ddRepeat | 繰り返し | 200 | 330 | 300 |
| ドロップダウン | ddInterval | 間隔 | 200 | 385 | 140 |
| ラベル | lblUnit | (ddIntervalの右) | 350 | 385 | 150 |
| 空の水平ギャラリー | galDow | 曜日 | 200 | 440 | 385 |
| ドロップダウン | ddEndType | 終わり方 | 200 | 495 | 160 |
| 日付の選択 | dpUntil | (ddEndTypeの右) | 375 | 495 | 220 |
| テキスト入力 | txtCount | (dpUntilと同じ場所) | 375 | 495 | 100 |

| 対象 | 数式 |
|---|---|
| txtTitle.Default | `gSel.Title` |
| txtTitle.MaxLength | `100` |
| txtOrg.Default | `gSel.Organizer` |
| txtOrg.MaxLength | `50` |
| ddRoom.Items | `colRooms` (右側の「値」は Name) |
| ddRoom.Default | `LookUp(colRooms, RoomNo = gSel.RoomNo).Name` |
| ddStart.Items | `Filter(colTimes, T < gClose)` (「値」は Label) |
| ddStart.Default | `LookUp(colTimes, T = gSel.StartMin).Label` |
| ddEnd.Items | `Filter(colTimes, T > gOpen)` (「値」は Label) |
| ddEnd.Default | `LookUp(colTimes, T = gSel.EndMin).Label` |
| dpDate.DefaultDate | `gSelDate` |
| dpDate.DisplayMode | `If(gScope = "all", DisplayMode.Disabled, DisplayMode.Edit)` |
| ddRepeat.Items | `["繰り返さない", "毎日", "毎週", "毎月(同じ日)", "毎月(第N曜日)", "毎月(最終曜日)"]` |
| ddRepeat.Default | `"繰り返さない"` |
| ddRepeat.Visible | `gScope = "new"` |
| ddInterval.Items | `Sequence(12)` |
| ddInterval.Default | `1` |
| ddInterval.Visible | `gScope = "new" && ddRepeat.Selected.Value <> "繰り返さない"` |
| lblUnit.Text | `Switch(ddRepeat.Selected.Value, "毎日", "日ごと", "毎週", "週ごと", "か月ごと")` |
| lblUnit.Visible | `ddInterval.Visible` |
| galDow.Items | `colDow` |
| galDow.TemplateSize | `55` |
| galDow.TemplatePadding | `0` |
| galDow.Visible | `gScope = "new" && ddRepeat.Selected.Value = "毎週"` |
| ddEndType.Items | `["終了日", "回数"]` |
| ddEndType.Default | `"終了日"` |
| ddEndType.Visible | `gScope = "new" && ddRepeat.Selected.Value <> "繰り返さない"` |
| dpUntil.DefaultDate | `DateAdd(gSelDate, 90, TimeUnit.Days)` |
| dpUntil.Visible | `ddEndType.Visible && ddEndType.Selected.Value = "終了日"` |
| txtCount.Default | `"10"` |
| txtCount.Format | `TextFormat.Number` |
| txtCount.Visible | `ddEndType.Visible && ddEndType.Selected.Value = "回数"` |

「繰り返し」「間隔」「曜日」「終わり方」の項目名ラベルの Visible には、それぞれ `ddRepeat.Visible`、`ddInterval.Visible`、`galDow.Visible`、`ddEndType.Visible` を入れると、不要なときに一緒に隠れます。

galDow の中にクラシックのボタンを1つ入れ、名前を `btnDow`、X=0、Y=0、幅=46、高さ=40 にします。押すと曜日のオン・オフが切り替わります。

`btnDow.Text`

```powerfx
ThisItem.Name
```

`btnDow.Fill`

```powerfx
If(ThisItem.On, RGBA(56, 89, 155, 1), RGBA(200, 205, 212, 1))
```

`btnDow.OnSelect`

```powerfx
Patch(colDow, LookUp(colDow, No = ThisItem.No), {On: !ThisItem.On})
```

`btnDow.HoverFill` には `btnDow.Fill` を入れます。

`scrEdit.OnVisible`

```powerfx
Set(gSelDate, Date(RoundDown(gSel.DateKey / 10000, 0), Mod(RoundDown(gSel.DateKey / 100, 0), 100), Mod(gSel.DateKey, 100)));
Set(gCanEdit, gSel.DateKey >= gTodayKey && (gSel.Id = 0 || gSel.OwnerEmail = gMe || gIsAdmin));
ClearCollect(colDow,
    ForAll(Table({N: 1, W: "月"}, {N: 2, W: "火"}, {N: 3, W: "水"}, {N: 4, W: "木"}, {N: 5, W: "金"}, {N: 6, W: "土"}, {N: 7, W: "日"}) As x,
        {No: x.N, Name: x.W, On: x.N = Weekday(gSelDate, StartOfWeek.Monday)}));
Set(gMsg, "");
Set(gCanSkip, false);
Set(gBusy, false);
Set(gDelScope, "");
Reset(txtTitle); Reset(txtOrg); Reset(ddRoom); Reset(dpDate); Reset(ddStart); Reset(ddEnd);
Reset(ddRepeat); Reset(ddInterval); Reset(ddEndType); Reset(dpUntil); Reset(txtCount)
```

日付を変えたら、曜日の選択もその日の曜日に合わせます。

`dpDate.OnChange`

```powerfx
ClearCollect(colDow,
    ForAll(Table({N: 1, W: "月"}, {N: 2, W: "火"}, {N: 3, W: "水"}, {N: 4, W: "木"}, {N: 5, W: "金"}, {N: 6, W: "土"}, {N: 7, W: "日"}) As x,
        {No: x.N, Name: x.W, On: x.N = Weekday(dpDate.SelectedDate, StartOfWeek.Monday)}))
```

### 6-2. ボタンとメッセージ

| 種類 | 名前 | X | Y | 幅 | 高さ | Text | Visible |
|---|---|---|---|---|---|---|---|
| ラベル | lblMsg | 740 | 40 | 580 | 240 | `gMsg` | `true` (Colorは赤) |
| ボタン | btnSkip | 740 | 300 | 280 | 40 | `"空いている日だけ予約する"` | `gCanSkip` |
| ラベル | lblScope | 740 | 350 | 580 | 40 | `If(gScope = "all", "定期予約の全体(今日以降)を変更します。", "この回だけを変更します。")` | `gCanEdit && StartsWith(gSel.SeriesId, "R-")` |
| ボタン | btnSave | 200 | 580 | 160 | 45 | `If(gScope = "new", "予約する", "変更を保存")` | `gCanEdit` |
| ボタン | btnBack | 380 | 580 | 120 | 45 | `"戻る"` | `true` |
| ボタン | btnDelOne | 740 | 580 | 160 | 45 | `"この回を削除"` | `gCanEdit && gScope = "one"` |
| ボタン | btnDelFollow | 920 | 580 | 200 | 45 | `"この回以降を削除"` | `gCanEdit && gScope = "one" && StartsWith(gSel.SeriesId, "R-")` |
| ボタン | btnDelAll | 740 | 580 | 260 | 45 | `"今日以降をすべて削除"` | `gCanEdit && gScope = "all"` |
| ボタン | btnDelYes | 740 | 640 | 440 | 45 | `Switch(gDelScope, "one", "この回を削除します。よろしければ押す", "following", "この回以降を削除します。よろしければ押す", "今日以降をすべて削除します。よろしければ押す")` | `gDelScope <> ""` |
| ボタン | btnRun | 1200 | 700 | 100 | 40 | `"処理用"` | `false` |

btnSave、btnSkip、btnDelYes の `DisplayMode` には、二重押し防止のため次を入れます。

`btnSave.DisplayMode`

```powerfx
If(gBusy, DisplayMode.Disabled, DisplayMode.Edit)
```

`btnSave.OnSelect`

```powerfx
Set(gSkip, false); Select(btnRun)
```

`btnSkip.OnSelect`

```powerfx
Set(gSkip, true); Select(btnRun)
```

`btnBack.OnSelect`

```powerfx
Navigate(scrDay)
```

`btnDelOne.OnSelect`

```powerfx
Set(gDelScope, "one")
```

`btnDelFollow.OnSelect`

```powerfx
Set(gDelScope, "following")
```

`btnDelAll.OnSelect`

```powerfx
Set(gDelScope, "all")
```

`btnDelYes.OnSelect`

```powerfx
Set(gBusy, true);
Set(gFrom, If(gDelScope = "all", gTodayKey, gSel.DateKey));
ClearCollect(colDel,
    Filter(
        ForAll(Filter(Reservations, SeriesId = gSel.SeriesId && DateKey >= gFrom) As r, {Id: r.ID}),
        gDelScope <> "one" || Id = gSel.Id));
IfError(ForAll(colDel As x, Remove(Reservations, LookUp(Reservations, ID = x.Id))), Blank());
Refresh(Reservations);
Set(gLeft, CountRows(Filter(
    ForAll(Filter(Reservations, SeriesId = gSel.SeriesId && DateKey >= gFrom) As r, {Id: r.ID}) As a,
    !IsBlank(LookUp(colDel, Id = a.Id).Id))));
Set(gBusy, false);
Set(gDelScope, "");
If(gLeft = 0,
    Notify(CountRows(colDel) & "件を削除しました。", NotificationType.Success); Navigate(scrDay),
    Set(gMsg, gLeft & "件を削除できませんでした。権限を確認し、もう一度お試しください。"))
```

### 6-3. 予約の登録・変更(btnRun)

アプリの中心です。画面には出さず、btnSave と btnSkip から呼び出します。

`btnRun.OnSelect`

```powerfx
Set(gBusy, true);
Set(gMsg, "");
Set(gCanSkip, false);
Set(gForm, {
    Title: Trim(txtTitle.Text), Organizer: Trim(txtOrg.Text), RoomNo: ddRoom.Selected.RoomNo,
    StartMin: ddStart.Selected.T, EndMin: ddEnd.Selected.T,
    Day: If(gScope = "all", gSelDate, dpDate.SelectedDate),
    Repeat: If(gScope = "new", ddRepeat.Selected.Value, "繰り返さない"),
    Interval: ddInterval.Selected.Value,
    ByCount: ddEndType.Selected.Value = "回数",
    Times: IfError(Value(txtCount.Text), 0),
    Until: If(ddEndType.Selected.Value = "回数", DateAdd(dpDate.SelectedDate, 1, TimeUnit.Years), dpUntil.SelectedDate)});

// 1. 入力の確認
Set(gMsg, If(
    IsBlank(gForm.Title), "用件を入力してください。",
    IsBlank(gForm.Organizer), "予約者を入力してください。",
    IsBlank(gForm.RoomNo), "会議室を選んでください。",
    IsBlank(gForm.Day), "日付を入力してください。",
    gForm.Day < Today(), "過去の日付には予約できません。",
    gForm.StartMin >= gForm.EndMin, "終了は開始より後にしてください。",
    gForm.Repeat = "繰り返さない", "",
    gForm.Repeat = "毎週" && IsEmpty(Filter(colDow, On)), "繰り返す曜日を選んでください。",
    gForm.ByCount && (IsBlank(gForm.Times) || gForm.Times < 1 || gForm.Times > 100 || Mod(gForm.Times, 1) <> 0), "回数は1〜100の整数で入力してください。",
    IsBlank(gForm.Until) || gForm.Until < gForm.Day, "繰り返しの終了日は、日付以降にしてください。",
    gForm.Until > DateAdd(gForm.Day, 1, TimeUnit.Years), "繰り返しは1年以内にしてください。",
    ""));

// 2. 変更前の予約を控える(新規なら空、「全体」なら今日以降の全回)
Set(gFrom, If(gScope = "all", gTodayKey, gSel.DateKey));
ClearCollect(colSeries,
    ForAll(Filter(Reservations, SeriesId = gSel.SeriesId && DateKey >= gFrom) As r,
        {Id: r.ID, Title: r.Title, RoomNo: r.RoomNo, DateKey: r.DateKey, StartMin: r.StartMin, EndMin: r.EndMin, Organizer: r.Organizer}));
ClearCollect(colTarget, Filter(colSeries, gScope = "all" || (gScope = "one" && Id = gSel.Id)));
If(IsBlank(gMsg) && gScope <> "new",
    If(IsEmpty(colTarget), Set(gMsg, "この予約はすでに変更または削除されています。戻って確認してください。"),
       CountRows(Filter(colTarget As a, CountRows(Filter(colTarget As b, b.DateKey = a.DateKey)) > 1)) > 0,
       Set(gMsg, "同じ日に2回分が入っている日があるため、全体を変更できません。先にその日を「この回のみ」で直してください。")));

// 3. 予約する日の一覧を作る
If(IsBlank(gMsg) && gScope = "all",
    ClearCollect(colDates, ForAll(colTarget As t, {DDay: gForm.Day, No: 0, DKey: t.DateKey})));
If(IsBlank(gMsg) && gScope <> "all",
    ClearCollect(colCand,
        Filter(
            ForAll(Sequence(If(gForm.Repeat = "繰り返さない", 1, DateDiff(gForm.Day, gForm.Until, TimeUnit.Days) + 1)),
                With({d: DateAdd(gForm.Day, Value - 1, TimeUnit.Days)},
                    {DDay: d, No: Value - 1, DKey: Year(d) * 10000 + Month(d) * 100 + Day(d)})),
            With({
                lastDay: Day(DateAdd(Date(Year(DDay), Month(DDay) + 1, 1), -1, TimeUnit.Days)),
                monthOk: Mod(Year(DDay) * 12 + Month(DDay) - Year(gForm.Day) * 12 - Month(gForm.Day), gForm.Interval) = 0},
                Switch(gForm.Repeat,
                    "毎日", Mod(No, gForm.Interval) = 0,
                    // 週は月曜始まりで数える
                    "毎週", LookUp(colDow As w, w.No = Weekday(DDay, StartOfWeek.Monday)).On
                        && Mod(RoundDown((No + Weekday(gForm.Day, StartOfWeek.Monday) - 1) / 7, 0), gForm.Interval) = 0,
                    "毎月(同じ日)", monthOk && Day(DDay) = Min(Day(gForm.Day), lastDay),
                    "毎月(第N曜日)", monthOk && Weekday(DDay) = Weekday(gForm.Day)
                        && RoundDown((Day(DDay) - 1) / 7, 0) = RoundDown((Day(gForm.Day) - 1) / 7, 0),
                    "毎月(最終曜日)", monthOk && Weekday(DDay) = Weekday(gForm.Day) && Day(DDay) + 7 > lastDay,
                    true))));
    ClearCollect(colDates,
        FirstN(Sort(colCand, DKey), If(gForm.Repeat <> "繰り返さない" && gForm.ByCount, gForm.Times, CountRows(colCand))));
    If(gForm.Repeat <> "繰り返さない" && gForm.ByCount && CountRows(colCand) < gForm.Times,
        Set(gMsg, "1年以内に入るのは" & CountRows(colCand) & "回までです。回数を減らしてください。"));
    If(!IsBlank(gMsg), false,
       IsEmpty(colDates), Set(gMsg, "指定した期間に該当する日がありません。"),
       CountRows(colDates) > 100, Set(gMsg, "一度に予約できるのは100回までです。終了日を早めてください。")));

// 4. 空きの確認
If(IsBlank(gMsg),
    Set(gFrom, Min(colDates, DKey));
    Set(gTo, Max(colDates, DKey));
    Refresh(Reservations);
    ClearCollect(colAll,
        ForAll(Filter(Reservations, DateKey >= gFrom && DateKey <= gTo && RoomNo = gForm.RoomNo
                && StartMin < gForm.EndMin && EndMin > gForm.StartMin) As r,
            {Id: r.ID, DateKey: r.DateKey, StartMin: r.StartMin, EndMin: r.EndMin, Title: r.Title, Organizer: r.Organizer}));
    If(CountRows(colAll) >= 2000, Set(gMsg, "期間内の予約が多すぎて確認できません。終了日を早めてください。"));
    ClearCollect(colHit, Filter(colAll As h,
        IsBlank(LookUp(colTarget, Id = h.Id).Id) && !IsBlank(LookUp(colDates, DKey = h.DateKey).DKey)));
    ClearCollect(colFree, Filter(colDates As x, IsBlank(LookUp(colHit, DateKey = x.DKey).Id)));
    If(IsBlank(gMsg) && !IsEmpty(colHit) && (!gSkip || IsEmpty(colFree)),
        Set(gMsg, CountRows(colDates) & "回のうち" & (CountRows(colDates) - CountRows(colFree)) & "回は、すでに予約が入っています。" & Char(10)
            & Concat(FirstN(Sort(colHit, DateKey), 8),
                "・" & Mod(RoundDown(DateKey / 100, 0), 100) & "/" & Mod(DateKey, 100) & " "
                & RoundDown(StartMin / 60, 0) & ":" & Text(Mod(StartMin, 60), "00") & "-"
                & RoundDown(EndMin / 60, 0) & ":" & Text(Mod(EndMin, 60), "00") & " " & Title & " (" & Organizer & ")" & Char(10))
            & If(CountRows(colHit) > 8, "ほか" & (CountRows(colHit) - 8) & "件", ""));
        Set(gCanSkip, gScope = "new" && !IsEmpty(colFree))));

// 5. 書き込み(同じ会議室・日付・開始の予約がすでにあれば、SlotKey の重複としてSharePointが拒否する)
If(IsBlank(gMsg) && gScope = "new",
    Set(gBatch, If(gForm.Repeat = "繰り返さない", "S-", "R-") & Text(GUID()));
    IfError(
        ForAll(colFree As x,
            Patch(Reservations, Defaults(Reservations),
                {Title: gForm.Title, RoomNo: gForm.RoomNo, DateKey: x.DKey, StartMin: gForm.StartMin, EndMin: gForm.EndMin,
                 Organizer: gForm.Organizer, OwnerEmail: gMe, SeriesId: gBatch,
                 SlotKey: gForm.RoomNo & "-" & x.DKey & "-" & gForm.StartMin})),
        Blank()));
If(IsBlank(gMsg) && gScope <> "new",
    IfError(
        ForAll(colTarget As x,
            Patch(Reservations, LookUp(Reservations, ID = x.Id),
                {Title: gForm.Title, RoomNo: gForm.RoomNo, DateKey: If(gScope = "all", x.DateKey, gFrom),
                 StartMin: gForm.StartMin, EndMin: gForm.EndMin, Organizer: gForm.Organizer,
                 SlotKey: gForm.RoomNo & "-" & If(gScope = "all", x.DateKey, gFrom) & "-" & gForm.StartMin})),
        Blank()));

// 6. 書き込み後の再確認(ほぼ同時の予約による重複を取り消す)
If(IsBlank(gMsg),
    Refresh(Reservations);
    ClearCollect(colAfter,
        ForAll(Filter(Reservations, DateKey >= gFrom && DateKey <= gTo && RoomNo = gForm.RoomNo
                && StartMin < gForm.EndMin && EndMin > gForm.StartMin) As r,
            {Id: r.ID, DateKey: r.DateKey, StartMin: r.StartMin, EndMin: r.EndMin, SeriesId: r.SeriesId}));
    If(gScope = "new",
        // 新規: 同じ日に、番号の小さい(先に入った)予約があれば自分の分を取り消す
        ClearCollect(colMine, Filter(colAfter, SeriesId = gBatch));
        ClearCollect(colLose, Filter(colMine As m, CountRows(Filter(colAfter As o, o.DateKey = m.DateKey && o.Id < m.Id)) > 0));
        IfError(ForAll(colLose As x, Remove(Reservations, LookUp(Reservations, ID = x.Id))), Blank());
        Set(gMade, CountRows(colMine) - CountRows(colLose));
        If(gMade = 0, Set(gMsg, "予約できませんでした。直前に他の予約が入ったか、通信や権限に問題があります。")),
        // 変更: 全回が書き込めていて、他の予約と重なっていないこと。だめなら全回を元に戻す
        ClearCollect(colMine, Filter(colAfter As a, a.StartMin = gForm.StartMin && a.EndMin = gForm.EndMin && !IsBlank(LookUp(colTarget, Id = a.Id).Id)));
        ClearCollect(colLose, Filter(colAfter As a, IsBlank(LookUp(colTarget, Id = a.Id).Id) && !IsBlank(LookUp(colDates, DKey = a.DateKey).DKey)));
        If(CountRows(colMine) < CountRows(colTarget) || !IsEmpty(colLose),
            IfError(
                ForAll(colTarget As x,
                    Patch(Reservations, LookUp(Reservations, ID = x.Id),
                        {Title: x.Title, RoomNo: x.RoomNo, DateKey: x.DateKey, StartMin: x.StartMin, EndMin: x.EndMin, Organizer: x.Organizer,
                         SlotKey: x.RoomNo & "-" & x.DateKey & "-" & x.StartMin})),
                Blank());
            // 元に戻せたか、戻した先に他の予約が入っていないかを確かめる
            Set(gFrom, Min(colTarget, DateKey));
            Set(gTo, Max(colTarget, DateKey));
            Refresh(Reservations);
            ClearCollect(colBack,
                ForAll(Filter(Reservations, DateKey >= gFrom && DateKey <= gTo) As r,
                    {Id: r.ID, RoomNo: r.RoomNo, DateKey: r.DateKey, StartMin: r.StartMin, EndMin: r.EndMin}));
            ClearCollect(colBad, Filter(colTarget As t,
                CountRows(Filter(colBack As b, b.Id = t.Id && b.RoomNo = t.RoomNo && b.DateKey = t.DateKey && b.StartMin = t.StartMin && b.EndMin = t.EndMin)) = 0
                || CountRows(Filter(colBack As b, b.Id <> t.Id && b.RoomNo = t.RoomNo && b.DateKey = t.DateKey && b.StartMin < t.EndMin && b.EndMin > t.StartMin)) > 0));
            Set(gMsg, If(IsEmpty(colBad),
                "変更を取り消しました。直前に他の予約が入ったか、通信や権限に問題があります。戻って内容を確認してください。",
                "変更できず、元の時間にも正しく戻せなかった回があります: "
                    & Concat(Sort(colBad, DateKey), Mod(RoundDown(DateKey / 100, 0), 100) & "/" & Mod(DateKey, 100), "、")
                    & "。戻って表を確認し、時間を変えるか削除してください。")))));

// 7. 結果の表示
Set(gBusy, false);
If(IsBlank(gMsg),
    Set(gDate, gForm.Day);
    If(gView > 0, Set(gView, gForm.RoomNo)); // 週表示なら、予約した会議室の週を出す
    If(gScope <> "new", Notify(CountRows(colTarget) & "件を変更しました。", NotificationType.Success),
       gMade = CountRows(colDates), Notify(gMade & "件を予約しました。", NotificationType.Success),
       Notify(CountRows(colDates) & "回のうち" & gMade & "回を予約しました。残りは予約できていません。", NotificationType.Warning));
    Navigate(scrDay))
```

## 7. 動作テスト

公開前に、できれば管理者以外の人と2人で確認します。

| No. | 操作 | 期待する結果 |
|---|---|---|
| 1 | 空き枠を押し、終了を1時間後に変えて予約 | 最初は30分後が入っている。予約者は自分の姓だけになる。予約後、表に表示される |
| 2 | 1と同じ部屋で、時間が一部重なる予約 | 重複として断られる |
| 3 | 1の終了時刻ちょうどから予約 | 予約できる |
| 4 | 1と同じ時間に別の部屋を予約 | 予約できる |
| 5 | 翌週の月曜に1件入れてから、同じ部屋・時間で「毎週」月・木の定期予約 | 重複日が表示され、「空いている日だけ予約する」で残りが入る |
| 6 | 「毎週」を2週ごと、回数5で予約 | 1週おきに5回入る |
| 7 | 「毎月(最終曜日)」で3か月分予約 | 各月の最後のその曜日に入る |
| 8 | 定期予約を開き「この回のみ」で時刻を変更 | その回だけ変わる |
| 9 | 定期予約を開き「定期的なアイテム全体」で時刻を変更 | 今日以降の全回が変わる |
| 10 | 9で、どれか1回が他の予約と重なる時刻に変更 | 重複日が表示され、どの回も変わらない |
| 11 | 途中の回で「この回のみ」→「この回以降を削除」 | 前の回だけ残る |
| 12 | 「定期的なアイテム全体」→「今日以降をすべて削除」 | 今日以降の回がすべて消える |
| 13 | 「週: 会議室B」に切り替え、「<」「>」で移動し、空き枠を押して予約 | 1週間ずつ動き、押した日と会議室で予約できる |
| 14 | 他人の予約を開く | 保存・削除ボタンが出ない |
| 15 | 一般の利用者が、SharePointのリスト上で他人の予約を編集 | 編集できない(できる場合は 2-3 の権限を見直す) |
| 16 | 2人が同じ会議室・同じ開始時刻で、同時に「予約する」 | 1件だけ残り、もう1人には「予約できませんでした」と出る |
| 17 | 2人が同じ会議室で、開始をずらして一部重なる時間を、同時に「予約する」 | 1件だけ残る。両方残った場合は、表で赤く表示される |
| 18 | SharePointのリストで、ある予約の SlotKey を、別の予約と同じ値に書き換える | 保存を拒否される(保存できたら 2-3 の「固有の値」を見直す) |

## 8. 公開と運用

1. 右上の「保存」→「公開」。アプリを直したときも、保存だけでは利用者に届かないので、毎回「公開」する。公開後も、最初に開いたときは前の版が動くことがあるので、利用者にページの再読み込み(F5)を2回してもらう。
2. 「共有」で利用者(グループ推奨)を追加する。あわせて、SharePointサイトでも同じ人に「投稿」権限を付ける。**アプリの共有だけではリストを読めません。**
3. 利用者には、アプリのURLか、8-1 で作る予約ページのURLを知らせる。初回はSharePointへの接続の許可を求められるので、「許可」を押してもらう。アプリを公開し直した後に、もう一度求められることがある。スマホは Power Apps アプリから使える。
4. アプリの共同所有者とサイトの管理者を、それぞれ2人以上にする。
5. 月1回など、リストの「エクスポート」→「CSV」で予約を控えておく。常駐の終了などで環境が使えなくなる場合に備えるためです。
6. 用件に、客先名や案件名などの機密を書かないよう利用者に伝える。

### 8-1. SharePointに予約ページを作る

アプリは、置いた枠の幅に合わせて全体が縮みます。ホームの2列の部分などに置くと文字が小さくなるので、専用のページを作り、1列のセクションに置きます。先にアプリを公開しておいてください。

1. Power Apps の「アプリ」の一覧で「会議室予約」の「…」→「詳細」を開き、**アプリID** を控える。
2. 自社用サイトのホームで「新規」→「ページ」→「空白のページを作成」。
3. タイトルに「会議室予約」と入れる。タイトルの部分を選び、右側のレイアウトで「プレーン」を選ぶ(見出しの画像がなくなり、アプリが上に寄る)。
4. タイトルの下のセクションを選ぶ。右側の列の設定が「1段組み」になっていることを確認する。
5. 右端のツールボックスを開き、「Power」で検索して「Microsoft PowerApps」を追加する。
6. 「アプリの Web リンクまたは ID」に、1のアプリIDを**貼り付ける**(手で打つと文字が抜けることがある)。
7. アプリの枠の右下にある丸を外側へ引き、セクションの幅いっぱいまで広げる。一度で広がりきらないときは繰り返す。
8. 空のテキスト枠が残っていれば、選んでごみ箱のアイコンで消す。
9. 「ページを公開する」を押す。続けて出る「昇格」は、ニュースやメールで知らせる機能なので、不要なら「×」で閉じる。
10. 左のメニューの下にある「編集」を押し、「ホーム」のすぐ下の境目にマウスを合わせて「+」を押す。アドレスに予約ページのURL、表示名に「会議室予約」を入れて「OK」→「保存」。
11. 左のメニューから予約ページを開き、会議室名と時刻の表が出ることを確認する。

ページの追加やメニューの編集ができない場合は、サイトの所有者に依頼してください。

## 9. 困ったとき

| 症状 | 確認すること |
|---|---|
| 数式に赤い波線 | 名前のつづり、データの追加、クラシックのコントロールかどうか |
| 表が空、時刻が出ない | App の OnStart を実行してから「更新」 |
| 予約ページの表示が小さい | 1列のセクションに置いているか、枠を幅いっぱいまで広げたか(8-1) |
| 直した内容が利用者に出ない | アプリを「公開」したか。公開直後の1回目は前の版が動くことがあるので、ページを再読み込み(F5)する。新しい予約の `SlotKey` が空なら、前の版で登録されている |
| 青い波線や「委任」の警告 | リストの列の種類が数値になっているか |
| 予約者に姓でなく名が入る | OnStart の `gFamilyFirst` の true / false を逆にして、OnStart を実行する |
| 予約が必ず失敗する | リストの列名と種類、自分のリストへの権限 |
| 表の予約が赤い | 他の予約と時間が重なっている。どちらかを変更または削除する(下の「重複を防ぐ仕組み」) |
| 会議室を増やしたい | Rooms に次の番号で追加するだけ |

### 重複を防ぐ仕組み

| 段階 | 内容 | 防げるもの |
|---|---|---|
| 1. 書き込む直前 | 最新の予約を読み直し、重なりがあれば断る | 通常の重複 |
| 2. 書き込むとき | 会議室・日付・開始が同じ予約を、SharePointが拒否する(SlotKey) | 同じ開始時刻への同時予約。アプリの動きに左右されない |
| 3. 書き込んだ後 | もう一度読み直し、重なっていれば後から入った方を取り消す | 開始をずらして重なる同時予約 |
| 4. 表の表示 | 重なっている予約を赤で示す | 3をすり抜けた場合に気づける |

開始時刻が違う予約どうしの重なりは、書き込んだ直後に通信が切れた場合やアプリを閉じた場合などに、まれに残ることがあります。表に赤い予約が出たら、当事者どうしで相談し、どちらかを変更または削除してください。

# 会議室予約３(横時間軸版) 作成手順書(Power Apps + SharePoint)

横に時刻、縦に会議室が並ぶ予約表のアプリを、SharePointサイトと Power Apps で作るための手順です。上から順に進めてください。

- 使うファイルは、この手順書と `会議室予約３_画面定義.yaml` の2つです。画面は画面定義を貼り付けて作ります。
- 「会議室予約」(縦に時刻が並ぶ版)をすでに使っている場合、**同じ2つのリストをそのまま使えます**。手順2は設定の確認だけで済みます。予約のデータと重複チェックの決まりは共通なので、両方のアプリを並行して使えます。
- 画面の名称は、更新により多少違うことがあります。
- 名前(リスト、列、コントロール)は**半角英字で、書かれているとおり**に付けてください。数式が名前で参照しています。
- 所有者1人のアカウントで確認した範囲は、手順6の表の「確認」欄のとおりです。所有者以外の人の利用と、複数人の同時利用は未確認なので、公開前に手順6のテストを必ず行ってください。

## 1. できあがるもの

| 画面 | 内容 |
|---|---|
| scrDay | 1日の空き状況。横に時刻(8:00〜20:00)、縦に会議室。空き枠を押すと予約、予約を押すと内容表示 |
| scrAsk | 定期予約を押したとき、「この回のみ」か「定期的なアイテム全体」かを選ぶ |
| scrEdit | 予約の登録、変更、削除。定期予約もここで登録 |

```text
[<][2027年1月6日][>][今日][更新]  1/6(水)
会議室   | 8:00 | 9:00 |10:00 |11:00 | … |19:00 |
会議室1  |      |      |[定例]|      |   |      |
会議室2  |   [打ち合わせ     ]|      |   |      |
会議室3  |      |      |      |      |   |      |
```

### 予約表の見方

| 表示 | 意味 |
|---|---|
| 濃い青の帯 | 自分が登録した予約 |
| 薄い青の帯 | 他の人が登録した予約 |
| 赤い帯 | 他の予約と時間が重なっている予約(通常は出ない) |
| 帯の「↻」 | 定期予約 |
| 灰色の背景 | 過ぎた時間。過去の日は全体が灰色 |
| 赤い縦線 | 現在時刻(今日の 8:00〜20:00 のみ) |

- 帯の長さが予約の長さを表し、用件、予約者、時刻が入る。30分の予約は帯が短いため、日本語の用件は1行3文字ほど、2行までで切れる。マウスを合わせると全文が出る
- 予約は30分単位。空き枠を押したときの長さは30分で、終了時刻を選び直せる
- 今日の過ぎた時間も、灰色だが予約できる。予約できないのは昨日以前
- 表は1分ごとに自動で更新される
- 週表示はない。週で見たいときは「会議室予約」を使う

### 定期予約

1度に最大100回、1年以内です。

| 種類 | 間隔 | 内容 |
|---|---|---|
| 毎日 | 1〜12日ごと | |
| 毎週 | 1〜12週ごと | 曜日を複数選べる。週は月曜始まりで数える |
| 毎月(同じ日) | 1〜12か月ごと | 31日など、その日がない月は月末 |
| 毎月(第N曜日) | 1〜12か月ごと | 日付から自動で決まる。第5がない月は飛ばす |
| 毎月(最終曜日) | 1〜12か月ごと | 日付と同じ曜日の、その月の最後の日 |

- 終わり方は「終了日」か「回数」。**最初は「終了日」で90日後が入っている**ので、予約する前に必ず確かめる
- 祝日は考慮しない。不要な回は個別に削除する
- 「全体」の変更は、用件、予約者、会議室、時刻を今日以降の全回に反映する。1回でも他の予約と重なれば何も変更しない
- 日付、曜日、間隔を変えるときは、「今日以降をすべて削除」してから登録し直す

## 2. SharePointリストを作る

サイトで「新規」→「リスト」→「空白のリスト」を選びます。「会議室予約」のリストがある場合は新しく作らず、次の内容と同じか確認してください。

> 日本語のサイトでは、最初からある列が「タイトル」と表示されます。**両方のリストで、列名を `Title` に変えてください。** 列の見出し →「列の設定」→「名前の変更」。

### 2-1. Rooms(会議室)

| 列名 | 種類 | 備考 |
|---|---|---|
| Title | 最初からある列 | 会議室名 |
| RoomNo | 数値(小数0桁) | 会議室の番号。重複させない。この番号の順に上から並ぶ |

登録例:

| Title | RoomNo |
|---|---|
| 会議室1 | 1 |
| 会議室2 | 2 |
| 会議室3 | 3 |

> 「会議室予約」と共用する場合、RoomNo は**1からの連番**にしてください(会議室予約が列の位置に使います)。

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
| SeriesId | 1行テキスト | 登録ごとの番号。S- は単発、R- は定期予約 |
| SlotKey | 1行テキスト | 会議室-日付-開始。例: 1-20270106-540。同じ枠への2件目をSharePointに拒否させるための列 |

### 2-3. Reservationsの設定

「設定(歯車)」→「リストの設定」を開きます。

1. **インデックス付きの列**: `DateKey` と `SeriesId` をそれぞれ追加する。
2. **固有の値**: `SlotKey` 列を開き、「固有の値を適用する」を「はい」にして「OK」。**同時予約による重複を防ぐ要なので、必ず設定してください。**
3. **詳細設定 → アイテムごとの権限**:
   - 読み取りアクセス権: すべてのアイテム
   - 作成/編集のアクセス権: ユーザー自身のアイテムを作成/編集
4. 利用者の権限は「投稿」にする。「編集」やフルコントロールの人は、3の制限を受けず他人の予約を変更できることがあります。

> 予約は必ずアプリから登録してください。リストに直接入力すると、重複チェックが働きません。

## 3. アプリを作る

順番が大切です。画面を貼り付ける前に、データの追加と OnStart の実行を済ませてください。

1. Power Apps(make.powerapps.com)を開き、右上の**環境**が正しいか確認する。
2. 「作成」→「空のキャンバス アプリ」→ 形式は**タブレット**。
3. 「データの追加」→ SharePoint → サイトを選ぶ → `Rooms` と `Reservations` にチェックを入れて「接続」。
4. 「設定」→「全般」→「データ行の制限」を **2000** にする。最初は 500 になっている。
5. 左のツリーで `App` を選び、左上のプロパティ欄で OnStart を選んで、次の数式を貼り付ける。**管理者のアドレスを書き換える**こと。表示名が「太郎 山田」のように名が先の環境では、`gFamilyFirst` を `false` にする。

`App.OnStart`

```powerfx
Set(gReady, false); // 準備が終わるまで表を作らない
Set(gOpen, 480);   // 開始 8:00 (分)
Set(gClose, 1200); // 終了 20:00 (分)
Set(gStep, 30);    // 予約の単位 (分)
Set(gLineW, 1176); // 時間軸の幅 (px)
Set(gRowH, 110);   // 会議室1行の高さ (px)
Set(gMe, Lower(User().Email));
Set(gIsAdmin, gMe in ["admin1@example.com", "admin2@example.com"]); // 管理者。小文字で書く
Set(gFamilyFirst, true); // 表示名が「姓 名」の順なら true、「名 姓」の順なら false
Set(gMyName, With({names: Split(Trim(Substitute(User().FullName, "　", " ")), " ")},
    If(gFamilyFirst, First(names).Value, Last(names).Value)));
Set(gDate, Today());
Set(gView, 0);     // 編集画面が参照する値。このアプリは1日表示だけなので常に 0
ClearCollect(colRooms, ForAll(Sort(Rooms, RoomNo) As r, {RoomNo: r.RoomNo, Name: r.Title}));
ClearCollect(colTimes,
    ForAll(Sequence((gClose - gOpen) / gStep + 1),
        With({m: gOpen + (Value - 1) * gStep},
            {T: m, Label: Text(RoundDown(m / 60, 0)) & ":" & Text(Mod(m, 60), "00")})));
Set(gReady, true)
```

6. `App` の「…」→「OnStart を実行します」を押す。**以後、編集のためにアプリを開き直したときも、作業前に押してください。**
7. `会議室予約３_画面定義.yaml` をメモ帳などで開き、すべて選んでコピーする。
8. 左のツリーで最初からある画面(Screen1)を選び、**Ctrl + V** を押す。数秒待つと `scrAsk`、`scrDay`、`scrEdit` が追加される。右クリックの「貼り付け」では反応しないことがある。
9. `App` の `StartScreen` に `scrDay` と入れる。
10. 空の Screen1 を、「…」→「削除」で消す。
11. 右のアプリ チェッカー(聴診器の形)で、「数式」にエラーがないことを確認する。
12. 保存する。名前は「会議室予約３」。

> **保存のときの注意**: 名前を1文字ずつ打つと、途中で「会議室予約」と一致し、**既存のアプリを置き換える**状態になることがあります。名前は別の場所で書いて貼り付け、ボタンが「置換」ではなく**「保存」**になっていることを確かめてから押してください。

## 4. 予約表の画面(scrDay)の仕組み

画面定義を貼り付ければ入力は不要です。直すときの参考にしてください。

### 4-1. 部品の一覧

| 種類 | 名前 | X | Y | 幅 | 高さ | 役割 |
|---|---|---|---|---|---|---|
| ボタン | btnPrev | 20 | 15 | 60 | 40 | 前の日 |
| 日付の選択 | dpDay | 90 | 15 | 200 | 40 | 日付を選ぶ |
| ボタン | btnNext | 300 | 15 | 60 | 40 | 次の日 |
| ボタン | btnToday | 370 | 15 | 90 | 40 | 今日へ戻る |
| ボタン | btnReload | 470 | 15 | 90 | 40 | 予約を読み直す |
| ラベル | lblDate | 580 | 15 | 150 | 40 | 日付と曜日 |
| ラベル | lblHelp | 742 | 15 | 600 | 40 | 操作の説明 |
| ラベル | lblCorner | 20 | 70 | 146 | 34 | 左上の見出し |
| 水平ギャラリー | galHours | 166 | 70 | gLineW | 34 | 時刻の見出し。中に lblHour |
| 垂直ギャラリー | galRooms | 20 | 104 | 1322 | 会議室の数による | 会議室の行 |
| タイマー | tmrReload | 0 | 0 | 1 | 1 | 1分ごとに読み直す(非表示) |
| タイマー | tmrStart | 0 | 0 | 1 | 1 | 起動時の準備が終わったら表を作る(非表示) |

galRooms の各行は、次の3つを重ねて作っています。

| 名前 | 役割 |
|---|---|
| lblRoom | 左端の会議室名 |
| imgLine | 目盛り、予約の帯、現在時刻の線を描いた画像(SVG)。押しても反応しない |
| galSlots | imgLine の上に重ねた、30分ごとの透明なボタン(btnSlot)。押す操作と、マウスを合わせたときの説明を受け持つ |

ギャラリーだけでは長さの違う帯を並べられないため、見た目は画像、操作は透明なボタンに分けています。

### 4-2. 予約の読み込み

`btnReload.OnSelect`

```powerfx
Refresh(Reservations);
Set(gTodayKey, Year(Today()) * 10000 + Month(Today()) * 100 + Day(Today()));
Set(gDateKey, Year(gDate) * 10000 + Month(gDate) * 100 + Day(gDate));
Set(gNowMin, Hour(Now()) * 60 + Minute(Now()));
ClearCollect(colDay,
    ForAll(Filter(Reservations, DateKey = gDateKey) As r,
        {Id: r.ID, Title: r.Title, RoomNo: r.RoomNo, DateKey: r.DateKey, StartMin: r.StartMin,
         EndMin: r.EndMin, Organizer: r.Organizer, OwnerEmail: r.OwnerEmail, SeriesId: r.SeriesId}));
// 時間が重なっている予約(通常は0件)。赤く示す
ClearCollect(colDup,
    ForAll(Filter(colDay As a, CountRows(Filter(colDay As b, b.Id <> a.Id && b.RoomNo = a.RoomNo
            && b.StartMin < a.EndMin && b.EndMin > a.StartMin)) > 0) As d, {Id: d.Id}))
```

### 4-3. 予約の帯

`imgLine.Image`

```powerfx
With({px: If(gClose > gOpen, gLineW / (gClose - gOpen), 1), room: ThisItem.RoomNo},
    "data:image/svg+xml;utf8," & EncodeUrl(
        "<svg xmlns='http://www.w3.org/2000/svg' width='" & gLineW & "' height='" & gRowH & "' viewBox='0 0 " & gLineW & " " & gRowH & "' font-family='Meiryo,Hiragino Sans,Segoe UI,sans-serif'>"
        // 過ぎた時間は灰色
        & "<rect width='" & If(gDateKey < gTodayKey, gLineW, gDateKey > gTodayKey, 0, Round(Max(0, Min(gNowMin, gClose) - gOpen) * px, 1)) & "' height='" & gRowH & "' fill='#eef0f2'/>"
        // 縦の目盛り。1時間ごとは濃く
        & Concat(colTimes As t, "<rect x='" & Round((t.T - gOpen) * px, 1) & "' width='1' height='" & gRowH & "' fill='" & If(Mod(t.T, 60) = 0, "#c4cad3", "#e6e9ed") & "'/>")
        & "<rect y='" & (gRowH - 1) & "' width='" & gLineW & "' height='1' fill='#c4cad3'/>"
        // 予約の帯
        & Concat(Filter(colDay, RoomNo = room && StartMin < gClose && EndMin > gOpen) As r,
            With({x: Round((Max(r.StartMin, gOpen) - gOpen) * px, 1) + 2,
                  w: Round((Min(r.EndMin, gClose) - Max(r.StartMin, gOpen)) * px, 1) - 3,
                  dup: !IsBlank(LookUp(colDup, Id = r.Id).Id),
                  mine: Lower(r.OwnerEmail) = gMe,
                  name: If(StartsWith(r.SeriesId, "R-"), "↻", "") & r.Title,
                  from: RoundDown(r.StartMin / 60, 0) & ":" & Text(Mod(r.StartMin, 60), "00"),
                  to: RoundDown(r.EndMin / 60, 0) & ":" & Text(Mod(r.EndMin, 60), "00")},
                // 1行に入る文字数。半角だけなら多めに入る
                With({n: Max(1, RoundDown((w - 8) / If(IsMatch(r.Title, "[ -~]+"), 7.5, 13), 0))},
                    "<svg x='" & x & "' y='7' width='" & w & "' height='" & (gRowH - 15) & "'>"
                    & "<rect width='100%' height='100%' rx='5' fill='" & If(dup, "#f5aaa5", mine, "#2f6fbf", "#bed7f0") & "'/>"
                    & "<g font-size='12' fill='" & If(mine && !dup, "#ffffff", "#1f2733") & "'>"
                    & "<text x='5' y='19' font-weight='bold'>" & Substitute(Substitute(Left(name, n), "&", "&amp;"), "<", "&lt;") & "</text>"
                    & "<text x='5' y='36' font-weight='bold'>" & Substitute(Substitute(If(Len(name) > 2 * n, Mid(name, n + 1, Max(0, n - 1)) & "…", Mid(name, n + 1, n)), "&", "&amp;"), "<", "&lt;") & "</text>"
                    & "<text x='5' y='58'>" & Substitute(Substitute(r.Organizer, "&", "&amp;"), "<", "&lt;") & "</text>"
                    & "<text x='5' y='80' font-size='11'>" & from & If(w > 85, "-" & to, "") & "</text>"
                    & "</g></svg>")))
        // 現在時刻の線
        & If(gDateKey = gTodayKey && gNowMin >= gOpen && gNowMin <= gClose,
            "<rect x='" & Round((gNowMin - gOpen) * px, 1) & "' width='2' height='" & gRowH & "' fill='#d13438'/>", "")
        & "</svg>"))
```

帯の色は、`fill='" & If(dup, …, mine, …, …)` の3つの色(重複、自分、他の人)で変えられます。

### 4-4. 空き枠と予約を押したとき

`galSlots.Items`

```powerfx
With({room: ThisItem.RoomNo},
    ForAll(Filter(colTimes, T < gClose) As s,
        {T: s.T, Label: s.Label, RoomNo: room,
         R: LookUp(colDay, RoomNo = room && StartMin < s.T + gStep && EndMin > s.T)}))
```

`btnSlot.OnSelect`

```powerfx
If(
    !IsBlank(ThisItem.R.Id),
        Set(gSel, ThisItem.R);
        Set(gScope, "one");
        // 変更できる定期予約だけ、「この回のみ」か「全体」かを確認する
        If(StartsWith(gSel.SeriesId, "R-") && gSel.DateKey >= gTodayKey && (gSel.OwnerEmail = gMe || gIsAdmin),
            Navigate(scrAsk), Navigate(scrEdit)),
    gDateKey < gTodayKey, Notify("過去の日付には予約できません。", NotificationType.Warning),
    Set(gSel, {Id: 0, Title: "", RoomNo: ThisItem.RoomNo, DateKey: gDateKey, StartMin: ThisItem.T,
        EndMin: Min(ThisItem.T + gStep, gClose), Organizer: gMyName, OwnerEmail: gMe, SeriesId: ""});
    Set(gScope, "new");
    Navigate(scrEdit))
```

### 4-5. 起動直後のエラーを防ぐ数式

起動した直後は、OnStart の変数がまだ空です。そのまま割り算や曜日の計算をすると、画面の上部に「無効な操作です。ゼロ除算。」「'Mid' 関数への 2 番目の引数は、1 以上であることが必要です。」と表示されます。次の3つと imgLine.Image の1行目は、値が入るまで計算しないようにしています。**`If(…)` の部分は消さないでください。**

`galHours.TemplateSize`

```powerfx
If(gClose > gOpen, gLineW * 60 / (gClose - gOpen), 98)
```

`galSlots.TemplateSize`

```powerfx
If(gClose > gOpen, gLineW * gStep / (gClose - gOpen), 49)
```

`lblDate.Text`

```powerfx
If(IsBlank(gDate), "", Month(gDate) & "/" & Day(gDate) & "(" & Mid("月火水木金土日", Weekday(gDate, StartOfWeek.Monday), 1) & ")")
```

このエラーは編集画面のプレビューでは出ません。数式を直したら、公開後に実際の再生画面で確認してください。

## 5. 確認と予約の画面(scrAsk、scrEdit)

どちらも「会議室予約」と同じ働きです。scrEdit の数式は「会議室予約」と同一なので、直すときは**両方のアプリを直してください**。片方だけ直すと、重複チェックの決まりが食い違います。

| 部品 | 役割 |
|---|---|
| scrAsk の btnAskOne / btnAskAll | 定期予約の「この回のみ」/「全体」を選ぶ |
| scrEdit の btnSave | 「予約する」「変更を保存」。btnRun を呼ぶ |
| scrEdit の btnSkip | 「空いている日だけ予約する」。一部の日だけ重なるときに出る |
| scrEdit の btnDelOne / btnDelFollow / btnDelAll | 削除の範囲を選ぶ。続けて出る btnDelYes を押すまで削除されない |
| scrEdit の btnRun | 登録と変更の処理の本体(非表示)。入力の確認 → 空きの確認 → 書き込み → 書き込み後の再確認 の順に動く |

保存と削除のボタンは、登録した本人と管理者にだけ、今日以降の予約で表示されます。

### 画面の間で受け渡す主な変数

| 変数 | 内容 |
|---|---|
| gDate | 表示中の日付 |
| gSel | 選んだ予約。新規のときは Id が 0 |
| gScope | `new`(新規)、`one`(この回のみ)、`all`(全体) |
| gMe / gIsAdmin | 操作している人のアドレス / 管理者かどうか |
| gView | 「会議室予約」の週表示用。このアプリでは常に 0。scrEdit が参照するので消さない |

## 6. 動作テスト

「確認」欄の「済」は、所有者1人のアカウントで動作を確認したものです。「未」はまだ確認していません。**新しい環境に作ったときは、「済」も含めてすべて行ってください。**

| No. | 操作 | 期待する結果 | 確認 |
|---|---|---|---|
| 1 | 再生画面でアプリを開く | 会議室と時刻が表示され、上部にエラーが出ない | 済 |
| 2 | 空き枠を押して予約 | 会議室、日付、時刻、予約者が入っている。予約後、表に帯が出る | 済 |
| 3 | 2の終了時刻と用件を変更 | 帯の長さと用件が変わる | 済 |
| 4 | 2を削除 | 確認のボタンを押した後に消える | 済 |
| 5 | 同じ部屋で、時間が一部重なる予約 | 断られ、相手の予約が赤字で出る | 済 |
| 6 | 「毎日」、回数3で予約 | 3日分だけ入る | 済 |
| 7 | 1日だけ重なる定期予約 | 重複日が表示され、「空いている日だけ予約する」で残りが入る | 済 |
| 8 | 「定期的なアイテム全体」で終了時刻を変更 | 今日以降の全回が変わる | 済 |
| 9 | 「定期的なアイテム全体」→「今日以降をすべて削除」 | 今日以降の回がすべて消える | 済 |
| 10 | 「毎週」を2週ごと、曜日2つ、回数4で予約 | 1週おきに、選んだ曜日に入る | 未 |
| 11 | 「毎月」の3種類をそれぞれ3か月分予約 | 手順1の表のとおりの日に入る | 未 |
| 12 | 定期予約の「この回のみ」で時刻を変更 | その回だけ変わる | 未 |
| 13 | 途中の回で「この回のみ」→「この回以降を削除」 | 前の回だけ残る | 未 |
| 14 | 全体の変更で、1回だけ他の予約と重なる時刻にする | 重複日が表示され、どの回も変わらない | 未 |
| 15 | 5の予約の終了時刻ちょうどから、次の予約を入れる | 予約できる | 未 |
| 16 | 8:00〜20:00 の間に今日の表を開く | 現在時刻に赤い縦線が出て、過ぎた時間だけ灰色になる | 未 |
| 17 | 他人の予約を見る | 薄い青の帯で出る。開いても保存・削除ボタンが出ない | 未 |
| 18 | 一般の利用者が、SharePointのリスト上で他人の予約を編集 | 編集できない(できる場合は 2-3 の権限を見直す) | 未 |
| 19 | 2人が同じ会議室・同じ開始時刻で、同時に「予約する」 | 1件だけ残り、もう1人には「予約できませんでした」と出る | 未 |
| 20 | スマホの Power Apps アプリで開く | 表が見え、空き枠を押せる | 未 |

テスト用の予約は、終わったら必ず削除してください。実際のリストに書き込まれます。

## 7. 公開と運用

1. 右上の「保存」→「公開」。**保存だけでは利用者に届きません。** 直したときも毎回公開する。
2. 公開した直後は前の版が開くことがある。画面上部に「このアプリの古いバージョンを使用しています」と出たら、「最新の情報に更新」を押す。出ないときは開き直す。
3. 「共有」で利用者を追加する。あわせて、SharePointサイトでも同じ人に「投稿」権限を付ける。**アプリの共有だけではリストを読めません。**
4. 初回はSharePointへの接続の許可を求められるので、「許可」を押してもらう。
5. アプリの共同所有者とサイトの管理者を、それぞれ2人以上にする。
6. 月1回など、リストの「エクスポート」→「CSV」で予約を控えておく。
7. 用件に、客先名や案件名などの機密を書かないよう利用者に伝える。

### 設定を変えるとき

| 変えたいこと | 方法 |
|---|---|
| 会議室を増やす、名前を変える | Rooms リストを直し、アプリを開き直す。6室までは1画面に収まり、7室以上は縦にスクロールする |
| 予約できる時間帯 | OnStart の `gOpen` と `gClose`。0時からの分数で、**ちょうどの時刻**にする(9:00 → 540)。時刻の見出しが1時間単位のため |
| 1行の高さ | OnStart の `gRowH`。帯の文字は4段あるので、110より小さくすると下が欠ける |
| 管理者 | OnStart の `gIsAdmin` の行。アドレスは小文字で書く |

直した後は、保存、公開、再生画面での確認まで行ってください。

## 8. 困ったとき

| 症状 | 確認すること |
|---|---|
| 上部に「ゼロ除算」「'Mid' 関数…」と出る | 公開した版が古くないか(手順7の2)。最新でも出る場合は、4-5 の数式が残っているか |
| 貼り付けても画面が増えない | 左のツリーで画面を選んでから Ctrl + V を押したか。ファイル全体をコピーしたか |
| 編集画面で表が空、時刻が出ない | App の OnStart を実行してから「更新」 |
| 直した内容が利用者に出ない | 「公開」したか。利用者が開き直したか |
| リストの一覧画面に、登録した予約が出ない | 一覧の表示が古いことがある。ページを再読み込み(F5)する |
| 予約者に姓でなく名が入る | OnStart の `gFamilyFirst` の true / false を逆にする |
| 予約が必ず失敗する | リストの列名と種類、自分のリストへの権限、`SlotKey` の設定 |
| 帯が赤い | 他の予約と時間が重なっている。当事者で相談し、どちらかを変更または削除する |

### 重複を防ぐ仕組み

| 段階 | 内容 | 防げるもの |
|---|---|---|
| 1. 書き込む直前 | 最新の予約を読み直し、重なりがあれば断る | 通常の重複 |
| 2. 書き込むとき | 会議室・日付・開始が同じ予約を、SharePointが拒否する(SlotKey) | 同じ開始時刻への同時予約 |
| 3. 書き込んだ後 | もう一度読み直し、重なっていれば後から入った方を取り消す | 開始をずらして重なる同時予約 |
| 4. 表の表示 | 重なっている予約を赤い帯で示す | 3をすり抜けた場合に気づける |

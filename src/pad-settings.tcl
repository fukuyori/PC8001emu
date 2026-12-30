# SPDX-License-Identifier: GPL-3.0-or-later
namespace eval ::pcpad {
    variable paths {}
    variable activePaths {}
    variable current {}
    variable keys [dict create 未割り当て 255 SPACE 78 RETURN 15 ESC 79 STOP 72]
    foreach n {0 1 2 3 4 5 6 7 8 9} {dict set keys テンキー$n $n}
    foreach k {A B C D E F G H I J K L M N O P Q R S T U V W X Y Z} {
        dict set keys $k [expr {[scan $k %c]-48}]
    }
    foreach n {0 1 2 3 4 5 6 7 8 9} {dict set keys $n [expr {48+$n}]}
    foreach {k v} {SHIFT 70 CTRL 71 GRPH 68 ↑ 65 → 66 ← 80 ↓ 81 HOME 64 DEL 67 F1 73 F2 74 F3 75 F4 76 F5 77} {
        dict set keys $k $v
    }
    foreach {k v} {テンキー* 10 テンキー+ 11 テンキー. 14 @ 16 [ 43 ] 45 ^ 46 - 47 : 58 ; 59 , 60 . 61 / 62 _ 63 KANA 69} {
        dict set keys $k $v
    }
    # 80 and 81 are not matrix indices: gamepad.fs sends SHIFT+right / SHIFT+up.
    variable labels {}
    for {set i 0} {$i < 80} {incr i} {dict set labels $i "キー番号 $i"}
    dict for {k v} $keys {dict set labels $v $k}
    variable inputs {}
    for {set i 1} {$i <= 32} {incr i} {lappend inputs "ボタン $i"}
    lappend inputs 十字キー↑ 十字キー→ 十字キー↓ 十字キー← スティック← スティック→ スティック↑ スティック↓
}
proc ::pcpad::appendPath {hex} {
    variable paths
    lappend paths [encoding convertfrom utf-8 [binary decode hex $hex]]
}
proc ::pcpad::activate {} {
    variable paths
    variable activePaths
    variable current
    if {$activePaths ne $paths} {
        set current [resolve $paths]
        set activePaths $paths
    }
    status
}
proc ::pcpad::status {} {
    variable current
    set name [string range [lindex $current 1] 0 28]
    set ::pcpad::summary "ゲームパッド　適用中：$name"
    if {[lsearch -not -exact [lindex $current 2] 255] < 0} {append ::pcpad::summary "（未割り当て）"}
}
proc ::pcpad::encoded {} {
    variable current
    set result {}
    foreach v [lindex $current 2] {append result [format %c [expr {$v == 255 ? 126 : $v+33}]]}
    return $result
}
proc ::pcpad::selectInput {} {
    variable inputs
    variable labels
    variable draft
    variable choice
    variable selected
    set i [.pad.list selection]
    if {$i eq ""} return
    set selected [lindex $inputs $i]
    set choice [dict get $labels [lindex $draft $i]]
}
proc ::pcpad::redraw {} {
    variable draft
    variable inputs
    variable labels
    for {set i 0} {$i < 40} {incr i} {
        .pad.list item $i -values [list [lindex $inputs $i] [dict get $labels [lindex $draft $i]]]
    }
    selectInput
}
proc ::pcpad::assign {} {
    variable keys
    variable draft
    variable choice
    set i [.pad.list selection]
    if {$i eq ""} return
    lset draft $i [dict get $keys $choice]
    redraw
}
proc ::pcpad::preset {up right down left} {
    variable draft
    foreach i {32 33 34 35 36 37 38 39 0 1 2 3} \
        key [list $up $right $down $left $left $right $up $down 78 42 40 15] {
        lset draft $i $key
    }
    redraw
}
proc ::pcpad::available {count axes hats mapped} {
    set rows {}
    if {$count < 0 || ($count == 0 && !$axes && !$hats)} {
        set count 32
        set axes 2
        set hats 1
    }
    if {$hats} {lappend rows 32 33 34 35}
    if {$axes > 0} {lappend rows 36 37}
    if {$axes > 1} {lappend rows 38 39}
    for {set i 0} {$i < min(32,$count)} {incr i} {
        if {$mapped && $i >= 11 && $i <= 14} continue
        lappend rows $i
    }
    .pad.list children {} $rows
    if {[.pad.list selection] ni $rows} {.pad.list selection set [lindex $rows 0]}
    .pad.list see [.pad.list selection]
    selectInput
}
proc ::pcpad::sample {mask count axes hats mapped hex} {
    variable held
    variable device
    variable live
    variable inputs
    variable hardware
    if {![winfo exists .pad]} return
    set info [list $count $axes $hats $mapped $hex]
    if {$hardware eq $info && $mask == $held} return
    if {$hardware ne $info} {
        set hardware $info
        available $count $axes $hats $mapped
    }
    if {$count < 0} {
        set device "未接続　接続後にボタンを押してください"
    } else {
        set name [encoding convertfrom utf-8 [binary decode hex $hex]]
        set device "$name　$count ボタン ・ $axes 軸 ・ ハット $hats"
    }
    set pressed {}
    set first -1
    for {set i 0} {$i < 40} {incr i} {
        if {($mask >> $i) & 1} {
            lappend pressed [lindex $inputs $i]
            if {$first < 0 && !(($held >> $i) & 1)} {set first $i}
        }
    }
    set held $mask
    set live [join $pressed " ＋ "]
    if {$first >= 0} {
        .pad.list selection set $first
        .pad.list see $first
        selectInput
    }
}
proc ::pcpad::chooseName {} {
    variable draft
    variable name
    variable path
    variable notice
    if {[catch {load $path $name} result]} {set notice $result; return}
    set draft $result
    set notice {}
    redraw
}
proc ::pcpad::chooseTarget {} {
    variable targets
    variable paths
    variable target
    variable path
    variable name
    variable current
    variable draft
    variable notice
    set target [lindex $targets [.pad.target current]]
    set path [lindex $paths $target]
    set notice {}
    if {[catch {names $path} items]} {set notice $items; set items {}}
    .pad.name configure -values $items -state [expr {$target < 0 ? "disabled" : "normal"}]
    if {$target == [lindex $current 0]} {
        lassign $current _ name draft
    } elseif {[llength $items]} {
        set name [lindex $items 0]
        chooseName
    } else {
        set name [file rootname [file tail $path]]
        set draft [lindex $current 2]
    }
    redraw
}
proc ::pcpad::dismiss {} {
    grab release .pad
    destroy .pad
    sigma_event p0
}
proc ::pcpad::commit {} {
    variable target
    variable path
    variable name
    variable draft
    variable notice
    variable current
    set name [string trim $name]
    if {$name eq ""} {set notice "設定名を入力してください。"; return}
    if {[catch {save $path $name $draft} detail]} {
        set notice "保存できませんでした。$detail"
        return
    }
    set current [list $target $name $draft]
    status
    dismiss
}
proc ::pcpad::editor {} {
    variable paths
    variable targets
    variable current
    variable keys
    variable held 0
    variable hardware {}
    variable device "接続を確認中…"
    variable live {}
    if {$::pcmedia::busy || [winfo exists .pad]} return
    toplevel .pad
    wm withdraw .pad
    wm title .pad "PC8001emu — ゲームパッド設定"
    wm transient .pad .media
    wm protocol .pad WM_DELETE_WINDOW ::pcpad::dismiss
    bind .pad <Escape> ::pcpad::dismiss
    set targets {-1}
    set options {共通設定}
    foreach i {2 1 0} label {テープ ドライブ1 ドライブ0} {
        set file [lindex $paths $i]
        if {$file eq ""} continue
        lappend targets $i
        lappend options "$label　[file tail $file]"
    }
    ttk::label .pad.t -text "設定対象"
    ttk::combobox .pad.target -values $options -state readonly -width 44
    ttk::label .pad.n -text "設定名"
    ttk::combobox .pad.name -textvariable ::pcpad::name
    bind .pad.target <<ComboboxSelected>> ::pcpad::chooseTarget
    bind .pad.name <<ComboboxSelected>> ::pcpad::chooseName
    grid .pad.t -row 0 -column 0 -sticky w -padx 14 -pady {14 4}
    grid .pad.target -row 0 -column 1 -columnspan 3 -sticky ew -padx {0 14} -pady {14 4}
    grid .pad.n -row 1 -column 0 -sticky w -padx 14
    grid .pad.name -row 1 -column 1 -columnspan 3 -sticky ew -padx {0 14}
    ttk::label .pad.hint -text "同じ媒体に別の設定を追加するには、設定名を変えて保存します。"
    grid .pad.hint -row 2 -column 0 -columnspan 4 -padx 14 -pady 5 -sticky w
    ttk::separator .pad.sep
    grid .pad.sep -row 3 -column 0 -columnspan 4 -sticky ew -padx 14
    ttk::label .pad.device -textvariable ::pcpad::device -width 55
    grid .pad.device -row 4 -column 0 -columnspan 4 -padx 14 -pady 8 -sticky ew
    ttk::treeview .pad.list -columns {input key} -show headings -height 11 -selectmode browse -yscrollcommand {.pad.scroll set}
    foreach col {input key} text {パッド入力 PC-8001キー} {
        .pad.list heading $col -text $text
        .pad.list column $col -width 130 -anchor center
    }
    for {set i 0} {$i < 40} {incr i} {.pad.list insert {} end -id $i}
    .pad.list selection set 0
    bind .pad.list <<TreeviewSelect>> ::pcpad::selectInput
    ttk::scrollbar .pad.scroll -orient vertical -command {.pad.list yview}
    grid .pad.list -row 5 -column 0 -columnspan 2 -sticky nsew -padx {14 0}
    grid .pad.scroll -row 5 -column 2 -sticky ns
    ttk::frame .pad.edit
    grid .pad.edit -row 5 -column 3 -sticky new -padx 14
    set f .pad.edit
    ttk::label $f.h -text "ボタンを押すか、一覧から\n入力を選んでください。"
    ttk::label $f.live -textvariable ::pcpad::live -foreground #006b61 -width 22
    ttk::label $f.sel -textvariable ::pcpad::selected -font TkHeadingFont
    ttk::combobox $f.key -state readonly -values [dict keys $keys] -textvariable ::pcpad::choice -width 17
    bind $f.key <<ComboboxSelected>> ::pcpad::assign
    ttk::button $f.basic -text "テンキー操作を割り当て" -command {::pcpad::preset 8 6 2 4}
    ttk::button $f.arrow -text "矢印キー操作を割り当て" -command {::pcpad::preset 65 66 81 80}
    ttk::button $f.reset -text "すべて解除" -command {set ::pcpad::draft [lrepeat 40 255]; ::pcpad::redraw}
    foreach w {h live sel key basic arrow reset} {grid $f.$w -sticky ew -pady 4}
    ttk::label .pad.notice -textvariable ::pcpad::notice -foreground #a33120 -wraplength 500
    grid .pad.notice -row 6 -column 0 -columnspan 4 -padx 14 -sticky w
    ttk::frame .pad.actions
    grid .pad.actions -row 7 -column 0 -columnspan 4 -sticky e -padx 14 -pady {4 14}
    ttk::button .pad.actions.cancel -text "キャンセル" -command ::pcpad::dismiss
    ttk::button .pad.actions.save -text "保存して適用" -command ::pcpad::commit -default active
    grid .pad.actions.cancel .pad.actions.save -padx 3
    grid rowconfigure .pad 5 -weight 1
    grid columnconfigure .pad 1 -weight 1
    set idx [lsearch -exact $targets [lindex $current 0]]
    if {$idx == 0 && [llength $targets] > 1} {set idx 1}
    .pad.target current $idx
    chooseTarget
    if {[llength $::pcpad::warning]} {set ::pcpad::notice "一部の設定を読めませんでした。保存先と媒体を確認してください。"}
    update idletasks
    set x [expr {max(0,[winfo rootx .media]+([winfo width .media]-[winfo reqwidth .pad])/2)}]
    set y [expr {max(0,[winfo rooty .media]+([winfo height .media]-[winfo reqheight .pad])/2)}]
    wm geometry .pad +$x+$y
    wm deiconify .pad
    grab .pad
    focus .pad.list
    sigma_event p1
}

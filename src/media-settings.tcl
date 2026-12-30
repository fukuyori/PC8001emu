# SPDX-License-Identifier: GPL-3.0-or-later
# The emulator owns the inserted media. Refresh each row only after its reply.
namespace eval ::pcmedia {
    variable busy 0
    variable path
    variable dirty
    variable selected {}
    variable pending {}
    variable message {}
    variable fast 1
    variable directory {}
    variable diskTypes {{{D88 ディスク} {.d88 .D88}} {{すべてのファイル} *}}
    variable tapeTypes {{{テープ} {.cmt .CMT .t88 .T88 .wav .WAV}} {CMT {.cmt .CMT}} {T88 {.t88 .T88}} {WAV {.wav .WAV}} {{すべてのファイル} *}}
}

proc ::pcmedia::row {id inserted changed locked hex} {
    variable path
    variable dirty
    set f .media.m$id
    set path($id) [encoding convertfrom utf-8 [binary decode hex $hex]]
    set dirty($id) $changed
    set status [expr {$inserted ? "挿入中" : "未挿入"}]
    if {$changed} {set status "挿入中 ・ 未保存の変更あり"}
    if {$locked} {
        set status [expr {$id == 2 ? "録音中" : "未接続 ・ ディスク装置のROMが必要です"}]
    }
    $f.status configure -text $status
    $f.choose configure -text [expr {$inserted ? "交換…" : "挿入…"}] -state [expr {$locked ? "disabled" : "normal"}]
    foreach b {extra eject} {
        $f.$b configure -state [expr {$inserted && !$locked ? "normal" : "disabled"}]
    }
    $f.path xview end
}

proc ::pcmedia::send {action id {file {}}} {
    variable selected
    variable busy
    if {$busy} return
    set selected $file
    set busy 1
    sigma_event $action$id
}

proc ::pcmedia::reply {errorText} {
    variable busy
    variable pending
    variable message
    set busy 0
    set message $errorText
    set next $pending
    set pending {}
    if {$errorText eq "" && $next ne ""} {send {*}$next}
}

proc ::pcmedia::choosePath {id save} {
    variable path
    variable directory
    variable diskTypes
    variable tapeTypes
    set options [list -parent .media -filetypes [expr {$id == 2 ? $tapeTypes : $diskTypes}]]
    if {$path($id) ne ""} {
        lappend options -initialdir [file dirname $path($id)]
    } elseif {$directory ne ""} {
        lappend options -initialdir $directory
    }
    if {$save} {
        set result [tk_getSaveFile {*}$options -title "ドライブ $id を別名保存" -defaultextension .d88 -confirmoverwrite 1]
    } else {
        set title [expr {$id == 2 ? "テープを選択" : "ドライブ $id のディスクを選択"}]
        set result [tk_getOpenFile {*}$options -title $title]
    }
    if {$result ne ""} {set directory [file dirname $result]}
    return $result
}

proc ::pcmedia::request {action id} {
    variable dirty
    variable pending
    set file {}
    if {$action eq "m" || $action eq "s"} {
        set file [choosePath $id [expr {$action eq "s"}]]
        if {$file eq ""} return
    }
    if {$dirty($id) && $action in {m e}} {
        set answer [tk_messageBox -parent .media -type yesnocancel -default cancel -icon warning \
            -title "未保存の変更" -message "ドライブ $id の変更を保存しますか？" \
            -detail "「はい」で別名保存します。「いいえ」で変更を破棄して続行します。"]
        if {$answer eq "cancel"} return
        if {$answer eq "yes"} {
            set destination [choosePath $id 1]
            if {$destination eq ""} return
            set pending [list $action $id $file]
            send s $id $destination
            return
        }
        set action [string toupper $action]
    }
    send $action $id $file
}

proc ::pcmedia::click {action id} {
    variable busy
    variable message
    if {$busy} return
    set message {}
    if {[catch {request $action $id} problem]} {set message $problem}
}

proc ::pcmedia::create {} {
    toplevel .media
    wm withdraw .media
    wm title .media "PC8001emu — ディスク・テープ・ゲームパッド"
    wm protocol .media WM_DELETE_WINDOW {::pcmedia::send q 0}
    bind .media <Escape> {::pcmedia::send q 0}
    bind .media <F11> {::pcmedia::send q 0}
    grid columnconfigure .media 0 -weight 1
    ttk::label .media.note -text "一時停止中　｜　現在挿入しているファイルを表示しています。"
    grid .media.note -sticky w -padx 16 -pady {12 2}
    foreach id {0 1 2} {
        set f .media.m$id
        set title [expr {$id == 2 ? "テープ  (CMT / T88 / WAV)" : "ドライブ $id  (D88)"}]
        ttk::labelframe $f -text $title -padding 8
        grid $f -sticky ew -padx 16 -pady 4
        grid columnconfigure $f 0 -weight 1
        ttk::label $f.status
        ttk::entry $f.path -state readonly -width 58 -textvariable ::pcmedia::path($id)
        ttk::button $f.choose -command [list ::pcmedia::click m $id]
        ttk::button $f.eject -text "取り出す" -command [list ::pcmedia::click e $id]
        if {$id == 2} {
            ttk::button $f.extra -text "巻き戻す" -command [list ::pcmedia::click r $id]
        } else {
            ttk::button $f.extra -text "別名保存…" -command [list ::pcmedia::click s $id]
        }
        grid $f.path -columnspan 4 -sticky ew -pady {0 5}
        grid $f.status $f.choose $f.extra $f.eject -sticky w -padx 2
        if {$id == 2} {
            ttk::checkbutton $f.fast -text "高速読込（読込中は消音）" -variable ::pcmedia::fast \
                -command {::pcmedia::send f $::pcmedia::fast}
            grid $f.fast -columnspan 4 -sticky w -pady {5 0}
        }
    }
    ttk::label .media.padStatus -textvariable ::pcpad::summary
    grid .media.padStatus -sticky w -padx 16 -pady {6 0}
    ttk::frame .media.footer
    grid .media.footer -sticky ew -padx 16 -pady {4 12}
    grid columnconfigure .media.footer 0 -weight 1
    ttk::label .media.footer.message -textvariable ::pcmedia::message -wraplength 250
    ttk::button .media.footer.pad -text "ゲームパッド設定…" -command {::pcpad::editor}
    ttk::button .media.footer.close -text "閉じる (Esc)" -command {::pcmedia::send q 0}
    grid .media.footer.message .media.footer.pad .media.footer.close -sticky w -padx 3
}
proc ::pcmedia::show {} {
    wm deiconify .media
    raise .media
    focus -force .media.footer.close
}
::pcmedia::create

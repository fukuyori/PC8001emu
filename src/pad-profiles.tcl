# SPDX-License-Identifier: GPL-3.0-or-later
# Each medium has one UTF-8 dictionary. The first entry is the selected
# profile. Settings are parsed as data, never as a Tcl script.
namespace eval ::pcpad {
    variable directory
    if {![info exists directory]} {
        if {[info exists ::env(APPDATA)] && $::env(APPDATA) ne ""} {
            set directory [file join $::env(APPDATA) PC8001emu gamepads]
        } else {
            set directory [file normalize ~/.config/PC8001emu/gamepads]
        }
    }
    variable warning {}
}

proc ::pcpad::profileFile {path} {
    variable directory
    if {$path eq ""} {return [file join $directory common.pad]}
    # Use the original image rather than the guest's modified in-memory copy.
    # Read in chunks to avoid a second full-sized buffer for WAV images.
    set f [open [file normalize $path] rb]
    try {
        set crc 0
        while {![eof $f]} {
            set crc [zlib crc32 [read $f 262144] $crc]
        }
        set id [format "%08x-%d" $crc [tell $f]]
    } finally {
        close $f
    }
    return [file join $directory $id.pad]
}

proc ::pcpad::checkProfile {name mapping} {
    if {[string trim $name] eq "" || [regexp {[[:cntrl:]]} $name]} {
        error "設定名を入力してください。"
    }
    if {[llength $mapping] != 40} {error "割り当ての数が正しくありません。"}
    foreach key $mapping {
        if {![string is integer -strict $key] || ($key != 255 && ($key < 0 || $key > 79))} {
            error "キー番号が正しくありません。"
        }
    }
}

proc ::pcpad::readProfiles {filename} {
    if {![file exists $filename]} {return {}}
    set f [open $filename r]
    try {
        fconfigure $f -encoding utf-8 -translation lf
        set profiles [read $f 1048577]
    } finally {
        close $f
    }
    if {[string length $profiles] > 1048576 || ![dict size $profiles]} {
        error "ゲームパッド設定を読み込めません。"
    }
    dict for {name mapping} $profiles {checkProfile $name $mapping}
    return $profiles
}

proc ::pcpad::names {path} {
    if {$path eq ""} {return [list 共通]}
    return [dict keys [readProfiles [profileFile $path]]]
}

proc ::pcpad::load {path name} {
    set profiles [readProfiles [profileFile $path]]
    if {$path eq "" && $name eq "共通" && ![dict size $profiles]} {
        return [lrepeat 40 255]
    }
    return [dict get $profiles $name]
}

proc ::pcpad::save {path name mapping} {
    checkProfile $name $mapping
    if {$path eq "" && $name ne "共通"} {error "共通設定の名前は変更できません。"}
    set filename [profileFile $path]
    set old [readProfiles $filename]
    set profiles [dict merge [dict create $name $mapping] [dict remove $old $name]]
    if {[string length $profiles] > 1048576} {error "ゲームパッド設定が大きすぎます。"}
    file mkdir [file dirname $filename]
    set temp "$filename.[pid].[clock clicks].tmp"
    set f [open $temp {WRONLY CREAT EXCL}]
    try {
        try {
            fconfigure $f -encoding utf-8 -translation lf
            puts -nonewline $f $profiles
        } finally {
            close $f
        }
        file rename -force $temp $filename
    } finally {
        file delete $temp
    }
}

proc ::pcpad::resolve {paths} {
    variable directory
    variable warning
    set warning {}
    set fallback [list -1 共通 [lrepeat 40 255]]
    if {![file isdirectory $directory]} {return $fallback}
    # Prefer the tape or data drive over a boot disk in drive 0.
    foreach index {2 1 0} {
        set path [lindex $paths $index]
        if {$path eq ""} continue
        try {
            set profiles [readProfiles [profileFile $path]]
            if {![dict size $profiles]} continue
            set name [lindex [dict keys $profiles] 0]
            return [list $index $name [dict get $profiles $name]]
        } on error {problem} {
            lappend warning $problem
        }
    }
    try {
        return [list -1 共通 [load {} 共通]]
    } on error {problem} {
        lappend warning $problem
        return $fallback
    }
}

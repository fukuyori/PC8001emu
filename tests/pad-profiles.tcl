# SPDX-License-Identifier: GPL-3.0-or-later
# From the project root: tclsh tests/pad-profiles.tcl
source -encoding utf-8 src/pad-profiles.tcl

namespace eval ::padTest {
    variable checks 0
}

proc ::padTest::expect {actual expected label} {
    variable checks
    incr checks
    if {$actual ne $expected} {error "FAIL: $label ($actual != $expected)"}
}

proc ::padTest::writeBytes {path data} {
    set f [open $path wb]
    try {puts -nonewline $f $data} finally {close $f}
}

proc ::padTest::run {root} {
    set common "\u5171\u901a"
    set disk [file join $root {disk [abc] $1.d88}]
    set data [file join $root data.d88]
    set tape [file join $root sample.wav]
    set paths [list $disk $data $tape]
    set default [lrepeat 40 255]
    set a [lreplace $default 0 1 0 79]
    set b [lreplace $default 39 39 78]
    set c [lreplace $default 27 27 3]
    set game "\u30b2\u30fc\u30e0 1"
    set literal {[error injected];$x}
    writeBytes $disk "1\x00\xff\x1a"
    writeBytes $data "2\x00\xff\x1a"
    writeBytes $tape [string repeat x 262145]
    expect [::pcpad::resolve $paths] [list -1 $common $default] "initial fallback"
    expect [file exists $::pcpad::directory] 0 "read creates no files"
    expect [::pcpad::names {}] [list $common] "default name"
    expect [::pcpad::load {} $common] $default "initial mapping"
    ::pcpad::save {} $common $a
    expect [::pcpad::resolve $paths] [list -1 $common $a] "unregistered media"
    ::pcpad::save $disk $game $b
    expect [::pcpad::resolve $paths] [list 0 $game $b] "boot drive"
    expect [::pcpad::names $data] {} "different bytes of equal length"
    ::pcpad::save $data $literal $a
    expect [::pcpad::resolve $paths] [list 1 $literal $a] "second drive"
    ::pcpad::save $data $game $b
    expect [::pcpad::names $data] [list $game $literal] "selected first"
    expect [::pcpad::load $data $literal] $a "literal profile name"
    ::pcpad::save $data $literal $c
    expect [::pcpad::names $data] [list $literal $game] "reselect"
    expect [::pcpad::load $data $game] $b "other profile preserved"
    set arrows [lreplace $default 32 35 65 66 81 80]
    ::pcpad::save $data Arrows $arrows
    expect [::pcpad::load $data Arrows] $arrows "arrow keys preserved"
    ::pcpad::save $data $literal $c
    ::pcpad::save $tape Tape $b
    expect [::pcpad::resolve $paths] [list 2 Tape $b] "tape preference"
    set copy [file join $root renamed.wav]
    file rename $tape $copy
    expect [::pcpad::load $copy Tape] $b "renamed image"
    expect [::pcpad::resolve $paths] [list 1 $literal $c] "unavailable tape"
    expect [llength $::pcpad::warning] 1 "read failure reported"
    writeBytes $tape "[string repeat x 262144]y"
    expect [::pcpad::names $tape] {} "final partial block hashed"
    foreach bad [list [lrange $a 0 38] [linsert $a end 1] [lreplace $a 0 0 82] \
                      [lreplace $a 0 0 -1] [lreplace $a 0 0 {not a key}]] {
        expect [catch {::pcpad::save $data $game $bad}] 1 "reject invalid mapping"
    }
    expect [catch {::pcpad::save $data {} $b}] 1 "reject empty name"
    expect [::pcpad::load $data $game] $b "previous settings preserved"
    writeBytes [::pcpad::profileFile $data] {set ::padTest::injected 1}
    expect [::pcpad::resolve $paths] [list 0 $game $b] "skip corrupt file"
    expect [info exists ::padTest::injected] 0 "no commands evaluated"
    expect [catch {::pcpad::save $data $game $b}] 1 "do not overwrite corrupt settings"
    writeBytes [::pcpad::profileFile {}] {}
    expect [::pcpad::resolve {{} {} {}}] [list -1 $common $default] "damaged defaults"
}

proc ::padTest::main {} {
    variable checks
    set root [file normalize [file join .work "pad-test-[pid]-[clock clicks]"]]
    if {[file dirname $root] ne [file join [pwd] .work]} {error "unsafe test directory"}
    if {[file exists $root]} {error "test directory exists"}
    file mkdir $root
    set old $::pcpad::directory
    set oldWarning $::pcpad::warning
    try {
        set ::pcpad::directory [file join $root profiles]
        run $root
    } finally {
        set ::pcpad::directory $old
        set ::pcpad::warning $oldWarning
        file delete -force $root
    }
    return "$checks gamepad profile checks passed"
}
if {[llength [info commands sigma_event]]} {
    return [::padTest::main]
}
puts [::padTest::main]

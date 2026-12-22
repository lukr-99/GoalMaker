package com.goalmaker.app.application.dial

/**
 * One change from the Day Dial (docs/day-dial.md, Undo): what it did, to what, how many neighbours
 * stepped aside, and [undo], which puts everything back exactly.
 */
class DialChange(val kind: DialChangeKind, val title: String, val stepped: Int = 0, val undo: () -> Unit)

package com.goalmaker.app.ui.dial

/**
 * A block in the hand: [raw] is where the finger would put its start (or the end it holds),
 * unsnapped and never wrapped round the seam; [start] and [length] are what a release would save.
 */
data class DialDrag(
    val id: String,
    val kind: DialDragKind,
    val start: Int,
    val length: Int,
    val raw: Float,
    val moved: Boolean = false,
    /** A tray task shows a ghost only while the finger is on the ring. */
    val onRing: Boolean = true,
)

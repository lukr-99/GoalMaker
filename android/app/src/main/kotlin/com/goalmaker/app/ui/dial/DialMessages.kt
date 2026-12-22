package com.goalmaker.app.ui.dial

import com.goalmaker.app.R
import com.goalmaker.app.application.dial.DialChangeKind

/** What the undo snackbar says for each change. */
object DialMessages {
    fun of(kind: DialChangeKind): Int = when (kind) {
        DialChangeKind.MOVED -> R.string.dial_moved_message
        DialChangeKind.RESIZED -> R.string.dial_resized_message
        DialChangeKind.SCHEDULED -> R.string.dial_scheduled_message
        DialChangeKind.UNTIMED -> R.string.dial_untimed_message
        DialChangeKind.SENT -> R.string.dial_sent_message
        DialChangeKind.DONE -> R.string.lists_done_message
        DialChangeKind.DROPPED -> R.string.dial_dropped_message
        DialChangeKind.TOP -> R.string.dial_top_message
        DialChangeKind.NOT_TOP -> R.string.dial_not_top_message
        DialChangeKind.CHECKED_IN -> R.string.dial_checked_in_message
    }
}

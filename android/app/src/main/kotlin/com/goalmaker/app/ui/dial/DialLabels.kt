package com.goalmaker.app.ui.dial

import androidx.compose.runtime.Composable
import androidx.compose.ui.res.stringResource
import com.goalmaker.app.R
import com.goalmaker.app.domain.planning.DialRules
import com.goalmaker.app.ui.composer.lengthLabel

/** How the dial writes times and the over or free line. */
object DialLabels {
    fun time(minute: Int): String = DialRules.clockMinute(minute).let { "%02d:%02d".format(it / 60, it % 60) }

    @Composable
    fun span(start: Int, length: Int): String = stringResource(R.string.dial_span, time(start), time(start + length), lengthLabel(length))

    @Composable
    fun overOrFree(capacity: DialRules.Capacity): String = if (capacity.over > 0) {
        stringResource(R.string.dial_over, lengthLabel(capacity.over))
    } else {
        stringResource(R.string.dial_free, lengthLabel(-capacity.over))
    }
}

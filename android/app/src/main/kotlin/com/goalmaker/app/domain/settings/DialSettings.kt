package com.goalmaker.app.domain.settings

import java.time.LocalTime

/**
 * How the Day Dial plans a day on this device (docs/day-dial.md): when the owner wakes and goes to
 * bed, the minutes a drag snaps to, and whether neighbours step aside.
 */
data class DialSettings(
    val wake: LocalTime = LocalTime.of(7, 0),
    val bed: LocalTime = LocalTime.of(23, 0),
    val snap: Int = 15,
    val makeRoom: Boolean = true,
) {
    companion object {
        val SNAPS = listOf(5, 15)
        val DEFAULT = DialSettings()
    }
}

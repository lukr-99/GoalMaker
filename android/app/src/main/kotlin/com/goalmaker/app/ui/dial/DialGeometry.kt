package com.goalmaker.app.ui.dial

import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.unit.IntSize
import com.goalmaker.app.domain.planning.DialRules
import kotlin.math.atan2
import kotlin.math.cos
import kotlin.math.hypot
import kotlin.math.roundToInt
import kotlin.math.sin

/** Turns ring units (docs/day-dial.md: the band runs from 300 to 384) into pixels of a square face. */
class DialGeometry(size: IntSize) {
    val centre = Offset(size.width / 2f, size.height / 2f)
    val scale: Float = minOf(size.width, size.height) / 2f / EXTENT

    fun radius(point: Offset): Float = hypot(point.x - centre.x, point.y - centre.y) / scale

    /** The day minute under [point], in the day that starts at [startHour]. */
    fun minute(point: Offset, startHour: Int): Int {
        val degrees = Math.toDegrees(atan2((point.x - centre.x).toDouble(), (centre.y - point.y).toDouble()))
        return DialRules.dayMinute(DialRules.minuteOfAngle(degrees).roundToInt() % DialRules.DAY, startHour)
    }

    /** The pixel at [radius] ring units in the direction of [minute]. */
    fun point(minute: Float, radius: Float): Offset {
        val radians = Math.toRadians(DialRules.angle(minute.toDouble()))
        return Offset(centre.x + (sin(radians) * radius * scale).toFloat(), centre.y - (cos(radians) * radius * scale).toFloat())
    }

    /** The ring units a lane covers: the band split between blocks that overlap. */
    fun lane(lane: DialRules.Lane): Pair<Float, Float> {
        val width = (DialRules.OUTER - DialRules.INNER).toFloat() / lane.of
        val inner = DialRules.INNER.toFloat() + lane.lane * width
        return inner to inner + width - if (lane.of > 1) 3f else 0f
    }

    companion object {
        const val EXTENT = 440f
        const val HABIT = 262f
        const val HAND = 268f
        const val NUMBERS = 414f
    }
}

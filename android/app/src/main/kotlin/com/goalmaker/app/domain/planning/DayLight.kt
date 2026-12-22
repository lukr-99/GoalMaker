package com.goalmaker.app.domain.planning

import kotlin.math.floor
import kotlin.math.pow

/**
 * The light of the day on the Day Dial (docs/day-dial.md): a wash over the background whose colour
 * follows the hour, cut down until text keeps 4.5:1. Pinned by contracts/vectors/dial.json.
 */
object DayLight {
    data class Sky(val red: Int, val green: Int, val blue: Int, val alpha: Double, val daylight: Boolean)

    private const val DAWN = 6 * 60
    private const val DUSK = 19 * 60 + 30
    private const val AA = 4.5

    private class Key(val minute: Int, val red: Int, val green: Int, val blue: Int, val alpha: Double)

    /** Keyframes around the clock: minute, colour, strength. */
    private val keys = listOf(
        Key(0, 40, 60, 160, 0.22),
        Key(5 * 60, 60, 70, 170, 0.2),
        Key(6 * 60 + 30, 255, 130, 80, 0.24),
        Key(9 * 60, 255, 200, 110, 0.14),
        Key(13 * 60, 150, 205, 255, 0.08),
        Key(17 * 60, 255, 190, 90, 0.14),
        Key(19 * 60 + 15, 255, 100, 70, 0.26),
        Key(21 * 60, 90, 70, 180, 0.22),
        Key(DialRules.DAY, 40, 60, 160, 0.22),
    )

    fun sky(minute: Int): Sky {
        val clock = DialRules.clockMinute(minute)
        val next = maxOf(1, keys.indexOfFirst { it.minute > clock })
        val a = keys[next - 1]
        val b = keys[next]
        val f = (clock - a.minute).toDouble() / (b.minute - a.minute)
        fun mix(from: Int, to: Int) = floor(from + (to - from) * f + 0.5).toInt()
        return Sky(
            mix(a.red, b.red),
            mix(a.green, b.green),
            mix(a.blue, b.blue),
            a.alpha + (b.alpha - a.alpha) * f,
            clock in DAWN until DUSK,
        )
    }

    /** Colours as 0xRRGGBB. The strongest wash up to [wish] that keeps every text on every surface AA. */
    fun safeAlpha(tint: Int, wish: Double, surfaces: List<Int>, texts: List<Int>): Double {
        var step = 0
        while (true) {
            val alpha = wish - step * 0.01
            if (alpha <= 1e-9) return 0.0
            val readable = surfaces.all { surface -> texts.all { contrast(channels(it), blend(channels(tint), channels(surface), alpha)) >= AA } }
            if (readable) return alpha
            step++
        }
    }

    private fun channels(color: Int) = doubleArrayOf((color shr 16 and 255).toDouble(), (color shr 8 and 255).toDouble(), (color and 255).toDouble())

    private fun blend(top: DoubleArray, bottom: DoubleArray, alpha: Double) = DoubleArray(3) { top[it] * alpha + bottom[it] * (1 - alpha) }

    private fun luminance(color: DoubleArray): Double {
        fun linear(value: Double): Double {
            val s = value / 255
            return if (s <= 0.04045) s / 12.92 else ((s + 0.055) / 1.055).pow(2.4)
        }
        return 0.2126 * linear(color[0]) + 0.7152 * linear(color[1]) + 0.0722 * linear(color[2])
    }

    private fun contrast(a: DoubleArray, b: DoubleArray): Double {
        val x = luminance(a)
        val y = luminance(b)
        return (maxOf(x, y) + 0.05) / (minOf(x, y) + 0.05)
    }
}

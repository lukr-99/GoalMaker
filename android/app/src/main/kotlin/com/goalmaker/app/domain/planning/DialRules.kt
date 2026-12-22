package com.goalmaker.app.domain.planning

import kotlin.math.floor

/**
 * The Day Dial's arithmetic (docs/day-dial.md), pinned by contracts/vectors/dial.json, which the
 * Windows app runs too. A day minute counts from the planning date's midnight and lies in the 1440
 * minutes from the day's start hour, so 01:30 with a 04:00 start is 1530.
 */
object DialRules {
    const val DAY = 1440

    /** What a task with no length is drawn and counted as; never saved. */
    const val DEFAULT_LENGTH = 30
    const val MIN_LENGTH = 5
    const val HOLD_MS = 800L

    /** The ring, in ring units: the radii gestures are judged by. */
    const val INNER = 300.0
    const val OUTER = 384.0
    private const val CENTRE = 190.0
    private const val PAST_EDGE = 446.0
    private const val PAST_GRAB = 50.0
    private const val FLICK_SPEED = 1.1

    fun length(minutes: Int?): Int = minutes ?: DEFAULT_LENGTH

    fun dayMinute(clockMinute: Int, startHour: Int): Int =
        Math.floorMod(clockMinute, DAY).let { if (it < startHour * 60) it + DAY else it }

    fun clockMinute(dayMinute: Int): Int = Math.floorMod(dayMinute, DAY)

    /** Degrees on the ring: noon at the top, midnight at the bottom, clockwise. */
    fun angle(minute: Double): Double = (((minute - 720) / DAY * 360) % 360 + 360) % 360

    fun minuteOfAngle(degrees: Double): Double = (((degrees / 360 * DAY + 720) % DAY) + DAY) % DAY

    /** To the nearest step, halves going up. */
    fun snap(minute: Double, step: Int): Int = floor(minute / step + 0.5).toInt() * step

    /** A start held inside the day. */
    fun fit(start: Int, length: Int, startHour: Int): Int =
        maxOf(startHour * 60, minOf(startHour * 60 + DAY - length, start))

    /** The wake and bed clock times as day minutes; a bed time at or before waking is after midnight. */
    fun sleep(wakeClock: Int, bedClock: Int, startHour: Int): Pair<Int, Int> {
        val wake = maxOf(wakeClock, startHour * 60)
        var bed = dayMinute(bedClock, startHour)
        if (bed <= wake) bed += DAY
        return wake to bed
    }

    data class Block(val id: String, val start: Int, val end: Int, val fixed: Boolean = false)

    data class Lane(val lane: Int, val of: Int)

    data class Stretch(val start: Int, val end: Int)

    /** Overlapping blocks side by side: by start, then the longer first, then id. */
    fun lanes(blocks: List<Block>): Map<String, Lane> {
        val lane = LinkedHashMap<String, Int>()
        val of = HashMap<String, Int>()
        val cluster = mutableListOf<String>()
        val ends = mutableListOf<Int>()
        var clusterEnd = Int.MIN_VALUE
        fun close() {
            cluster.forEach { of[it] = ends.size }
            cluster.clear()
            ends.clear()
        }
        for (block in blocks.sortedWith(compareBy<Block> { it.start }.thenByDescending { it.end }.thenBy { it.id })) {
            if (block.start >= clusterEnd) close()
            var free = ends.indexOfFirst { it <= block.start }
            if (free < 0) {
                ends += 0
                free = ends.lastIndex
            }
            ends[free] = block.end
            clusterEnd = maxOf(clusterEnd, block.end)
            cluster += block.id
            lane[block.id] = free
        }
        close()
        return lane.mapValues { (id, free) -> Lane(free, of.getValue(id)) }
    }

    /** The stretches two or more blocks cover, merged. */
    fun booked(blocks: List<Block>): List<Stretch> {
        val edges = blocks.flatMap { listOf(it.start to 1, it.end to -1) }.sortedWith(compareBy({ it.first }, { it.second }))
        val out = mutableListOf<Stretch>()
        var depth = 0
        var from = 0
        for ((at, delta) in edges) {
            val before = depth
            depth += delta
            if (before < 2 && depth >= 2) from = at
            if (before >= 2 && depth < 2 && at > from) {
                val last = out.lastOrNull()
                if (last != null && last.end >= from) out[out.lastIndex] = last.copy(end = at) else out += Stretch(from, at)
            }
        }
        return out
    }

    /**
     * The new starts of the open blocks that step aside for [movedId], which stays where the hand put
     * it. Each goes to the side its middle is on, pushes its own neighbours on and jumps over fixed
     * blocks; one with no room before the day's edge stays where it was.
     */
    fun makeRoom(blocks: List<Block>, movedId: String, min: Int, max: Int): Map<String, Int> {
        val moved = blocks.firstOrNull { it.id == movedId } ?: return emptyMap()
        fun middle(block: Block) = (block.start + block.end) / 2.0
        val fixed = blocks.filter { it.fixed && it.id != movedId }
        val flexible = blocks.filter { !it.fixed && it.id != movedId }
        val out = LinkedHashMap<String, Int>()
        for (direction in intArrayOf(1, -1)) {
            val side = flexible
                .filter { (if (middle(it) >= middle(moved)) 1 else -1) == direction }
                .sortedWith(compareBy<Block> { direction * middle(it) }.thenBy { it.id })
            val placed = mutableListOf(moved.start to moved.end)
            for (block in side) {
                val length = block.end - block.start
                var start = block.start
                fun hits(other: Pair<Int, Int>) = start < other.second && start + length > other.first
                // Only a block in the way of something already placed moves.
                if (placed.any(::hits)) {
                    while (true) {
                        val hit = (placed + fixed.map { it.start to it.end }).firstOrNull(::hits) ?: break
                        start = if (direction == 1) hit.second else hit.first - length
                    }
                }
                if (start < min || start + length > max) start = block.start
                if (start != block.start) out[block.id] = start
                placed += start to start + length
            }
        }
        return out
    }

    /** The first free start at or after [from] that fits [length] before [max], or null. */
    fun freeSlot(blocks: List<Block>, from: Int, length: Int, max: Int, step: Int): Int? {
        fun up(minute: Int) = Math.floorDiv(minute + step - 1, step) * step
        var start = up(from)
        for (block in blocks.sortedWith(compareBy({ it.start }, { it.id }))) {
            if (start + length <= block.start) break
            if (block.end > start) start = up(block.end)
        }
        return start.takeIf { it + length <= max }
    }

    /** A task as over and free counts it; [start] null is untimed, [length] null is unsaid. */
    data class Load(val start: Int?, val length: Int?, val done: Boolean = false)

    /**
     * How full the rest of a day is: [load] still to fit, [room] until bed, [over] the difference,
     * [waiting] the open blocks already past (not in the load) and [bookedTwice] in minutes.
     */
    data class Capacity(val load: Int, val room: Int, val over: Int, val waiting: Int, val bookedTwice: Int)

    fun capacity(tasks: List<Load>, from: Int, wake: Int, bed: Int): Capacity {
        val now = maxOf(from, wake)
        var load = 0
        var waiting = 0
        val open = mutableListOf<Block>()
        tasks.forEachIndexed { index, task ->
            if (task.done) return@forEachIndexed
            val length = length(task.length)
            val start = task.start
            if (start == null) {
                load += length
                return@forEachIndexed
            }
            open += Block(index.toString(), start, start + length)
            if (start + length <= now) waiting++ else load += start + length - maxOf(start, now)
        }
        val room = maxOf(0, bed - now)
        return Capacity(load, room, load - room, waiting, booked(open).sumOf { it.end - it.start })
    }

    enum class Edge { START, END }

    enum class Release { NONE, COMPLETE, MOVE, RESIZE, TOMORROW, UNTIME }

    /**
     * What a drag or a hold ends in. A hold completes only when let go without having moved, so a long
     * press that turns into a drag is a drag. [radius] and [grabRadius] are in ring units, [speed]
     * outwards in units per millisecond, [over] the drop target under the finger.
     */
    fun release(
        moved: Boolean,
        edge: Edge? = null,
        completable: Boolean = false,
        heldMs: Long = 0,
        radius: Double = 342.0,
        grabRadius: Double = 342.0,
        speed: Double = 0.0,
        over: Release? = null,
    ): Release = when {
        !moved -> if (completable && heldMs >= HOLD_MS) Release.COMPLETE else Release.NONE
        edge != null -> Release.RESIZE
        speed > FLICK_SPEED && radius > OUTER -> Release.TOMORROW
        over != null -> over
        radius < CENTRE -> Release.UNTIME
        radius > maxOf(PAST_EDGE, grabRadius + PAST_GRAB) -> Release.TOMORROW
        else -> Release.MOVE
    }
}

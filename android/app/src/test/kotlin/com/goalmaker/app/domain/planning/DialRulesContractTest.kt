package com.goalmaker.app.domain.planning

import com.goalmaker.app.contracts.ContractFiles
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.JsonNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.boolean
import kotlinx.serialization.json.booleanOrNull
import kotlinx.serialization.json.double
import kotlinx.serialization.json.doubleOrNull
import kotlinx.serialization.json.int
import kotlinx.serialization.json.intOrNull
import kotlinx.serialization.json.jsonArray
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import kotlinx.serialization.json.long
import kotlinx.serialization.json.longOrNull
import org.junit.Assert.assertEquals
import org.junit.Test

/** Runs contracts/vectors/dial.json, which the Windows app passes too. */
class DialRulesContractTest {
    private val vectors = ContractFiles.load("vectors/dial.json")

    private fun cases(group: String): List<JsonObject> = vectors.getValue(group).jsonArray.map { it.jsonObject }

    private fun JsonObject.text(name: String) = getValue(name).jsonPrimitive.content
    private fun JsonObject.int(name: String) = getValue(name).jsonPrimitive.int
    private fun JsonObject.number(name: String) = getValue(name).jsonPrimitive.double
    private fun JsonElement?.intOrNone() = (this as? JsonPrimitive)?.intOrNull
    private val JsonObject.name get() = text("name")

    private fun clock(text: String) = text.split(':').let { it[0].toInt() * 60 + it[1].toInt() }

    private fun blocks(element: JsonElement) = element.jsonArray.map { it.jsonObject }.map {
        DialRules.Block(it.text("id"), it.int("start"), it.int("end"), (it["fixed"] as? JsonPrimitive)?.booleanOrNull ?: false)
    }

    @Test
    fun `day minutes, angles, snapping and fitting`() {
        cases("dayMinute").forEach { assertEquals(it.name, it.int("expect"), DialRules.dayMinute(clock(it.text("clock")), it.int("startHour"))) }
        cases("angle").forEach { assertEquals(it.name, it.number("expect"), DialRules.angle(it.number("minute")), 1e-9) }
        cases("snap").forEach { assertEquals(it.name, it.int("expect"), DialRules.snap(it.number("minute"), it.int("step"))) }
        cases("fit").forEach { assertEquals(it.name, it.int("expect"), DialRules.fit(it.int("start"), it.int("length"), it.int("startHour"))) }
        cases("sleep").forEach {
            val expect = it.getValue("expect").jsonObject
            assertEquals(it.name, expect.int("wake") to expect.int("bed"), DialRules.sleep(clock(it.text("wake")), clock(it.text("bed")), it.int("startHour")))
        }
    }

    @Test
    fun `lanes, booked twice, making room and free slots`() {
        cases("lanes").forEach { case ->
            val expect = case.getValue("expect").jsonObject.mapValues { (_, pair) ->
                DialRules.Lane(pair.jsonArray[0].jsonPrimitive.int, pair.jsonArray[1].jsonPrimitive.int)
            }
            assertEquals(case.name, expect, DialRules.lanes(blocks(case.getValue("blocks"))))
        }
        cases("booked").forEach { case ->
            val expect = case.getValue("expect").jsonArray.map { DialRules.Stretch(it.jsonArray[0].jsonPrimitive.int, it.jsonArray[1].jsonPrimitive.int) }
            assertEquals(case.name, expect, DialRules.booked(blocks(case.getValue("blocks"))))
        }
        cases("makeRoom").forEach { case ->
            val expect = case.getValue("expect").jsonObject.mapValues { it.value.jsonPrimitive.int }
            assertEquals(case.name, expect, DialRules.makeRoom(blocks(case.getValue("blocks")), case.text("moved"), case.int("min"), case.int("max")))
        }
        cases("freeSlot").forEach { case ->
            val actual = DialRules.freeSlot(blocks(case.getValue("blocks")), case.int("from"), case.int("length"), case.int("max"), case.int("step"))
            assertEquals(case.name, case["expect"].intOrNone(), actual)
        }
    }

    @Test
    fun `over and free`() {
        cases("capacity").forEach { case ->
            val tasks = case.getValue("tasks").jsonArray.map { it.jsonObject }.map {
                DialRules.Load(it["start"].intOrNone(), it["length"].intOrNone(), (it["done"] as? JsonPrimitive)?.booleanOrNull ?: false)
            }
            val expect = case.getValue("expect").jsonObject
            val actual = DialRules.capacity(tasks, case.int("from"), case.int("wake"), case.int("bed"))
            val wanted = DialRules.Capacity(expect.int("load"), expect.int("room"), expect.int("over"), expect.int("waiting"), expect.int("bookedTwice"))
            assertEquals(case.name, wanted, actual)
        }
    }

    @Test
    fun `what a drag or hold ends in`() {
        cases("release").forEach { case ->
            fun value(name: String) = (case[name] as? JsonPrimitive)?.takeUnless { it == JsonNull }
            val actual = DialRules.release(
                moved = case.getValue("moved").jsonPrimitive.boolean,
                edge = value("edge")?.content?.let { DialRules.Edge.valueOf(it.uppercase()) },
                completable = value("completable")?.boolean ?: false,
                heldMs = value("heldMs")?.long ?: 0,
                radius = value("radius")?.double ?: 342.0,
                grabRadius = value("grabRadius")?.double ?: 342.0,
                speed = value("speed")?.double ?: 0.0,
                over = value("over")?.content?.let { DialRules.Release.valueOf(it.uppercase()) },
            )
            assertEquals(case.name, DialRules.Release.valueOf(case.text("expect").uppercase()), actual)
        }
    }

    @Test
    fun `the light by the hour`() {
        cases("light").forEach { case ->
            val expect = case.getValue("expect").jsonObject
            val sky = DayLight.sky(case.int("minute"))
            val tint = expect.getValue("tint").jsonArray.map { it.jsonPrimitive.int }
            assertEquals(case.name, tint, listOf(sky.red, sky.green, sky.blue))
            assertEquals(case.name, expect.number("alpha"), sky.alpha, 0.0005)
            assertEquals(case.name, expect.getValue("daylight").jsonPrimitive.boolean, sky.daylight)
        }
        fun color(element: JsonElement) = element.jsonPrimitive.content.removePrefix("#").toInt(16)
        cases("safeAlpha").forEach { case ->
            val tint = case.getValue("tint").jsonArray.map { it.jsonPrimitive.int }
            val actual = DayLight.safeAlpha(
                (tint[0] shl 16) or (tint[1] shl 8) or tint[2],
                case.number("wish"),
                case.getValue("surfaces").jsonArray.map(::color),
                case.getValue("texts").jsonArray.map(::color),
            )
            assertEquals(case.name, case.number("expect"), actual, 0.0005)
        }
    }
}

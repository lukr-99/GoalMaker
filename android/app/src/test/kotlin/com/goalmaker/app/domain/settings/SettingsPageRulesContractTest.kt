package com.goalmaker.app.domain.settings

import com.goalmaker.app.contracts.ContractFiles
import com.goalmaker.app.application.update.UpdateRequest
import com.goalmaker.app.ui.settings.SettingsCategory
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.JsonNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.boolean
import kotlinx.serialization.json.int
import kotlinx.serialization.json.jsonArray
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import org.junit.Assert.assertEquals
import org.junit.Test

/** Runs contracts/vectors/settings.json, which the Windows app passes too. */
class SettingsPageRulesContractTest {
    private val vectors = ContractFiles.load("vectors/settings.json")

    private fun JsonObject.text(name: String) = getValue(name).jsonPrimitive.content
    private fun JsonObject.cases(name: String) = getValue(name).jsonArray.map { it.jsonObject }
    private fun JsonObject.number(name: String) = getValue(name).jsonPrimitive.int
    private fun JsonObject.flag(name: String) = getValue(name).jsonPrimitive.boolean
    private fun JsonElement.ids() = jsonArray.map { it.jsonPrimitive.content }
    private fun JsonObject.idOrNull(name: String) = getValue(name).let { if (it is JsonNull) null else it.jsonPrimitive.content }

    @Test
    fun `the phone's categories are the contract's without the PC's, in its order`() {
        val phone = vectors.getValue("order").ids() - vectors.getValue("pcOnly").ids().toSet()
        assertEquals(phone, SettingsCategory.visible(devBuild = true).map { it.id })
        assertEquals(phone - vectors.getValue("devOnly").ids().toSet(), SettingsCategory.visible(devBuild = false).map { it.id })
    }

    @Test
    fun `the list and a page sit side by side from the contract's width`() {
        assertEquals(vectors.getValue("navigation").jsonObject.number("sideBySideFrom"), SettingsPageRules.SIDE_BY_SIDE_FROM)
    }

    @Test
    fun `every shownPage case`() {
        vectors.cases("shownPage").forEach { case ->
            val shown = SettingsPageRules.shownPage(case.idOrNull("open"), case.getValue("categories").ids(), case.flag("sideBySide"))
            assertEquals(case.text("name"), case.idOrNull("expect"), shown)
        }
    }

    @Test
    fun `every backCloses case`() {
        vectors.cases("backCloses").forEach { case ->
            assertEquals(case.text("name"), case.flag("expect"), SettingsPageRules.backCloses(case.idOrNull("shown"), case.flag("sideBySide")))
        }
    }

    @Test
    fun `every landing case`() {
        vectors.cases("landing").forEach { case ->
            val landing = SettingsCategory.landing(request = null, hasProblems = case.flag("problems"), updateWaiting = case.flag("update"))
            assertEquals(case.text("name"), case.idOrNull("expect"), landing?.id)
        }
    }

    @Test
    fun `every deep link opens the page the contract says, whatever else waits`() {
        vectors.cases("deepLinks").forEach { case ->
            val requests = when (case.text("link")) {
                "update" -> UpdateRequest.entries
                else -> error("unknown link")
            }
            requests.forEach { request ->
                assertEquals(case.text("name"), case.text("expect"), SettingsCategory.target(request)?.id)
                assertEquals(case.text("name"), case.text("expect"), SettingsCategory.landing(request, hasProblems = true, updateWaiting = false)?.id)
            }
        }
    }

    @Test
    fun `the saved mark's timing`() {
        val saved = vectors.getValue("saved").jsonObject
        assertEquals(saved.number("in"), SettingsPageRules.SAVED_IN_MILLIS)
        assertEquals(saved.number("hold").toLong(), SettingsPageRules.SAVED_HOLD_MILLIS)
        assertEquals(saved.number("out"), SettingsPageRules.SAVED_OUT_MILLIS)
    }
}

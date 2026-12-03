package com.goalmaker.app.application.planning

import com.goalmaker.app.contracts.ContractFiles
import kotlinx.serialization.json.JsonNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.boolean
import kotlinx.serialization.json.double
import kotlinx.serialization.json.int
import kotlinx.serialization.json.jsonArray
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import org.junit.Assert.assertEquals
import org.junit.Test

/** Runs contracts/vectors/quotes.json, which the Windows app and the connector pass too. */
class QuoteRulesContractTest {
    private val vectors = ContractFiles.load("vectors/quotes.json")

    private fun JsonObject.cases(name: String) = getValue(name).jsonArray.map { it.jsonObject }
    private fun JsonObject.text(name: String) = this[name]?.takeUnless { it is JsonNull }?.jsonPrimitive?.content

    @Test
    fun `the limits`() {
        val limits = vectors.getValue("limits").jsonObject
        assertEquals(limits.getValue("text").jsonPrimitive.int, QuoteRules.MAX_TEXT)
        assertEquals(limits.getValue("author").jsonPrimitive.int, QuoteRules.MAX_AUTHOR)
    }

    @Test
    fun clean() {
        for (case in vectors.cases("clean")) {
            val expect = case.getValue("expect").takeUnless { it is JsonNull }?.jsonObject?.let {
                QuoteDraft(it.text("text")!!, it.text("author"))
            }
            assertEquals(case.text("name"), expect, QuoteRules.clean(case.text("text"), case.text("author")))
        }
    }

    @Test
    fun order() {
        for (case in vectors.cases("order")) {
            val quotes = case.getValue("quotes").jsonArray.map { it.jsonObject }.map {
                QuoteItem(
                    id = it.text("id")!!,
                    text = it.text("id")!!,
                    position = it.getValue("position").jsonPrimitive.double,
                    createdAt = it.text("createdAt")!!,
                )
            }
            val expect = case.getValue("expect").jsonArray.map { it.jsonPrimitive.content }
            assertEquals(case.text("name"), expect, QuoteRules.ordered(quotes).map(QuoteItem::id))
        }
    }

    @Test
    fun same() {
        for (case in vectors.cases("same")) {
            assertEquals(
                case.text("name"),
                case.getValue("expect").jsonPrimitive.boolean,
                QuoteRules.same(case.text("a")!!, case.text("b")!!),
            )
        }
    }

    @Test
    fun `a two-part character at the limit is never cut in half`() {
        val emoji = "\uD83D\uDE80"
        val words = "a".repeat(QuoteRules.MAX_TEXT - 1) + emoji
        val author = "b".repeat(QuoteRules.MAX_AUTHOR - 1) + emoji

        val clean = QuoteRules.clean(words, author)!!

        assertEquals("a".repeat(QuoteRules.MAX_TEXT - 1), clean.text)
        assertEquals("b".repeat(QuoteRules.MAX_AUTHOR - 1), clean.author)
        assertEquals("a".repeat(QuoteRules.MAX_TEXT - 2) + emoji, QuoteRules.cut("a".repeat(QuoteRules.MAX_TEXT - 2) + emoji + "c", QuoteRules.MAX_TEXT))
    }
}

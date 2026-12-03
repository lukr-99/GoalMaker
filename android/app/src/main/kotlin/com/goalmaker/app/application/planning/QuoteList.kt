package com.goalmaker.app.application.planning

import com.goalmaker.app.application.sync.Replica
import com.goalmaker.app.domain.sync.SyncedTable
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.JsonNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.doubleOrNull

/**
 * The owner's quotes, read from the replica and changed through its outbox (docs/quotes.md). The
 * methods block on disk, so callers run them off the main thread.
 */
class QuoteList(
    private val replica: Replica,
    private val rows: NewRows,
    private val requestSync: () -> Unit,
) {
    /** Every quote that isn't deleted, in the owner's order ([QuoteRules.ordered]). */
    fun all(): List<QuoteItem> = QuoteRules.ordered(live().map(::toItem))

    /** The quote [id], or null when it is not there or deleted. */
    fun get(id: String): QuoteItem? = replica.get(TABLE, id)?.let(::toItem)?.takeUnless(QuoteItem::deleted)

    /** [all], again after every change to a quote. Collect it off the main thread. */
    fun watch(): Flow<List<QuoteItem>> = replica.watch(TABLE).map { all() }

    /** Adds a quote after the others, made by [madeBy]. Null with blank words or nobody signed in. */
    fun add(draft: QuoteDraft, madeBy: String = ProjectRules.OWNER): QuoteItem? {
        val clean = QuoteRules.clean(draft.text, draft.author) ?: return null
        val last = live().maxOfOrNull { it.number("position") ?: 0.0 }
        val row = rows.create(
            TABLE,
            values(clean) + mapOf(
                "position" to JsonPrimitive(last?.plus(1) ?: 0.0),
                "made_by" to JsonPrimitive(madeBy),
            ),
        ) ?: return null
        queue(row)
        return toItem(row)
    }

    /** Changes a quote's words and author. False with blank words or when the quote is gone. */
    fun update(id: String, draft: QuoteDraft): Boolean {
        val clean = QuoteRules.clean(draft.text, draft.author) ?: return false
        return change(id) { values -> values.putAll(values(clean)) }
    }

    /** Deletes a quote; [restore] brings it back. */
    fun delete(id: String): Boolean = change(id) { values -> values[SyncedTable.DELETED_AT] = JsonPrimitive(rows.timestamp()) }

    /** Brings a deleted quote back, as the undo after a delete does. */
    fun restore(id: String): Boolean {
        val row = replica.get(TABLE, id) ?: return false
        if (row.text(SyncedTable.DELETED_AT) == null) return false
        queue(JsonObject(LinkedHashMap(row).apply { put(SyncedTable.DELETED_AT, JsonNull) }))
        return true
    }

    /** Moves a quote one place up ([by] -1) or down ([by] 1). False at either end or when it is gone. */
    fun move(id: String, by: Int): Boolean {
        val ids = all().map(QuoteItem::id).toMutableList()
        val from = ids.indexOf(id)
        val to = from + by
        if (from < 0 || to !in ids.indices) return false
        ids.add(to, ids.removeAt(from))
        return reorder(ids)
    }

    /** Puts the quotes in the order of [ids]; a quote not named keeps its place after them. */
    fun reorder(ids: List<String>): Boolean {
        val byId = live().associateBy { it.text(SyncedTable.ID) }
        if (ids.any { it !in byId }) return false
        ids.forEachIndexed { index, id ->
            val row = byId.getValue(id)
            if (row.number("position") != index.toDouble()) {
                replica.queue(TABLE, JsonObject(LinkedHashMap(row).apply { put("position", JsonPrimitive(index.toDouble())) }))
            }
        }
        requestSync()
        return true
    }

    private fun values(draft: QuoteDraft): Map<String, JsonElement> = mapOf(
        "text" to JsonPrimitive(draft.text),
        "author" to (draft.author?.let(::JsonPrimitive) ?: JsonNull),
    )

    private fun live(): List<JsonObject> = replica.all(TABLE).filter { it.text(SyncedTable.DELETED_AT) == null }

    private fun change(id: String, edit: (MutableMap<String, JsonElement>) -> Unit): Boolean {
        val row = replica.get(TABLE, id)?.takeIf { it.text(SyncedTable.DELETED_AT) == null } ?: return false
        val values = LinkedHashMap(row)
        edit(values)
        queue(JsonObject(values))
        return true
    }

    private fun queue(row: JsonObject) {
        replica.queue(TABLE, row)
        requestSync()
    }

    private fun toItem(row: JsonObject) = QuoteItem(
        id = row.text(SyncedTable.ID).orEmpty(),
        text = row.text("text").orEmpty(),
        author = row.text("author"),
        position = row.number("position") ?: 0.0,
        createdAt = row.text(SyncedTable.CREATED_AT).orEmpty(),
        madeBy = row.text("made_by") ?: ProjectRules.OWNER,
        deleted = row.text(SyncedTable.DELETED_AT) != null,
    )

    private companion object {
        const val TABLE = "quotes"

        fun JsonObject.text(name: String): String? = (this[name] as? JsonPrimitive)?.takeUnless { it == JsonNull }?.content

        fun JsonObject.number(name: String): Double? = (this[name] as? JsonPrimitive)?.doubleOrNull
    }
}

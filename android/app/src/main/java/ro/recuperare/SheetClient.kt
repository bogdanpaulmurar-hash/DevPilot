package ro.recuperare

import org.json.JSONObject
import java.net.HttpURLConnection
import java.net.URL
import java.time.LocalDate
import java.time.LocalTime
import java.util.UUID

/** Writes one row to the shared journal through the Apps Script gateway (Code.gs). */
object SheetClient {
    const val DEVICE = "telefon"

    /** Returns "ok", "duplicate" (already answered elsewhere) or an error text. */
    fun send(store: Store, tip: String, slot: String, valoare: String, comentariu: String): String {
        val now = LocalTime.now()
        val body = JSONObject()
            .put("secret", store.secret)
            .put("id", UUID.randomUUID().toString())
            .put("data", LocalDate.now().toString())
            .put("ora", "%02d:%02d".format(now.hour, now.minute))
            .put("device", DEVICE)
            .put("tip", tip)
            .put("slot", slot)
            .put("valoare", valoare)
            .put("comentariu", comentariu)
        return try {
            val c = URL(store.url).openConnection() as HttpURLConnection
            c.requestMethod = "POST"
            c.doOutput = true
            c.instanceFollowRedirects = true
            c.connectTimeout = 15000; c.readTimeout = 20000
            c.setRequestProperty("Content-Type", "text/plain;charset=UTF-8") // avoids a CORS-style preflight
            c.outputStream.use { it.write(body.toString().toByteArray()) }
            val reply = JSONObject(c.inputStream.bufferedReader().readText())
            when {
                !reply.optBoolean("ok") -> reply.optString("error", "eroare")
                reply.has("duplicate") -> "duplicate"
                else -> "ok"
            }
        } catch (e: Exception) {
            "fără conexiune: ${e.javaClass.simpleName}"
        }
    }

    fun checkinSlot(): String {
        val tip = if (LocalTime.now().hour < 15) "checkin_dimineata" else "checkin_seara"
        return "${LocalDate.now()}|$tip"
    }

    /** Names of the fixed medicines for this part of the day, read from the "medicamente" tab (never kept in the repo). */
    fun medsFor(store: Store, morning: Boolean): List<String> = try {
        val u = "${store.url}?what=meds&secret=${java.net.URLEncoder.encode(store.secret, "UTF-8")}"
        val c = URL(u).openConnection() as HttpURLConnection
        c.connectTimeout = 15000; c.readTimeout = 20000
        val rows = JSONObject(c.inputStream.bufferedReader().readText()).optJSONArray("meds")
        val want = if (morning) "dimineata" else "seara"
        (0 until (rows?.length() ?: 0)).map { rows!!.getJSONObject(it) }
            .filter { it.optString("moment") == want && it.optString("la_nevoie") != "da" }
            .map { it.optString("nume") }
    } catch (e: Exception) { emptyList() }
}

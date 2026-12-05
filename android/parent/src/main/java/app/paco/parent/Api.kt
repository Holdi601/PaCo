package app.paco.parent

import android.os.Build
import org.json.JSONObject
import java.io.BufferedReader
import java.io.InputStreamReader
import java.net.HttpURLConnection
import java.net.URL

/** The two calls the app makes: pairing and the alarm stream (server-sent events). */
object Api {
    class PairResult(val appId: String, val token: String, val family: String)
    class HttpError(val code: Int) : Exception("HTTP $code")

    /** Only https – the PaCo server always has TLS (debug builds also accept the emulator's view of the PC). */
    fun normalizeServer(raw: String): String? {
        var s = raw.trim().trimEnd('/')
        if (s.isEmpty()) return null
        if (!s.contains("://")) s = "https://$s"
        val url = runCatching { URL(s) }.getOrNull() ?: return null
        if (url.host.isNullOrEmpty()) return null
        val devHttp = DevOptions.ALLOW_EMULATOR_HTTP && url.protocol == "http" && url.host == "localhost"
        if (url.protocol != "https" && !devHttp) return null
        return "${url.protocol}://${url.host}${if (url.port > 0) ":${url.port}" else ""}"
    }

    fun pair(server: String, code: String): PairResult {
        val c = URL("$server/api/parent-app/pair").openConnection() as HttpURLConnection
        try {
            c.requestMethod = "POST"
            c.connectTimeout = 15_000
            c.readTimeout = 20_000
            c.doOutput = true
            c.setRequestProperty("Content-Type", "application/json")
            val body = JSONObject().put("code", code).put("name", "${Build.MANUFACTURER} ${Build.MODEL}".trim())
            c.outputStream.use { it.write(body.toString().toByteArray()) }
            if (c.responseCode != 200) throw HttpError(c.responseCode)
            val json = JSONObject(c.inputStream.bufferedReader().use { it.readText() })
            return PairResult(json.getString("appId"), json.getString("token"), json.optString("familyName"))
        } finally {
            c.disconnect()
        }
    }

    class Message(val id: Long, val title: String, val body: String, val priority: Int, val url: String?, val tags: String)

    /**
     * Blocks while the stream is open and calls [onMessage] for each alarm. Returns normally when the server closes
     * the stream; throws [HttpError] (401 = this phone was removed) or an IOException on network trouble.
     */
    fun stream(server: String, auth: String, lastId: Long, onOpen: () -> Unit, onMessage: (Message) -> Unit, connection: (HttpURLConnection) -> Unit) {
        val c = URL("$server/api/parent-app/events").openConnection() as HttpURLConnection
        connection(c)
        try {
            c.connectTimeout = 15_000
            c.readTimeout = 70_000 // the server pings every 25 s
            c.setRequestProperty("Authorization", auth)
            c.setRequestProperty("Accept", "text/event-stream")
            if (lastId > 0) c.setRequestProperty("Last-Event-ID", lastId.toString())
            if (c.responseCode != 200) throw HttpError(c.responseCode)
            onOpen()
            BufferedReader(InputStreamReader(c.inputStream, Charsets.UTF_8)).use { reader ->
                var data = StringBuilder()
                var id = 0L
                while (true) {
                    val line = reader.readLine() ?: return
                    when {
                        line.isEmpty() -> {
                            if (data.isNotEmpty()) {
                                val j = JSONObject(data.toString())
                                onMessage(Message(
                                    if (id > 0) id else j.optLong("id"),
                                    j.optString("title"), j.optString("body"), j.optInt("priority", 3),
                                    j.optString("url").takeIf { it.isNotEmpty() && it != "null" }, j.optString("tags"),
                                ))
                            }
                            data = StringBuilder()
                            id = 0
                        }
                        line.startsWith(":") -> Unit
                        line.startsWith("id:") -> id = line.substring(3).trim().toLongOrNull() ?: 0
                        line.startsWith("data:") -> data.append(line.substring(5).trim())
                    }
                }
            }
        } finally {
            c.disconnect()
        }
    }
}

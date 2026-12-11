package ro.recuperare

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import java.time.LocalTime
import kotlin.concurrent.thread

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val store = Store(this)
        setContent { MaterialTheme { Surface { App(store) } } }
    }
}

@OptIn(ExperimentalLayoutApi::class)
@Composable
fun App(store: Store) {
    var setup by remember { mutableStateOf(!store.ready) }
    if (setup) { Setup(store) { setup = false }; return }

    val morning = LocalTime.now().hour < 15
    val meds = remember { mutableStateMapOf<String, Boolean>() }
    LaunchedEffect(Unit) { thread { SheetClient.medsFor(store, morning).forEach { meds.putIfAbsent(it, false) } } }
    var pain by remember { mutableStateOf<Int?>(null) }
    var tens by remember { mutableStateOf("Nu") }
    var status by remember { mutableStateOf("") }

    Column(Modifier.verticalScroll(rememberScrollState()).padding(20.dp).systemBarsPadding(), verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Text(if (morning) "Check-in de dimineață" else "Check-in de seară", style = MaterialTheme.typography.headlineSmall)
        Text("Durere acum (0 = deloc, 10 = maximă)")
        FlowRow(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            (0..10).forEach { n -> FilterChip(selected = pain == n, onClick = { pain = n }, label = { Text("$n") }) }
        }
        if (morning) {
            Text("Medicamente de dimineață")
            meds.keys.toList().forEach { m ->
                Row { Checkbox(checked = meds[m] == true, onCheckedChange = { meds[m] = it }); Text(m, Modifier.padding(top = 12.dp)) }
            }
        }
        Text("TENS")
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            listOf("Nu", "15 min", "30 min").forEach { t -> FilterChip(selected = tens == t, onClick = { tens = t }, label = { Text(t) }) }
        }
        Button(onClick = {
            val p = pain ?: run { status = "Alege durerea."; return@Button }
            status = "Se trimite..."
            val comment = "meds: " + meds.filter { it.value }.keys.joinToString(", ").ifEmpty { "-" } + "; tens: $tens"
            thread {
                val r = SheetClient.send(store, if (morning) "checkin_dimineata" else "checkin_seara", SheetClient.checkinSlot(), p.toString(), comment)
                status = when (r) { "ok" -> "Trimis."; "duplicate" -> "Deja răspuns de pe alt device."; else -> r }
            }
        }, Modifier.fillMaxWidth()) { Text("Trimite check-in") }
        if (status.isNotEmpty()) Text(status)
        TextButton(onClick = { setup = true }) { Text("Setări conexiune") }
    }
}

@Composable
fun Setup(store: Store, done: () -> Unit) {
    var url by remember { mutableStateOf(store.url) }
    var secret by remember { mutableStateOf(store.secret) }
    Column(Modifier.padding(20.dp).systemBarsPadding(), verticalArrangement = Arrangement.spacedBy(12.dp)) {
        Text("Conexiune la jurnal", style = MaterialTheme.typography.headlineSmall)
        OutlinedTextField(url, { url = it }, label = { Text("Adresa /exec") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(secret, { secret = it }, label = { Text("Parola") }, modifier = Modifier.fillMaxWidth())
        Button(onClick = { store.url = url; store.secret = secret; if (store.ready) done() }) { Text("Salvează") }
    }
}

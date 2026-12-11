package ro.recuperare

import android.content.Context
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey

/** URL and secret of the Sheet gateway; kept encrypted on the phone, never in the repository. */
class Store(context: Context) {
    private val prefs = EncryptedSharedPreferences.create(
        context, "recuperare",
        MasterKey.Builder(context).setKeyScheme(MasterKey.KeyScheme.AES256_GCM).build(),
        EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
        EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM
    )
    var url: String
        get() = prefs.getString("url", "") ?: ""
        set(v) = prefs.edit().putString("url", v.trim()).apply()
    var secret: String
        get() = prefs.getString("secret", "") ?: ""
        set(v) = prefs.edit().putString("secret", v.trim()).apply()
    val ready get() = url.startsWith("https://") && secret.isNotEmpty()
}

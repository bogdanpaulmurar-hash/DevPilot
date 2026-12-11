plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
}

android {
    namespace = "ro.recuperare"
    compileSdk = 35
    defaultConfig {
        applicationId = "ro.recuperare"
        minSdk = 29
        targetSdk = 35
        versionCode = 1
        versionName = "0.1.0"
    }
    // A stable key (from CI secrets) lets a new APK install over the old one. Without it the debug key is used.
    val ks = System.getenv("RECUPERARE_KEYSTORE")
    if (ks != null) {
        signingConfigs {
            create("fixed") {
                storeFile = file(ks)
                storePassword = System.getenv("RECUPERARE_KEYSTORE_PASSWORD")
                keyAlias = System.getenv("RECUPERARE_KEY_ALIAS")
                keyPassword = System.getenv("RECUPERARE_KEYSTORE_PASSWORD")
            }
        }
        buildTypes { debug { signingConfig = signingConfigs.getByName("fixed") } }
    }
    buildFeatures { compose = true }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    kotlinOptions { jvmTarget = "17" }
}

dependencies {
    implementation(platform("androidx.compose:compose-bom:2024.09.00"))
    implementation("androidx.compose.material3:material3")
    implementation("androidx.compose.ui:ui")
    implementation("androidx.activity:activity-compose:1.9.2")
    implementation("androidx.security:security-crypto:1.1.0-alpha06")
}

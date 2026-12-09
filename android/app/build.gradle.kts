// Android-App von StudioInventory (ab 1.38.0): zeigt die Handy-Kopie aus Google Drive an
// und schickt neue Wünsche als kleine Dateien zurück (Ordner „vom-handy“). Konzept: SYNC.md.
plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

// Versionsnummer aus der Datei VERSION im Hauptordner (z. B. 1.38.0 → versionCode 13800)
val appVersion = rootProject.file("../VERSION").readText().trim()
val parts = appVersion.split(".").map { it.toIntOrNull() ?: 0 } + listOf(0, 0, 0)
val code = parts[0] * 10000 + parts[1] * 100 + parts[2]

android {
    namespace = "de.doeklong.studioinventory"
    compileSdk = 34

    defaultConfig {
        applicationId = "de.doeklong.studioinventory"
        minSdk = 26
        targetSdk = 34
        versionCode = code
        versionName = appVersion
    }

    // Fester Testschlüssel (Standard-Debug-Schlüssel, Passwort „android“), damit jede neue APK über die alte
    // installiert werden kann. Für eine Veröffentlichung im Play Store wäre ein eigener Schlüssel nötig.
    signingConfigs {
        create("fixed") {
            storeFile = rootProject.file("debug.keystore")
            storePassword = "android"
            keyAlias = "androiddebugkey"
            keyPassword = "android"
        }
    }

    buildTypes {
        release {
            isMinifyEnabled = false
            signingConfig = signingConfigs.getByName("fixed")
        }
        debug {
            signingConfig = signingConfigs.getByName("fixed")
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions {
        jvmTarget = "17"
    }
}

dependencies {
    implementation("androidx.webkit:webkit:1.11.0")
}

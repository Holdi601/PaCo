plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

// Release signing from environment variables (CI secrets) – without them the APK is signed with the debug key.
val keystorePath: String? = System.getenv("PACO_APK_KEYSTORE")

android {
    namespace = "app.paco.parent"
    compileSdk = 35

    defaultConfig {
        applicationId = "app.paco.parent"
        minSdk = 26
        targetSdk = 35
        versionCode = (System.getenv("PACO_VERSION_CODE") ?: "1").toInt()
        versionName = System.getenv("PACO_VERSION") ?: "0.1.0"
    }

    signingConfigs {
        if (keystorePath != null) {
            create("release") {
                storeFile = file(keystorePath)
                storePassword = System.getenv("PACO_APK_KEYSTORE_PASSWORD")
                keyAlias = System.getenv("PACO_APK_KEY_ALIAS") ?: "paco"
                keyPassword = System.getenv("PACO_APK_KEY_PASSWORD") ?: System.getenv("PACO_APK_KEYSTORE_PASSWORD")
            }
        }
    }

    buildTypes {
        release {
            isMinifyEnabled = false
            signingConfig = if (keystorePath != null) signingConfigs.getByName("release") else signingConfigs.getByName("debug")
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
    implementation("androidx.core:core-ktx:1.15.0")
    implementation("androidx.appcompat:appcompat:1.7.0")
    implementation("androidx.biometric:biometric:1.1.0")
}

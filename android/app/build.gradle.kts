plugins { id("com.android.application") }
android {
    namespace = "com.onsel.vncsel"
    compileSdk = 34
    defaultConfig { applicationId = "com.onsel.vncsel"; minSdk = 24; targetSdk = 34; versionCode = 27; versionName = "2.6.1" }
    // İmza anahtarı depoda durmaz. IMZA_DOSYA ve IMZA_SIFRE verilirse onunla, verilmezse deneme anahtarıyla imzalanır
    val imza = System.getenv("IMZA_DOSYA")
    signingConfigs { if (imza != null) create("sel") { storeFile = file(imza); storePassword = System.getenv("IMZA_SIFRE"); keyAlias = "vncsel"; keyPassword = System.getenv("IMZA_SIFRE") } }
    buildTypes { release { isMinifyEnabled = false; signingConfig = signingConfigs.getByName(if (imza != null) "sel" else "debug") } }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    lint { checkReleaseBuilds = false }
}

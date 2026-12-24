plugins { id("com.android.application") }
android {
    namespace = "com.onsel.vncsel"
    compileSdk = 34
    defaultConfig { applicationId = "com.onsel.vncsel"; minSdk = 24; targetSdk = 34; versionCode = 20; versionName = "2.0" }

    signingConfigs { create("sel") { storeFile = file("imza.jks"); storePassword = "vncsel"; keyAlias = "vncsel"; keyPassword = "vncsel" } }
    buildTypes { release { isMinifyEnabled = false; signingConfig = signingConfigs.getByName("sel") } }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    lint { checkReleaseBuilds = false }
}

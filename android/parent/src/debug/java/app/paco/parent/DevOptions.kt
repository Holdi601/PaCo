package app.paco.parent

/** Debug builds only: allow a local test server on the development PC (emulator via "adb reverse") over http. */
internal object DevOptions {
    const val ALLOW_EMULATOR_HTTP = true
}

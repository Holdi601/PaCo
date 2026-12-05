package app.paco.parent

import android.app.Activity
import android.graphics.Typeface
import android.text.InputType
import android.util.TypedValue
import android.view.View
import android.view.WindowManager
import android.widget.Button
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView

/** Tiny view helpers – the app has only two simple screens, so no layout files. */
internal fun Activity.dp(v: Int) = TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v.toFloat(), resources.displayMetrics).toInt()

/** No screenshots, no screen recording, no preview in the app switcher. */
internal fun Activity.secure() = window.setFlags(WindowManager.LayoutParams.FLAG_SECURE, WindowManager.LayoutParams.FLAG_SECURE)

internal fun Activity.column(): Pair<ScrollView, LinearLayout> {
    val col = LinearLayout(this).apply {
        orientation = LinearLayout.VERTICAL
        setPadding(dp(24), dp(32), dp(24), dp(24))
    }
    val scroll = ScrollView(this).apply { addView(col); isFillViewport = true }
    return scroll to col
}

internal fun Activity.heading(text: String) = TextView(this).apply {
    this.text = text
    setTextSize(TypedValue.COMPLEX_UNIT_SP, 22f)
    setTypeface(typeface, Typeface.BOLD)
    setPadding(0, 0, 0, dp(12))
}

internal fun Activity.label(text: String = "") = TextView(this).apply {
    this.text = text
    setTextSize(TypedValue.COMPLEX_UNIT_SP, 15f)
    setPadding(0, dp(6), 0, dp(6))
}

internal fun Activity.field(hint: String, pin: Boolean = false) = EditText(this).apply {
    this.hint = hint
    isSingleLine = true
    inputType = if (pin) InputType.TYPE_CLASS_NUMBER or InputType.TYPE_NUMBER_VARIATION_PASSWORD
    else InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_URI
    importantForAutofill = View.IMPORTANT_FOR_AUTOFILL_NO
}

internal fun Activity.button(text: String, onClick: () -> Unit) = Button(this).apply {
    this.text = text
    setOnClickListener { onClick() }
}

package com.iwayplus.scanner

import android.os.Handler
import android.os.Looper
import android.webkit.JavascriptInterface

class WebHostChannel(private val listener: IwayplusMessageListener) {
  private val main = Handler(Looper.getMainLooper())

  @JavascriptInterface
  fun postMessage(message: String) {
    main.post { listener.onMessage(message) }
  }
}

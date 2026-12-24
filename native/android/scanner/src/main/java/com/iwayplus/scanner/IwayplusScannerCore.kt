package com.iwayplus.scanner

import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.provider.Settings
import org.json.JSONObject

class IwayplusScannerCore(
  context: Context,
  private val moduleVersion: String,
  private val listener: IwayplusMessageListener,
) {
  private val appContext = context.applicationContext
  private val main = Handler(Looper.getMainLooper())
  private val sink = ScannerSink { type, payloadJson -> onMain { send(type, payloadJson) } }

  private val ble = BleScanner(appContext, sink)
  private val gps = GpsScanner(appContext, sink)
  private val heading = HeadingScanner(appContext, sink)
  private val accel = AccelScanner(appContext, sink)
  private val speaker = Speaker(appContext, sink)

  private var sequence = 0L
  private var announced = false

  fun configure(configJson: String) {
    val config = ScannerConfig.fromJson(configJson)
    ble.configure(config)
    gps.configure(config)
    heading.configure(config)
    accel.configure(config)
  }

  fun start(stream: String) {
    announceOnce()
    when (stream) {
      "ble" -> ble.start()
      "gps" -> gps.start()
      "heading" -> heading.start()
      "accel" -> accel.start()
    }
  }

  fun stop(stream: String) {
    when (stream) {
      "ble" -> ble.stop()
      "gps" -> gps.stop()
      "heading" -> heading.stop()
      "accel" -> accel.stop()
    }
  }

  fun stopAll() {
    ble.stop()
    gps.stop()
    heading.stop()
    accel.stop()
    sequence = 0
    announced = false
  }

  fun publishState(): String {
    val state = stateJson()
    send("adapter", state)
    return state
  }

  fun speak(requestJson: String) = speaker.speak(requestJson)

  fun stopSpeaking() = speaker.stop()

  fun openSettings() {
    appContext.startActivity(
      Intent(
        Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
        Uri.fromParts("package", appContext.packageName, null),
      ).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK),
    )
  }

  private fun announceOnce() {
    if (announced) return
    announced = true
    send(
      "hello",
      JSONObject()
        .put("moduleVersion", moduleVersion)
        .put("platform", "android")
        .put("osVersion", Build.VERSION.RELEASE ?: "unknown")
        .toString(),
    )
    send("adapter", stateJson())
  }

  private fun stateJson(): String = JSONObject()
    .put("bluetooth", ble.powerState())
    .put("location", gps.powerState())
    .put(
      "permissions",
      JSONObject()
        .put("bluetooth", ble.hasPermission())
        .put("location", gps.hasPermission()),
    )
    .put(
      "scanning",
      JSONObject()
        .put("ble", ble.isScanning)
        .put("gps", gps.isScanning)
        .put("heading", heading.isScanning)
        .put("accel", accel.isScanning),
    )
    .toString()

  private fun send(type: String, payloadJson: String) {
    sequence += 1
    val envelope = StringBuilder(payloadJson.length + 96)
      .append("{\"v\":").append(PROTOCOL_VERSION)
      .append(",\"seq\":").append(sequence)
      .append(",\"t\":").append(System.currentTimeMillis())
      .append(",\"type\":\"").append(type)
      .append("\",\"payload\":").append(payloadJson)
      .append('}')
      .toString()
    listener.onMessage(envelope)
  }

  private fun onMain(block: () -> Unit) {
    if (Looper.myLooper() == Looper.getMainLooper()) block() else main.post(block)
  }

  private companion object {
    const val PROTOCOL_VERSION = 1
  }
}

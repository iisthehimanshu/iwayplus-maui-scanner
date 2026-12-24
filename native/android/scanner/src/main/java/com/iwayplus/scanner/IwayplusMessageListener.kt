package com.iwayplus.scanner

fun interface IwayplusMessageListener {
  fun onMessage(json: String)
}

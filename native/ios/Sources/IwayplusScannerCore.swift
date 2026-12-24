import Foundation
import UIKit

@objc(IwayplusScannerCore)
public final class IwayplusScannerCore: NSObject {
  private static let protocolVersion = 1

  private let moduleVersion: String
  private let onMessage: (String) -> Void
  private var implStorage: IwayplusScannerImpl?
  private var sequence: Int64 = 0
  private var announced = false

  @objc public init(moduleVersion: String, onMessage: @escaping (String) -> Void) {
    self.moduleVersion = moduleVersion
    self.onMessage = onMessage
    super.init()
  }

  private var impl: IwayplusScannerImpl {
    if let impl = implStorage { return impl }
    let impl = IwayplusScannerImpl()
    impl.onEvent = { [weak self] type, payloadJson in
      if Thread.isMainThread {
        self?.send(type, payloadJson)
      } else {
        DispatchQueue.main.async { self?.send(type, payloadJson) }
      }
    }
    implStorage = impl
    return impl
  }

  @objc public func configure(_ configJson: String) {
    impl.configure(configJson)
  }

  @objc public func start(_ stream: String) {
    announceOnce()
    switch stream {
    case "ble": impl.startBle()
    case "gps": impl.startGps()
    case "heading": impl.startHeading()
    case "accel": impl.startAccel()
    default: break
    }
  }

  @objc public func stop(_ stream: String) {
    switch stream {
    case "ble": implStorage?.stopBle()
    case "gps": implStorage?.stopGps()
    case "heading": implStorage?.stopHeading()
    case "accel": implStorage?.stopAccel()
    default: break
    }
  }

  @objc public func stopAll() {
    implStorage?.stopAll()
    sequence = 0
    announced = false
  }

  @objc public func getState() -> String {
    let state = impl.stateJson()
    send("adapter", state)
    return state
  }

  @objc public func requestLocationPermission(_ completion: @escaping (Bool) -> Void) {
    impl.requestLocationPermission(completion)
  }

  @objc public func speak(_ requestJson: String) {
    impl.speak(requestJson)
  }

  @objc public func stopSpeaking() {
    implStorage?.stopSpeaking()
  }

  @objc public func openSettings() {
    _ = impl.openSettings()
  }

  private func announceOnce() {
    guard !announced else { return }
    announced = true
    let hello = [
      "moduleVersion": moduleVersion,
      "platform": "ios",
      "osVersion": UIDevice.current.systemVersion,
    ]
    if let data = try? JSONSerialization.data(withJSONObject: hello),
      let json = String(data: data, encoding: .utf8)
    {
      send("hello", json)
    }
    send("adapter", impl.stateJson())
  }

  private func send(_ type: String, _ payloadJson: String) {
    sequence += 1
    let millis = Int64(Date().timeIntervalSince1970 * 1000)
    onMessage(
      "{\"v\":\(Self.protocolVersion),\"seq\":\(sequence),\"t\":\(millis),"
        + "\"type\":\"\(type)\",\"payload\":\(payloadJson)}")
  }
}

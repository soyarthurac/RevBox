// swift-tools-version: 5.9
import PackageDescription

// The parts of the iOS app that can be tested without Xcode: pairing-link parsing (the same rules as
// AgentLink.kt) and the allowlist used by the native /agent proxy. The app target links this package.
let package = Package(
    name: "RevBoxKit",
    platforms: [.iOS(.v15), .macOS(.v12)],
    products: [
        .library(name: "RevBoxKit", targets: ["RevBoxKit"]),
    ],
    targets: [
        .target(name: "RevBoxKit"),
        .testTarget(name: "RevBoxKitTests", dependencies: ["RevBoxKit"]),
    ]
)

import SwiftUI
import XCTest
@testable import Morpho_Market

@MainActor
final class CardTypingTests: XCTestCase {
    private func field(_ label: String, in view: UIView) -> UITextField? {
        if let f = view as? UITextField, f.placeholder == label { return f }
        return view.subviews.lazy.compactMap { self.field(label, in: $0) }.first
    }

    private func settle(_ seconds: Double) { RunLoop.main.run(until: .now + seconds) }

    /// Types each entry into the real card page, with small uneven gaps
    /// between keys, and checks what the field shows and the shop holds.
    private func check(_ label: String, _ entries: [String], reads want: String, _ held: (Card) -> String) throws {
        let checkout = CheckoutState()
        let window = UIWindow(windowScene: try XCTUnwrap(UIApplication.shared.connectedScenes.first as? UIWindowScene))
        window.rootViewController = UIHostingController(
            rootView: PaymentView().environment(Shop()).environment(Router()).environment(checkout))
        window.makeKeyAndVisible()
        settle(0.5)
        let f = try XCTUnwrap(field(label, in: window))
        f.becomeFirstResponder()
        settle(0.5)
        for entry in entries {
            for c in entry { f.insertText(String(c)); settle(.random(in: 0...0.02)) }
            settle(0.06)
            XCTAssertEqual([f.text ?? "", held(checkout.card)], [want, want], "typed \(entry)")
            while f.hasText { f.deleteBackward(); settle(0.02) }
            settle(0.03)
        }
    }

    // The slash went missing in about 1 entry of 25, so this needs many.
    func testExpiryKeepsItsSlashHoweverFastItIsTyped() throws {
        try check("Expiry (MM/YY)", (0..<120).map { ["12/30", "1230"][$0 % 2] }, reads: "12/30") { $0.expiry }
    }

    func testExpiryDropsExtraDigits() throws {
        try check("Expiry (MM/YY)", ["12/3099", "123099"], reads: "12/30") { $0.expiry }
    }

    func testCardNumberKeepsItsSpacesHoweverFastItIsTyped() throws {
        try check("Card number", Array(repeating: "4242424242424242", count: 15), reads: "4242 4242 4242 4242") { $0.number }
    }
}

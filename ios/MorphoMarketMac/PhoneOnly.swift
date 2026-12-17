import SwiftUI

// What the shared screens ask of a phone's on-screen keyboard. A Mac has a
// keyboard of its own, so here each one changes nothing.

enum UIKeyboardType { case `default`, numberPad, emailAddress }

enum Capitalization { case never, characters }

extension View {
    func keyboardType(_: UIKeyboardType) -> some View { self }
    func textInputAutocapitalization(_: Capitalization) -> some View { self }
}

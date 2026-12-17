# Morpho Market

A store for [Mobium](https://github.com/mobiumdev/mobium) merch, built
natively twice, in **SwiftUI** for iOS and **Jetpack Compose** for Android,
and for TVs: **Fire TV**, Android TV and Google TV, and **Apple TV**, driven
with a remote. It
is an *app under test*: a full checkout with discount codes, tax and
shipping, and a switch of **deliberate bugs** that a test suite can be
scored against.

Nothing is for sale. The catalog, prices and orders are local, and there is
no network, so a run is deterministic and works offline.

## See it run

One Mobium test, checkout test **A** from `tests/checkout.test.json`, on
both platforms: two Logo Tees and a mug, the code WELCOME10, standard
shipping to New York, the spec's test card. It asserts every line of the
summary and places the order. The same test file drives both apps.
Shown at double speed.

| Android (Jetpack Compose) | iOS (SwiftUI) |
|---|---|
| <img src="docs/media/android-checkout.gif" width="270" alt="Checkout test A on an Android 15 emulator, from the catalog to the order placed"> | <img src="docs/media/ios-checkout.gif" width="270" alt="Checkout test A on an iPhone 17 Pro simulator, from the catalog to the order placed"> |
| [Full run, MP4](docs/media/android-checkout.mp4) | [Full run, MP4](docs/media/ios-checkout.mp4) |

The screens the test passes through, Android above and iOS below:

| Catalog | Product | Cart | Placed |
|---|---|---|---|
| <img src="docs/media/android-catalog.png" width="180" alt="Android catalog with product photographs"> | <img src="docs/media/android-product.png" width="180" alt="Android product page: Logo Tee, $24.00"> | <img src="docs/media/android-cart.png" width="180" alt="Android cart with two tees and a mug"> | <img src="docs/media/android-placed.png" width="180" alt="Android: order MS-000001 placed, $69.23"> |
| <img src="docs/media/ios-catalog.png" width="180" alt="iOS catalog with product photographs"> | <img src="docs/media/ios-product.png" width="180" alt="iOS product page: Logo Tee, $24.00"> | <img src="docs/media/ios-cart.png" width="180" alt="iOS cart: WELCOME10 applied, $57.60 before shipping and tax"> | <img src="docs/media/ios-placed.png" width="180" alt="iOS: order MS-000001 placed, $69.23"> |

**On a TV**, the same checkout with the remote (`tests-tv/tv.test.json`):
every move a D-pad press, every choice a select, and a check after each press
of where focus went. Shown at double speed.

<img src="docs/media/tv-checkout.gif" width="480" alt="The TV checkout driven with a remote on an Android TV emulator, from the catalog to the order placed">

[Full run, MP4](docs/media/tv-checkout.mp4)

| Catalog | Product | Cart | Review | Placed |
|---|---|---|---|---|
| <img src="docs/media/tv-catalog.png" width="170" alt="TV catalog in five columns"> | <img src="docs/media/tv-product.png" width="170" alt="TV product page: the photograph beside size M chosen and quantity 2"> | <img src="docs/media/tv-cart.png" width="170" alt="TV cart with WELCOME10 applied"> | <img src="docs/media/tv-review.png" width="170" alt="TV review: total $69.23, focus on Place order"> | <img src="docs/media/tv-placed.png" width="170" alt="TV: order MS-000001 placed, $69.23"> |

**On a Meta Quest**, the Android app unchanged, as a panel on the Meta
Spatial Simulator (Horizon OS): checkout test **A** again, and the price
range, whose two thumbs are dragged on a panel drawn 2.48 times its size.
Shown at double speed.

| Checkout test A | A price range narrows the catalog |
|---|---|
| <img src="docs/media/quest-checkout.gif" width="300" alt="Checkout test A on the Meta Spatial Simulator: the store as a panel in a room, from the catalog to order MS-000001 placed"> | <img src="docs/media/quest-price-range.gif" width="300" alt="The price range on the Meta Spatial Simulator: the two thumbs dragged to $0 to $57, $0 to $20, $0 to $15 and $5 to $15"> |
| [Full run, MP4](docs/media/quest-checkout.mp4) | [Full run, MP4](docs/media/quest-price-range.mp4) |

| Catalog | Product | Cart | Placed |
|---|---|---|---|
| <img src="docs/media/quest-catalog.png" width="180" alt="Quest: the catalog as a panel"> | <img src="docs/media/quest-product.png" width="180" alt="Quest: Logo Tee, $24.00"> | <img src="docs/media/quest-cart.png" width="180" alt="Quest: cart with WELCOME10 applied, $57.60 before shipping and tax"> | <img src="docs/media/quest-placed.png" width="180" alt="Quest: order MS-000001 placed, $69.23"> |

**In a car**, the Android app unchanged on the Android Automotive 15
emulator, between the car's own bars: checkout test **A** again, and the
price range. The screen is 1024×768 and the bars take 172 pixels of it, so
the tests scroll to what the short screen hides. Shown at double speed.

| Checkout test A | A price range narrows the catalog |
|---|---|
| <img src="docs/media/car-checkout.gif" width="480" alt="Checkout test A on the Android Automotive 15 emulator, between the car's bars and climate controls, from the catalog to order MS-000001 placed"> | <img src="docs/media/car-price-range.gif" width="480" alt="The price range on the Android Automotive 15 emulator: the two thumbs dragged to $0 to $15 and $6 to $15, the catalog down to 3 items"> |
| [Full run, MP4](docs/media/car-checkout.mp4) | [Full run, MP4](docs/media/car-price-range.mp4) |

| Catalog | Product | Cart | Review | Placed |
|---|---|---|---|---|
| <img src="docs/media/car-catalog.png" width="170" alt="Car: the catalog between the car's bars"> | <img src="docs/media/car-product.png" width="170" alt="Car: Logo Tee, $24.00, size M chosen"> | <img src="docs/media/car-cart.png" width="170" alt="Car: the cart with WELCOME10 applied"> | <img src="docs/media/car-review.png" width="170" alt="Car: review, total $69.23"> | <img src="docs/media/car-placed.png" width="170" alt="Car: order MS-000001 placed, $69.23"> |

The product photographs were generated with an open model; how, and every
prompt, is in [docs/product-images.md](docs/product-images.md).

Recorded on an Android 15 emulator, an iPhone 17 Pro simulator (iOS 26.5)
and an Android TV emulator (Android 14, 1080p), with Mobium at `74ce9e9`. The Quest runs
were recorded on the Meta Spatial Simulator 207.0.0.83.331 with Mobium at
`c5f0c6f`, and the car's on the Android Automotive 15 emulator with Mobium at
`9ee7daf`.

## Contents

- [See it run](#see-it-run)
- [Why it exists](#why-it-exists)
- [What is in it](#what-is-in-it)
- [Install a release](#install-a-release)
- [Build and install](#build-and-install)
- [On a TV](#on-a-tv)
- [On an Apple TV](#on-an-apple-tv)
- [On a Meta Quest](#on-a-meta-quest)
- [In a car](#in-a-car)
- [Run the tests](#run-the-tests)
- [The bug switch](#the-bug-switch)
- [Results](#results)
- [License](#license)

## Why it exists

Mobium drives mobile apps for AI agents and people. Its own app under test,
[MobiumApp](https://github.com/mobiumdev/mobium-app), is React Native, and
its demo is Flutter. SwiftUI and Jetpack Compose had been met only in other
people's apps, where nothing can be changed or switched on. Morpho Market is
a native pair of our own, so both toolkits have a positive control.

A checkout is what tests most often cover in the field, and it puts most of
what a tool has to handle on one path: lazy lists, menus, pickers, steppers,
sheets, alerts, the keyboard over a form, disabled buttons, a slow step, a
password-like field, and arithmetic a test must check.

Building it found five defects in Mobium, all fixed: mobiumdev/mobium #213
to #217, the last reproduced and confirmed in #218.

## What is in it

| Path | What it is |
|---|---|
| [SPEC.md](SPEC.md) | The spec: catalog, pricing rules with worked examples, screens, ids, and the bug switch |
| `spec/` | The pricing rules as a reference (`pricing.py`), the catalog, and the shared pricing cases |
| `android/` | Four Gradle modules: `shared`, the store's logic (catalog, pricing, checkout, the bug switch), whose unit tests run the shared cases; `ui`, the screens and product photographs; `app`, the phone app (`dev.mobium.shop`); and `tv`, the TV app (`dev.mobium.shop.tv`) |
| `ios/` | The SwiftUI app (`dev.mobium.shop`), an XcodeGen project, with unit tests over the same cases |
| `tests/` | One Mobium test suite for both phone platforms (`shop.test.json`, 15 tests; `checkout.test.json`, 12 tests), the configs, and the bug matrix (`matrix.sh`, `score.py`) |
| `tests-tv/` | The TV's test, driven with the remote (`tv.test.json`), and its config. A folder of its own: `mobium test` reads every test file under the folder it is given |
| `evidence/` | The bug matrix's results on both platforms; see [evidence/README.md](evidence/README.md) |

Both apps use the same accessibility ids, the same text and the same prices,
so one test file drives both. No third-party dependencies in either app:
Jetpack and Apple frameworks only. Money is integer cents everywhere.

## Install a release

Each tag `v*` publishes the four builds, made by
`.github/workflows/release.yml`, under names that stay the same from release
to release: `MorphoMarket-android.apk` (phone), `MorphoMarket-android-tv.apk`
(Android TV and Fire TV), `MorphoMarket-ios-simulator.zip` and
`MorphoMarket-tvos-simulator.zip`, with `SHA256SUMS`.

```sh
gh release download -R mobiumdev/morpho-market -p MorphoMarket-android.apk
adb install -r MorphoMarket-android.apk

gh release download -R mobiumdev/morpho-market -p MorphoMarket-ios-simulator.zip
unzip MorphoMarket-ios-simulator.zip && xcrun simctl install <udid> "Morpho Market.app"
```

The APKs are signed with the build machine's debug key, so uninstall one you
built yourself before installing a release over it. The iOS and tvOS builds
run on a simulator only; for an iPhone, build it as below.

## Build and install

**The pricing reference** (Python 3):

```sh
python3 spec/pricing.py     # checks the spec's worked examples against the rules
```

**Android** (JDK 17 or later, the Android SDK, an emulator or phone):

```sh
cd android
./gradlew :shared:testDebugUnitTest :app:assembleRelease
adb install -r app/build/outputs/apk/release/app-release.apk
```

The release build is signed with the debug key: an app under test, installed
by hand, never published.

**iOS** (Xcode 26 and [XcodeGen](https://github.com/yonaskolb/XcodeGen), an
iOS simulator):

```sh
cd ios
xcodegen generate
xcodebuild test -project MorphoMarket.xcodeproj -scheme MorphoMarket \
  -destination 'platform=iOS Simulator,id=<udid>'
xcodebuild -project MorphoMarket.xcodeproj -scheme MorphoMarket -configuration Release \
  -sdk iphonesimulator -destination id=<udid> -derivedDataPath build build
xcrun simctl install <udid> "build/Build/Products/Release-iphonesimulator/Morpho Market.app"
```

For an iPhone, set `DEVELOPMENT_TEAM` in `ios/project.yml` to your team id
before `xcodegen generate`.

**A TV** (the same toolchain as Android; a Fire TV, an Android TV, or Google's
Android TV emulator image, `system-images;android-34;android-tv;arm64-v8a`):

```sh
cd android
./gradlew :tv:assembleRelease
adb install -r tv/build/outputs/apk/release/tv-release.apk
```

On a Fire TV, open Settings > Device & Software (My Fire TV on older Fire
OS) > About and select the device's name seven times; then turn on ADB
Debugging under Developer Options, and `adb connect <tv-address>:5555` before
installing. The app runs on Android 7.1 and later,
which is Fire OS 6, 7 and 8. On the Android TV emulator it is listed under
Installed Apps with its banner. It has not yet been run on a real Fire TV.

**An Apple TV** (the iOS toolchain, with the tvOS simulator platform:
`xcodebuild -downloadPlatform tvOS`):

```sh
cd ios
xcodegen generate
xcodebuild -project MorphoMarket.xcodeproj -scheme MorphoMarketTV -configuration Release \
  -destination 'generic/platform=tvOS Simulator' -derivedDataPath build build
xcrun simctl install <apple-tv-udid> "build/Build/Products/Release-appletvsimulator/Morpho Market.app"
```

The app id is the Fire TV app's, `dev.mobium.shop.tv`, and it runs on tvOS
17 and later. It has been run on the Apple TV 4K simulator, tvOS 26.5, and
not yet on a real Apple TV.

## On a TV

The TV app is the same store: the same catalog, prices, codes, bug switch and
screens, from the same `shared` and `ui` modules, so a price or a bug cannot
differ between the phone and the TV. What changes is what a remote needs:

- **Focus is the cursor.** Every control shows clearly which one has it, and
  the D-pad moves it. Back on the remote is the phone's back arrow.
- **A 1080p layout:** the catalog in five columns, a product's photograph
  beside its details, and forms centered at a readable width.
- **Back from a product returns focus to its card**, not to the search field
  at the top.
- **A text field opens on select.** Focus passes over a field without
  opening the keyboard, and select opens it. A field that opened its keyboard
  the moment focus arrived took every key after it, and the remote could not
  leave.
- **Done moves to the next field** in a form, instead of sending focus back
  to the top of the screen.
- **"Added to cart" stays while its View cart has focus.** It is gone after
  four seconds on a phone; a remote took longer than that to reach it.

The phone app shares those screens and behaves exactly as before: each change
applies only where a remote drives the app.

## On an Apple TV

The Apple TV app is the iPhone app's model and screens, compiled for tvOS
with a TV's layout: the same catalog, prices, codes and bug switch, from the
same Swift files, and the Fire TV app's bar across the top, its ids and its
app id. The remote's Menu button is Back, and coming back from a product
gives its card focus again, as tvOS does. What tvOS needed:

- **Every control is a button.** tvOS gives focus only to what can take it,
  so a card, a shipping option and an order are buttons on the TV.
- **The categories come first** on the catalog, so focus starts on them and
  the first press down reaches the first product.
- **A choice opens a sheet.** A menu's items carry no ids on tvOS, so the
  state and the sort order are buttons in a sheet there, focus on the first.
- **The email field asks for plain text.** tvOS answers an email keyboard
  with the email addresses the TV has been given before, so what select
  opens would depend on the TV's history.

| Catalog | Product | Cart | Review | Placed |
|---|---|---|---|---|
| <img src="docs/media/appletv-catalog.png" width="170" alt="Apple TV catalog in five columns, focus on the Logo Tee"> | <img src="docs/media/appletv-product.png" width="170" alt="Apple TV product page: the photograph beside size M chosen and quantity 2"> | <img src="docs/media/appletv-cart.png" width="170" alt="Apple TV cart with WELCOME10 applied"> | <img src="docs/media/appletv-review.png" width="170" alt="Apple TV review: total $69.23, focus on Place order"> | <img src="docs/media/appletv-placed.png" width="170" alt="Apple TV: order MS-000001 placed, $69.23"> |

Its test, `tests-appletv/appletv.test.json`, is the Fire TV test's checkout
with the presses tvOS's focus engine takes: on a product page focus starts
on the first size, so M is right, right, where the Fire TV goes down, left.
Every assertion is the Fire TV test's, and the size chosen is read as
selected, which is what SwiftUI says it is. tvOS types into a keyboard
screen of its own: select opens it for the field with focus, `fill` types
there, and hiding it keeps the text.

## On a Meta Quest

There is no Quest build: the Android app runs unchanged on Horizon OS, where
it is a panel among others, 500×800 pixels drawn 2.48 times that size.
Mobium drives it there with the shared suite and `tests/quest.config.json`,
whose one project is the device `MOBIUM_QUEST_DEVICE` names:

```sh
MOBIUM_QUEST_DEVICE=emulator-5554 mobium test --config tests/quest.config.json
```

Two things the panel needed, both in Mobium rather than the app:

- **Every app is open at once.** The catalog's implicit scroll first went to
  the browser's page behind the store, and 1 test in 26 passed. Mobium now
  asks only the app in front (its CHALLENGES 367).
- **A drag goes further than the finger.** Compose moved the price range's
  thumbs about 2.4 times as far, so a fill read $0 for 0.25. Mobium's fill
  now learns how far a drag carries a thumb from its own drags and lands, or
  refuses one that did not (CHALLENGES 368).

One test changed for the panel: "out of stock" scrolls to Add to Cart, which
sits below the fold on a panel (#5). It has been run on the simulator only,
not a real headset.

## On a Mac

The Mac app is the iPhone app's model and screens, compiled for macOS
(`ios/MorphoMarketMac/`), in a window with a sidebar, a Store menu and its
shortcuts. The ids and the app id, `dev.mobium.shop`, are the iPhone's, so
the shared tests drive it.

| | |
| --- | --- |
| <img src="docs/media/mac-catalog.png" width="400" alt="The store on a Mac: a sidebar with Shop, Cart and Orders, and the catalog in four columns"> | <img src="docs/media/mac-product.png" width="400" alt="The Logo Tee on a Mac: the photograph beside its sizes, quantity and Add to cart"> |

Build it with Xcode and XcodeGen, from `ios/`:

```sh
xcodegen generate
xcodebuild -project MorphoMarket.xcodeproj -scheme MorphoMarketMac -configuration Release \
  -destination 'generic/platform=macOS' -derivedDataPath build build
```

Then open `build/Build/Products/Release/Morpho Market.app` and run the shared
tests on the same Mac. Mobium uses its real pointer and keyboard, so leave
them alone until the tests end. Releases up to 0.2.0rc2 drive only a Mac that
is a virtual machine; Mobium's main branch drives the Mac it runs on:

```sh
tests/mac.sh
```

It leaves out the steps that put a phone's on-screen keyboard away. 25 of
the 27 tests pass on macOS 26.6.2 in a virtual machine, with Mobium
0.2.0rc2. The other two ask for what Mobium does not do on a Mac: switching
dark mode, and setting a two-thumb slider. With `tax-before-discount` and
`stale-badge` switched on, three more tests fail, as they should.

## On Windows

The Windows app is a separate one (`windows/`, C# and WPF), with the same
catalog, pricing rules and ids, in a window with a sidebar, a Store menu and
its shortcuts.

| | |
| --- | --- |
| <img src="docs/media/windows-catalog.png" width="400" alt="The store on Windows: a sidebar with Shop, Cart and Orders, and the catalog in four columns"> | <img src="docs/media/windows-product.png" width="400" alt="The Logo Tee on Windows: the photograph beside its sizes, quantity and Add to cart"> |

Build it on Windows with the .NET 10 SDK, from `windows/`, check its pricing
against the spec, and start it once, which registers its name and its
`mobiumshop://` links for your account:

```bat
dotnet build -c Release
bin\Release\net10.0-windows\MorphoMarket.exe --check ..\spec\pricing-cases.json | more
start bin\Release\net10.0-windows\MorphoMarket.exe
```

Then, on the same PC, signed in and unlocked, with its mouse and keyboard
left alone until the tests end:

```bat
python tests\windows.py
```

25 of the 27 shared tests pass on Windows 11 on ARM, in a virtual machine,
with Mobium built from its main branch: no release drives Windows yet. The other two ask for what
it does not do there: switching dark mode, and setting a two-thumb slider.
With `tax-before-discount` and `stale-badge` switched on, three more tests
fail, as they should.

## In a car

There is no car build either: the Android app runs unchanged on Android
Automotive, between the system bars, as the driver, user 10. Mobium drives
it there with the shared suite and `tests/car.config.json`, whose one
project is the device `MOBIUM_CAR_DEVICE` names:

```sh
MOBIUM_CAR_DEVICE=emulator-5554 mobium test --config tests/car.config.json
```

What the car needed was in Mobium, which reads the bars, the app and the
keyboard as windows of their own and acts for the driver (its CHALLENGES
393 to 408), and in the tests: 11 of 26 failed at first, waiting on what
the short screen hid, since `wait_for` does not scroll. Each such wait now
scrolls to its element first, the gift card is reached through its
category, and the sort test waits on the first row's cards with no scroll,
so a wrong order still fails (#13). It has been run on the emulator only,
not a car.

## Run the tests

Install [Mobium](https://github.com/mobiumdev/mobium) (`go install
github.com/mobiumdev/mobium/cmd/mobium@latest`), then from the repository
root:

```sh
mobium test --config tests/mobium.config.json                            # Android, emulator-5554
MOBIUM_IOS_DEVICE=<udid> mobium test --config tests/ios.config.json      # iOS simulator
MOBIUM_TV_DEVICE=<serial> mobium test --config tests-tv/tv.config.json   # a TV, by its adb serial
MOBIUM_APPLETV_DEVICE=<udid> mobium test --config tests-appletv/appletv.config.json   # an Apple TV simulator
```

The Apple TV's test needs Mobium `9337299` or later
(mobiumdev/mobium#227, #228 and #229): typing through tvOS's keyboard
screen, a dialog rule answered with the remote, and the `selected`
condition.

Edit `tests/mobium.config.json` to name another Android device. The TV's
test is the phone suite's checkout test A, driven as a person on a sofa
would: every move is a D-pad press, every choice a select, and after each
press the test checks where focus went. Text is filled once a field is open,
as a TV's keyboard would type it.

## The bug switch

Eighteen deliberate bugs, each a plausible mistake in a checkout: a code
applied twice, tax taken before the discount, a declined card that places an
order, a price sort that compares text, a checkout forgotten when the phone
turns, and more. [SPEC.md](SPEC.md) lists
them all, with what each breaks. They are switched by a deep link:

```sh
mobium open "mobiumshop://bugs?on=sort-as-text"   # one bug on
mobium open "mobiumshop://bugs?off=all"           # every bug off
```

**The bug matrix** runs the suite with no bug on, then with each bug on
alone, and scores which tests catch each one. With no bug on, every test
must pass, or no other row means anything.

```sh
sh tests/matrix.sh out/android && python3 tests/score.py out/android
CONFIG=tests/ios.config.json DEVICE=<udid> MOBIUM_IOS_DEVICE=<udid> sh tests/matrix.sh out/ios
python3 tests/score.py out/ios
```

`MOBIUM` names a `mobium` binary other than the one on `PATH`.

## Results

On an Android 15 emulator and an iPhone 17 Pro simulator (iOS 26.5):

| | Android | iOS |
|---|---|---|
| The suite, no bug on | 26 of 26 | 26 of 26 |
| Bugs caught | **17 of 17** | **17 of 17** |

The suite ran on 2026-10-26 with Mobium at `c5f0c6f`, both apps built from
`main` (7 min 40 s on Android, 10 min 31 s on iOS). The bug matrix ran on the
25 tests the suite had before the price range (#4), with Mobium at `2e37123`,
the seventeenth bug at `bfcb09f`; a test added can only catch more. The same
tests catch each bug on both platforms. `slow-catalog`, a catalog that
appears after 8 seconds, fails every test on both. The seventeenth,
`stale-code-message`, was added on 2026-10-17.

The eighteenth, `config-reset`, was added on 2026-11-30, after the Android
app was found doing it unasked: rotating the phone or switching dark mode
mid-checkout went back to the catalog and lost the typed address, since the
activity Android recreates held the checkout. The app now keeps it, and the
bug puts the old behavior back. On the Android 17 emulator and the iOS 27
simulator, with Mobium at `9e1f7e2`, the new test, "the address survives a
change to dark mode", passed with no bug on and failed with `config-reset`
on, and the suite passed 27 of 27 with no bug on. iOS supports portrait
only, so there the bug answers dark mode alone.

**On a TV**, the one test (Android TV emulator, Android 14): with no bug on
it passes, and it catches 3 of the 16 bugs it was run against
(`slow-catalog`, `stale-badge`, `tax-before-discount`), exactly the bugs
the phone's checkout test A catches on its own. The other bugs are caught on the phones by tests the TV does not
have yet. The JUnit results and scores are in [evidence/](evidence/README.md).

**On a Meta Quest** (Meta Spatial Simulator, Horizon OS build 207), the
shared suite with no bug on: **26 of 26**, with Mobium at `c5f0c6f` (25 of 26
before its CHALLENGES 368). The bug matrix has not been run there.

**In a car** (Android Automotive 15 emulator), the shared suite with no bug
on: **26 of 26**, with Mobium at `9ee7daf`, as on the Pixel 7 AVD and the
iPhone 17 Pro simulator. The whole bug matrix has not been run there; the
six tests #13 changed that a bug is aimed at each fail with it on and pass
with it off (`sort-as-text`, `xxl-no-surcharge`, `out-of-stock-addable`,
`free-shipping-over`, `tax-before-discount`,
`free-shipping-before-discount`).

## License

Apache License 2.0; see [LICENSE](LICENSE) and [NOTICE](NOTICE).

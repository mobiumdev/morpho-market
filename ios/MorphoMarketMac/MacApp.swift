import SwiftUI

// The store on a Mac: the phone app's model and screens, in a window with a
// sidebar, and the menus and shortcuts a Mac app has. The ids are the same.

@main
struct MorphoMarketMacApp: App {
    @State private var shop = Shop()
    @State private var router = Router()
    @State private var checkout = CheckoutState()
    @State private var linkError: String?

    var body: some Scene {
        // One window: a link goes to it instead of opening another.
        Window("Morpho Market", id: "store") {
            MacRoot()
                .environment(shop)
                .environment(router)
                .environment(checkout)
                .environment(\.shopLayout, ShopLayout(catalogColumns: 4, catalogImageHeight: 110, wideProduct: true, wideImageSize: 320))
                .frame(minWidth: 820, minHeight: 560)
                .onOpenURL { url in
                    if let refused = followLink(url, shop: shop, router: router, checkout: checkout) { linkError = refused }
                }
                .alert("Link refused", isPresented: Binding(get: { linkError != nil }, set: { if !$0 { linkError = nil } })) {
                    Button("OK") { linkError = nil }.accessibilityIdentifier("linkErrorOk")
                } message: {
                    Text(linkError ?? "")
                }
        }
        .defaultSize(width: 940, height: 660)
        .commands {
            CommandMenu("Store") {
                Button("Shop") { router.go(.shop) }.keyboardShortcut("1")
                Button("Cart") { router.go(.cart) }.keyboardShortcut("2")
                // Not "Orders": the sidebar's button has that name, and a
                // label should find one thing.
                Button("Purchase History") { router.go(.orders) }.keyboardShortcut("3")
                Divider()
                Button("Back") { router.pop() }.keyboardShortcut("[").disabled(router.current.isEmpty)
                Divider()
                // For a person: the phone opens it with a long press on the store's name.
                Button("Bugs") { router.push(.bugs) }.disabled(router.current.last == .bugs)
            }
        }
    }
}

struct MacRoot: View {
    @Environment(Shop.self) private var shop
    @Environment(Router.self) private var router
    @Environment(CheckoutState.self) private var checkout
    @Environment(\.colorScheme) private var colorScheme

    var body: some View {
        let top = router.current.last
        // The catalog and a product use the width; a form reads better narrow.
        let wide: Bool = {
            switch top {
            case nil: router.tab == .shop
            case .product: true
            default: false
            }
        }()
        HStack(spacing: 0) {
            Sidebar()
            Divider()
            VStack(spacing: 0) {
                HStack(spacing: 12) {
                    if top != nil {
                        Button { router.pop() } label: { Label("Back", systemImage: "chevron.left") }
                            .accessibilityIdentifier("backBtn")
                    }
                    Text(screenTitle(top, tab: router.tab)).font(.title2.weight(.semibold))
                        .accessibilityIdentifier("screenTitle")
                    Spacer()
                }
                .padding(.horizontal).padding(.vertical, 10)
                NavigationStack(path: Binding(get: { router.current }, set: { router.current = $0 })) {
                    Group {
                        switch router.tab {
                        case .shop: CatalogView()
                        case .cart: CartView()
                        case .orders: OrdersView()
                        }
                    }
                    .destinations()
                }
                .id(router.tab)
                .frame(maxWidth: wide ? .infinity : 620)
                .frame(maxWidth: .infinity, maxHeight: .infinity)
            }
        }
        .tint(morpho)
        .onChange(of: router.current) { old, new in
            // Back from payment: the lost-delivery bug forgets the delivery chosen.
            if old.last == .payment && new.count < old.count && shop.bug("lost-delivery") { checkout.method = .standard }
        }
        // The config-reset bug, as on the phone: a theme change starts over.
        .onChange(of: colorScheme) {
            guard shop.bug("config-reset") else { return }
            router.shop = []
            router.cart = []
            router.orders = []
            router.tab = .shop
            checkout.clear()
        }
    }
}

/// The phone's three tabs, down the side.
private struct Sidebar: View {
    @Environment(Shop.self) private var shop
    @Environment(Router.self) private var router

    private func icon(_ t: Tab) -> String {
        switch t { case .shop: "sparkles"; case .cart: "cart"; case .orders: "list.bullet" }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 4) {
            MobiumMark().frame(width: 44, height: 44).padding(.bottom, 12)
            ForEach(Tab.allCases, id: \.self) { t in
                Button { router.go(t) } label: {
                    HStack {
                        Label(t.label, systemImage: icon(t))
                        Spacer()
                        if t == .cart && shop.badge > 0 { Text("\(shop.badge)").font(.caption.weight(.bold)) }
                    }
                    .padding(.horizontal, 10).padding(.vertical, 7)
                    .contentShape(Rectangle())
                    .background(RoundedRectangle(cornerRadius: 7).fill(router.tab == t ? morpho.opacity(0.18) : .clear))
                }
                .buttonStyle(.plain)
                // Every tab is named in its label, as on the phone, so `label=Orders` finds it.
                .accessibilityLabel(t == .cart ? "Cart, \(shop.badge) item\(shop.badge == 1 ? "" : "s")" : t.label)
                .accessibilityAddTraits(router.tab == t ? .isSelected : [])
                .accessibilityIdentifier("tab_\(t.rawValue)")
            }
            Spacer()
        }
        .padding(12)
        .frame(width: 170)
        .background(.quaternary.opacity(0.5))
    }
}

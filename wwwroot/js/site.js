// StoreApp Global Storefront Engine: Theme, AJAX Cart, Mini-Cart Drawer, Wishlist, Live Search, Toasts

(function () {
    const WISHLIST_KEY = 'storeapp_wishlist_ids';
    const THEME_KEY = 'storeapp_theme';

    function getCsrfToken() {
        const el = document.querySelector('#sa-global-csrf input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    function formatTry(value) {
        return Number(value || 0).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + ' ₺';
    }

    // 1. Toast Notification System
    window.saToast = function (message, type = 'success') {
        const container = document.getElementById('saToastContainer');
        if (!container || !message) return;
        const toast = document.createElement('div');
        toast.className = `sa-toast ${type}`;
        const icon = type === 'error' ? 'bi-exclamation-triangle-fill text-danger' : 'bi-check-circle-fill text-success';
        toast.innerHTML = `<i class="bi ${icon} fs-5"></i><div class="small fw-medium flex-grow-1"></div>`;
        toast.querySelector('.flex-grow-1').textContent = message;
        container.appendChild(toast);
        setTimeout(() => {
            toast.style.opacity = '0';
            toast.style.transform = 'translateY(10px)';
            toast.style.transition = 'all 0.25s ease';
            setTimeout(() => toast.remove(), 260);
        }, 3200);
    };

    // 2. Dark / Light Theme Toggle
    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
        localStorage.setItem(THEME_KEY, theme);
        const icon = document.getElementById('saThemeIcon');
        if (icon) {
            icon.className = theme === 'dark' ? 'bi bi-sun-fill' : 'bi bi-moon-stars-fill';
        }
    }

    const toggleThemeBtn = document.getElementById('saThemeToggle');
    if (toggleThemeBtn) {
        const current = document.documentElement.getAttribute('data-theme') || 'light';
        applyTheme(current);
        toggleThemeBtn.addEventListener('click', () => {
            const next = document.documentElement.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
            applyTheme(next);
        });
    }

    // 3. Wishlist (LocalStorage)
    window.saWishlist = {
        getIds() {
            try {
                const raw = localStorage.getItem(WISHLIST_KEY);
                const arr = raw ? JSON.parse(raw) : [];
                return Array.isArray(arr) ? arr.map(Number).filter(n => n > 0) : [];
            } catch {
                return [];
            }
        },
        saveIds(ids) {
            const unique = [...new Set(ids.map(Number).filter(n => n > 0))];
            localStorage.setItem(WISHLIST_KEY, JSON.stringify(unique));
            this.syncUI();
            return unique;
        },
        toggle(productId) {
            const id = Number(productId);
            let ids = this.getIds();
            let added = false;
            if (ids.includes(id)) {
                ids = ids.filter(x => x !== id);
                window.saToast('Ürün favorilerden çıkarıldı.', 'info');
            } else {
                ids.push(id);
                added = true;
                window.saToast('Ürün favorilere eklendi!', 'success');
            }
            this.saveIds(ids);
            return added;
        },
        syncUI() {
            const ids = this.getIds();
            const badge = document.getElementById('saWishlistBadge');
            if (badge) {
                badge.textContent = ids.length;
                badge.style.display = ids.length > 0 ? 'inline-flex' : 'none';
            }
            document.querySelectorAll('.js-wishlist-toggle').forEach(btn => {
                const pid = Number(btn.getAttribute('data-product-id'));
                const active = ids.includes(pid);
                btn.classList.toggle('is-active', active);
                const icon = btn.querySelector('i');
                if (icon) {
                    icon.className = active ? 'bi bi-heart-fill' : 'bi bi-heart';
                }
            });
        }
    };

    document.addEventListener('click', (e) => {
        const btn = e.target.closest('.js-wishlist-toggle');
        if (!btn) return;
        e.preventDefault();
        window.saWishlist.toggle(btn.getAttribute('data-product-id'));
    });
    window.saWishlist.syncUI();

    // 4. AJAX Cart & Slide-over Mini Cart Drawer
    function updateCartBadge(count) {
        const badge = document.getElementById('saCartBadge');
        if (!badge) return;
        badge.textContent = count;
        badge.style.display = count > 0 ? 'inline-flex' : 'none';
    }

    function renderMiniCart(cart) {
        const body = document.getElementById('saMiniCartBody');
        const footer = document.getElementById('saMiniCartFooter');
        if (!body || !footer) return;

        updateCartBadge(cart.totalItemCount || 0);

        if (!cart.items || cart.items.length === 0) {
            body.innerHTML = `
                <div class="text-center py-5">
                    <div class="display-4 text-muted mb-3"><i class="bi bi-bag-x"></i></div>
                    <h6 class="fw-bold mb-1">Sepetiniz şu an boş</h6>
                    <p class="small text-muted mb-4">Favori sneaker modellerinizi keşfedip hemen ekleyin.</p>
                    <a href="/Products" class="btn btn-primary rounded-pill px-4">Ürünleri Keşfet</a>
                </div>`;
            footer.innerHTML = '';
            return;
        }

        const freeMsg = cart.amountToFreeShipping > 0
            ? `Ücretsiz kargo için <strong>${formatTry(cart.amountToFreeShipping)}</strong> daha ekleyin`
            : `<i class="bi bi-truck text-success me-1"></i><strong>Ücretsiz Kargo</strong> kazandınız!`;

        let html = `
            <div class="p-3 rounded-3 mb-3" style="background: var(--sa-surface-alt);">
                <div class="small mb-2">${freeMsg}</div>
                <div class="progress" style="height: 6px;">
                    <div class="progress-bar bg-primary" style="width: ${cart.freeShippingProgressPercent}%"></div>
                </div>
            </div>
            <div class="d-flex flex-column gap-3">`;

        cart.items.forEach(item => {
            const img = item.imageUrl || '/ProductImages/nike_air_force_image.jpg';
            html += `
                <div class="d-flex gap-3 align-items-center pb-3 border-bottom">
                    <img src="${img}" alt="" style="width:68px;height:68px;object-fit:cover;border-radius:0.75rem;background:#f1f5f9;">
                    <div class="flex-grow-1 min-w-0">
                        <a href="/Products/Details/${item.productId}" class="fw-semibold small d-block text-truncate text-reset">${escapeHtml(item.productName)}</a>
                        <div class="text-primary fw-bold small mt-1">${formatTry(item.unitPrice)}</div>
                        <div class="d-flex align-items-center gap-2 mt-2">
                            <button type="button" class="btn btn-sm btn-outline-secondary py-0 px-2 js-mini-qty" data-id="${item.productId}" data-qty="${item.quantity - 1}">-</button>
                            <span class="small fw-semibold">${item.quantity}</span>
                            <button type="button" class="btn btn-sm btn-outline-secondary py-0 px-2 js-mini-qty" data-id="${item.productId}" data-qty="${item.quantity + 1}" ${item.quantity >= item.availableStock ? 'disabled' : ''}>+</button>
                            <button type="button" class="btn btn-sm btn-link text-danger ms-auto p-0 js-mini-remove" data-id="${item.productId}" title="Kaldır"><i class="bi bi-trash"></i></button>
                        </div>
                    </div>
                </div>`;
        });
        html += '</div>';
        body.innerHTML = html;

        footer.innerHTML = `
            <div class="d-flex justify-content-between small text-muted mb-1">
                <span>Ara Toplam</span><span>${formatTry(cart.subTotal)}</span>
            </div>
            ${cart.discountAmount > 0 ? `<div class="d-flex justify-content-between small text-success mb-1"><span>İndirim (${escapeHtml(cart.couponCode)})</span><span>-${formatTry(cart.discountAmount)}</span></div>` : ''}
            <div class="d-flex justify-content-between small text-muted mb-2">
                <span>Kargo</span><span>${cart.shippingCost === 0 ? '<span class="text-success fw-semibold">Ücretsiz</span>' : formatTry(cart.shippingCost)}</span>
            </div>
            <div class="d-flex justify-content-between fw-bold fs-6 mb-3 pt-2 border-top">
                <span>Toplam</span><span>${formatTry(cart.totalAmount)}</span>
            </div>
            <div class="d-grid gap-2">
                <a href="/Checkout" class="btn btn-primary rounded-pill fw-semibold py-2">Siparişi Tamamla <i class="bi bi-arrow-right ms-1"></i></a>
                <a href="/Cart" class="btn btn-outline-secondary rounded-pill btn-sm py-2">Sepete Git</a>
            </div>`;
    }

    function escapeHtml(str) {
        const div = document.createElement('div');
        div.textContent = str || '';
        return div.innerHTML;
    }

    async function refreshMiniCart() {
        try {
            const res = await fetch('/Cart/SummaryJson');
            if (!res.ok) return;
            const cart = await res.json();
            renderMiniCart(cart);
        } catch { }
    }

    async function postCartAction(url, data) {
        const formData = new FormData();
        formData.append('__RequestVerificationToken', getCsrfToken());
        Object.keys(data).forEach(k => formData.append(k, data[k]));
        const res = await fetch(url, { method: 'POST', body: formData });
        if (!res.ok) throw new Error('İstek başarısız');
        return await res.json();
    }

    document.addEventListener('click', async (e) => {
        const addBtn = e.target.closest('.js-add-to-cart');
        if (addBtn) {
            e.preventDefault();
            const productId = addBtn.getAttribute('data-product-id');
            const qtyInputId = addBtn.getAttribute('data-qty-input');
            const qty = qtyInputId ? Number(document.getElementById(qtyInputId)?.value || 1) : Number(addBtn.getAttribute('data-qty') || 1);
            const originalHtml = addBtn.innerHTML;
            addBtn.disabled = true;
            addBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span>Ekleniyor';
            try {
                const json = await postCartAction('/Cart/AddAjax', { productId, quantity: qty });
                renderMiniCart(json.cart);
                window.saToast(json.message, json.success ? 'success' : 'error');
                if (json.success) {
                    const drawerEl = document.getElementById('saMiniCartDrawer');
                    if (drawerEl && window.bootstrap) {
                        bootstrap.Offcanvas.getOrCreateInstance(drawerEl).show();
                    }
                }
            } catch {
                window.saToast('Sepete eklenirken bir hata oluştu.', 'error');
            } finally {
                addBtn.disabled = false;
                addBtn.innerHTML = originalHtml;
            }
            return;
        }

        const qtyBtn = e.target.closest('.js-mini-qty');
        if (qtyBtn) {
            e.preventDefault();
            try {
                const json = await postCartAction('/Cart/UpdateAjax', {
                    productId: qtyBtn.getAttribute('data-id'),
                    quantity: qtyBtn.getAttribute('data-qty')
                });
                renderMiniCart(json.cart);
                if (window.location.pathname.toLowerCase().startsWith('/cart')) {
                    window.location.reload();
                }
            } catch { }
            return;
        }

        const remBtn = e.target.closest('.js-mini-remove');
        if (remBtn) {
            e.preventDefault();
            try {
                const json = await postCartAction('/Cart/RemoveAjax', {
                    productId: remBtn.getAttribute('data-id')
                });
                renderMiniCart(json.cart);
                window.saToast(json.message, 'info');
                if (window.location.pathname.toLowerCase().startsWith('/cart')) {
                    window.location.reload();
                }
            } catch { }
            return;
        }

        const copyBtn = e.target.closest('.js-copy-coupon');
        if (copyBtn) {
            const code = copyBtn.getAttribute('data-code');
            if (code && navigator.clipboard) {
                navigator.clipboard.writeText(code).catch(() => { });
            }
            window.saToast(`'${code}' kupon kodu kopyalandı!`, 'success');
        }
    });

    const miniCartDrawer = document.getElementById('saMiniCartDrawer');
    if (miniCartDrawer) {
        miniCartDrawer.addEventListener('show.bs.offcanvas', refreshMiniCart);
    }

    // 5. Live Instant Search Autocomplete
    const searchInput = document.getElementById('saLiveSearchInput');
    const searchResults = document.getElementById('saLiveSearchResults');
    if (searchInput && searchResults) {
        let timer = null;
        searchInput.addEventListener('input', () => {
            clearTimeout(timer);
            const q = searchInput.value.trim();
            if (q.length < 2) {
                searchResults.classList.remove('show');
                searchResults.innerHTML = '';
                return;
            }
            timer = setTimeout(async () => {
                try {
                    const res = await fetch(`/Products/LiveSearch?q=${encodeURIComponent(q)}`);
                    const items = await res.json();
                    if (!items || items.length === 0) {
                        searchResults.innerHTML = `<div class="p-3 small text-muted text-center">Sonuç bulunamadı.</div>`;
                    } else {
                        searchResults.innerHTML = items.map(p => `
                            <a href="/Products/Details/${p.id}" class="sa-search-item">
                                <img src="${p.imageUrl}" alt="">
                                <div class="flex-grow-1 min-w-0">
                                    <div class="fw-semibold small text-truncate">${escapeHtml(p.name)}</div>
                                    <div class="text-muted" style="font-size:0.75rem;">${escapeHtml(p.brand)} ${p.category ? '• ' + escapeHtml(p.category) : ''}</div>
                                </div>
                                <div class="fw-bold small text-primary text-nowrap">${formatTry(p.price)}</div>
                            </a>`).join('') +
                            `<a href="/Products?search=${encodeURIComponent(q)}" class="d-block text-center py-2 small fw-semibold text-primary" style="background:var(--sa-surface-alt);">Tüm sonuçları gör <i class="bi bi-arrow-right"></i></a>`;
                    }
                    searchResults.classList.add('show');
                } catch { }
            }, 220);
        });

        document.addEventListener('click', (e) => {
            if (!e.target.closest('.sa-search-wrap')) {
                searchResults.classList.remove('show');
            }
        });

        searchInput.addEventListener('keydown', (e) => {
            if (e.key === 'Escape') searchResults.classList.remove('show');
        });
    }
})();

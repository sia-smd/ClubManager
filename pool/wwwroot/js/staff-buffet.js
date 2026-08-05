(function () {
    const urls = {
        options: "/Credit/GetBuffetOptions",
        purchase: "/Credit/CreateBuffetPurchase"
    };

    const itemSelect = document.getElementById("buffetItemId");
    const qtyInput = document.getElementById("buffetQuantity");
    const btnAdd = document.getElementById("btnBuffetAdd");
    const btnCheckout = document.getElementById("btnBuffetCheckout");
    const cartAlert = document.getElementById("buffetCartAlert");
    const itemHint = document.getElementById("buffetItemHint");
    const cartTotalEl = document.getElementById("buffetCartTotal");
    const checkoutModalEl = document.getElementById("buffetCheckoutModal");
    const checkoutForm = document.getElementById("buffetCheckoutForm");
    const paidTypeSelect = document.getElementById("buffetPaidTypeId");
    const checkoutTotalEl = document.getElementById("buffetCheckoutTotal");
    const checkoutAlert = document.getElementById("buffetCheckoutAlert");

    if (!itemSelect || !btnAdd) return;

    const checkoutModal = checkoutModalEl ? bootstrap.Modal.getOrCreateInstance(checkoutModalEl) : null;

    let itemsMap = {};
    let cart = [];
    let submitting = false;

    function fmtMoney(n) {
        return PoolApi.formatMoney(n);
    }

    function calcTotal() {
        return cart.reduce((sum, row) => sum + row.lineTotal, 0);
    }

    function updateTotal() {
        const total = calcTotal();
        if (cartTotalEl) cartTotalEl.textContent = fmtMoney(total);
        if (btnCheckout) btnCheckout.disabled = cart.length === 0;
    }

    function showCartAlert(message, isSuccess) {
        if (!cartAlert) return;
        cartAlert.textContent = message;
        cartAlert.classList.remove("d-none", "alert-danger", "alert-success");
        cartAlert.classList.add(isSuccess ? "alert-success" : "alert-danger");
    }

    function hideCartAlert() {
        if (cartAlert) cartAlert.classList.add("d-none");
    }

    function updateItemHint() {
        const id = parseInt(itemSelect.value, 10);
        const item = itemsMap[id];
        if (!item || !itemHint) {
            if (itemHint) itemHint.textContent = "";
            return;
        }
        const unit = item.unit ? ` ${item.unit}` : "";
        itemHint.textContent = `قیمت: ${fmtMoney(item.sellingPrice)} ریال — موجودی: ${fmtMoney(item.stockQuantity)}${unit}`;
    }

    const cartTable = PoolTable.createTable({
        container: "#buffetCartTable",
        paging: false,
        emptyText: "هنوز جنسی به سبد اضافه نشده است",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("itemName", "جنس"),
            PoolTable.col.money("unitPrice", "قیمت واحد"),
            PoolTable.col.text("quantity", "تعداد"),
            PoolTable.col.money("lineTotal", "جمع"),
            {
                title: "",
                className: "text-center",
                align: "center",
                width: "60px",
                render: (row, ctx) =>
                    PoolApi.actionIconButton(
                        "bi-trash",
                        "حذف",
                        "btn-outline-danger btn-cart-remove",
                        `data-index="${ctx.index}"`
                    )
            }
        ]
    });

    document.getElementById("buffetCartTable")?.addEventListener("click", (e) => {
        const btn = e.target.closest(".btn-cart-remove");
        if (!btn) return;
        const index = parseInt(btn.getAttribute("data-index"), 10);
        if (isNaN(index)) return;
        cart.splice(index, 1);
        cartTable.setData(cart);
        updateTotal();
        hideCartAlert();
    });

    function getCartQtyForItem(buffetItemId) {
        return cart
            .filter((x) => x.buffetItemId === buffetItemId)
            .reduce((sum, x) => sum + x.quantity, 0);
    }

    function addToCart() {
        hideCartAlert();
        const id = parseInt(itemSelect.value, 10);
        const qty = parseInt(qtyInput.value, 10) || 0;
        const item = itemsMap[id];

        if (!item) {
            showCartAlert("لطفاً یک جنس انتخاب کنید", false);
            return;
        }
        if (qty <= 0) {
            showCartAlert("تعداد باید بزرگ‌تر از صفر باشد", false);
            return;
        }

        const alreadyInCart = getCartQtyForItem(id);
        if (alreadyInCart + qty > item.stockQuantity) {
            showCartAlert(`موجودی «${item.itemName}» کافی نیست (باقی‌مانده: ${item.stockQuantity - alreadyInCart})`, false);
            return;
        }

        const existing = cart.find((x) => x.buffetItemId === id);
        if (existing) {
            existing.quantity += qty;
            existing.lineTotal = existing.quantity * existing.unitPrice;
        } else {
            cart.push({
                buffetItemId: id,
                itemName: item.itemName,
                unit: item.unit,
                unitPrice: item.sellingPrice,
                quantity: qty,
                lineTotal: item.sellingPrice * qty
            });
        }

        cartTable.setData(cart);
        updateTotal();
        qtyInput.value = "1";
    }

    function fillItemSelect(items) {
        if (!items.length) {
            itemSelect.innerHTML = '<option value="">موردی برای فروش موجود نیست</option>';
            return;
        }
        itemSelect.innerHTML = items.map((item) => {
            const unit = item.unit ? ` (${item.unit})` : "";
            const label = `${item.itemName}${unit} — ${fmtMoney(item.sellingPrice)} ریال`;
            return `<option value="${item.id}">${PoolApi.escapeHtml(label)}</option>`;
        }).join("");
        updateItemHint();
    }

    function fillPaidTypes(paidTypes) {
        if (!paidTypeSelect) return;
        paidTypeSelect.innerHTML = (paidTypes || []).map((p) =>
            `<option value="${p.id}">${PoolApi.escapeHtml(p.name)}</option>`
        ).join("");
    }

    async function loadOptions() {
        try {
            const result = await PoolApi.post(urls.options, {});
            if (!PoolApi.isSuccess(result)) {
                showCartAlert(PoolApi.getMessage(result, "خطا در بارگذاری اقلام بوفه"), false);
                return;
            }
            const data = result.data || {};
            itemsMap = {};
            (data.items || []).forEach((item) => {
                itemsMap[item.id] = item;
            });
            fillItemSelect(data.items || []);
            fillPaidTypes(data.paidTypes || []);
        } catch {
            showCartAlert("خطا در ارتباط با سرور", false);
        }
    }

    btnAdd.addEventListener("click", addToCart);

    itemSelect.addEventListener("change", updateItemHint);

    btnCheckout?.addEventListener("click", () => {
        if (!cart.length) return;
        PoolApi.hideAlert(checkoutAlert);
        if (checkoutTotalEl) {
            checkoutTotalEl.textContent = `${fmtMoney(calcTotal())} ریال`;
        }
        checkoutModal?.show();
    });

    checkoutForm?.addEventListener("submit", async (e) => {
        e.preventDefault();
        if (submitting) return;
        PoolApi.hideAlert(checkoutAlert);
        const btn = document.getElementById("btnBuffetConfirm");
        submitting = true;
        btn.disabled = true;

        const payload = {
            paidTypeId: parseInt(paidTypeSelect.value, 10),
            transactionNumber: document.getElementById("buffetTransactionNumber")?.value.trim() || null,
            lines: cart.map((row) => ({
                buffetItemId: row.buffetItemId,
                quantity: row.quantity
            }))
        };

        try {
            const result = await PoolApi.post(urls.purchase, payload, {
                loading: "در حال ثبت خرید بوفه..."
            });
            if (PoolApi.isSuccess(result)) {
                checkoutModal?.hide();
                cart = [];
                cartTable.setData(cart);
                updateTotal();
                document.getElementById("buffetTransactionNumber").value = "";
                showCartAlert(PoolApi.getMessage(result, "خرید بوفه ثبت شد"), true);
                await loadOptions();
                return;
            }
            PoolApi.showAlert(checkoutAlert, PoolApi.getMessage(result, "خطا در ثبت خرید"));
        } catch {
            PoolApi.showAlert(checkoutAlert, "خطا در ارتباط با سرور");
        } finally {
            submitting = false;
            btn.disabled = false;
        }
    });

    document.getElementById("tab-buffet-btn")?.addEventListener("shown.bs.tab", () => {
        if (Object.keys(itemsMap).length === 0) {
            loadOptions();
        }
    });

    loadOptions();
})();

(function () {
    const urls = {
        basePricing: "/Subscription/BasePricing",
        saveBasePricing: "/Subscription/SaveBasePricing",
        catalogList: "/Subscription/CatalogList",
        saveCatalog: "/Subscription/SaveCatalogItem",
        packageList: "/Subscription/PackageList",
        savePackage: "/Subscription/SavePackage",
        setCatalogActive: "/Subscription/SetCatalogItemActive",
        setPackageActive: "/Subscription/SetPackageActive"
    };

    const itemTypes = { 1: "عضویت", 2: "پیامک", 3: "چت", 4: "ربات" };
    const itemTypeIcons = { 1: "bi-person-badge", 2: "bi-chat-dots", 3: "bi-chat-square-text", 4: "bi-robot" };
    const qtyLabels = { 1: "تعداد واحد عضویت", 2: "تعداد پیامک", 3: "تعداد روز چت", 4: "تعداد فعال‌سازی" };
    const qtyShort = { 1: "واحد عضویت", 2: "پیامک", 3: "روز چت", 4: "فعال‌سازی" };
    const discountNames = { 0: "بدون تخفیف", 1: "درصدی", 2: "مبلغی" };

    let basePricing = null;
    let catalogItems = [];
    let packageDraftLines = [];
    let lineIdSeq = 1;

    let catalogTable = null;
    let packageTable = null;

    const catalogModal = bootstrap.Modal.getOrCreateInstance(document.getElementById("catalogModal"));
    const packageModal = bootstrap.Modal.getOrCreateInstance(document.getElementById("packageModal"));

    const money = (v) => (window.PoolApi?.formatMoney ? PoolApi.formatMoney(v) : Number(v || 0).toLocaleString("fa-IR"));
    const parseMoney = (v) => (window.PoolApi?.parseMoney ? PoolApi.parseMoney(v) : Number(String(v || 0).replace(/[^\d]/g, "")) || 0);
    const esc = (v) => (window.PoolApi?.escapeHtml ? PoolApi.escapeHtml(v) : String(v ?? ""));

    function calcOriginal(itemType, quantity) {
        if (!basePricing) return 0;
        const qty = Math.max(1, quantity || 1);
        if (itemType === 1) return basePricing.membershipUnitPrice * qty;
        if (itemType === 2) return basePricing.smsUnitPrice * qty;
        if (itemType === 3) return basePricing.chatUnitPricePerDay * qty;
        if (itemType === 4) return basePricing.botUnitPrice * qty;
        return 0;
    }

    function applyDiscount(original, discountType, discountValue) {
        const originalPrice = Math.max(0, original || 0);
        const value = Math.max(0, discountValue || 0);
        if (discountType === 1) return Math.max(0, originalPrice - originalPrice * value / 100);
        if (discountType === 2) return Math.max(0, originalPrice - value);
        return originalPrice;
    }

    function bindMoneyInputs() {
        document.querySelectorAll(".money-input").forEach((el) => PoolApi.bindMoneyInput(el));
    }

    async function loadBasePricing() {
        const result = await PoolApi.post(urls.basePricing, {});
        if (!PoolApi.isSuccess(result)) return;
        basePricing = result.data || result.Data;
        document.getElementById("membershipUnitPrice").value = money(basePricing.membershipUnitPrice, { forInput: true });
        document.getElementById("membershipUnitCredit").value = money(basePricing.membershipUnitCredit, { forInput: true });
        document.getElementById("smsUnitPrice").value = money(basePricing.smsUnitPrice, { forInput: true });
        document.getElementById("chatUnitPrice").value = money(basePricing.chatUnitPricePerDay, { forInput: true });
        document.getElementById("botUnitPrice").value = money(basePricing.botUnitPrice ?? 0, { forInput: true });
        updateLineItemTypeSelect();
        renderPackageBasePricingHints();
    }

    function getSelectedLineType() {
        return parseInt(document.getElementById("lineItemType")?.value, 10) || 0;
    }

    function updateLineItemTypeSelect() {
        const select = document.getElementById("lineItemType");
        if (!select || !basePricing) return;

        const current = select.value || "1";
        const options = [
            { type: 1, label: "عضویت", price: basePricing.membershipUnitPrice, unit: "هر واحد" },
            { type: 2, label: "پیامک", price: basePricing.smsUnitPrice, unit: "هر پیامک" },
            { type: 3, label: "چت", price: basePricing.chatUnitPricePerDay, unit: "هر روز" },
            { type: 4, label: "ربات", price: basePricing.botUnitPrice ?? 0, unit: "هر فعال‌سازی" }
        ];

        select.innerHTML = options.map((o) =>
            `<option value="${o.type}">${esc(o.label)} — ${money(o.price)} تومان ${esc(o.unit)}</option>`
        ).join("");
        select.value = current;
    }

    function renderPackageBasePricingHints() {
        const host = document.getElementById("packageBasePricingHints");
        if (!host || !basePricing) return;

        const chips = [
            { type: 1, icon: "bi-person-badge", label: "عضویت", price: basePricing.membershipUnitPrice, credit: basePricing.membershipUnitCredit },
            { type: 2, icon: "bi-chat-dots", label: "پیامک", price: basePricing.smsUnitPrice },
            { type: 3, icon: "bi-chat-square-text", label: "چت", price: basePricing.chatUnitPricePerDay },
            { type: 4, icon: "bi-robot", label: "ربات", price: basePricing.botUnitPrice ?? 0 }
        ];

        host.innerHTML = chips.map((c) => `
            <div class="sub-base-chip sub-base-chip--type-${c.type}">
                <i class="bi ${c.icon}"></i>
                <div>
                    <strong>${esc(c.label)}</strong>
                    <span>${money(c.price)} تومان</span>
                    ${c.credit != null ? `<small>اعتبار واحد: ${money(c.credit)}</small>` : ""}
                </div>
            </div>
        `).join("");
    }

    function updateCatalogQtyLabel() {
        const type = parseInt(document.getElementById("catalogType")?.value, 10) || 1;
        const label = document.getElementById("catalogQtyLabel");
        if (label) label.textContent = qtyLabels[type] || "تعداد";
        updateCatalogDiscountLabel();
        updateCatalogPreview();
    }

    function updateCatalogDiscountLabel() {
        const type = parseInt(document.getElementById("catalogDiscountType")?.value, 10) || 0;
        const label = document.getElementById("catalogDiscountLabel");
        if (!label) return;
        label.textContent = type === 1 ? "درصد تخفیف" : type === 2 ? "مبلغ تخفیف (تومان)" : "مقدار تخفیف";
    }

    function updateCatalogPreview() {
        const type = parseInt(document.getElementById("catalogType")?.value, 10) || 1;
        const qty = parseInt(document.getElementById("catalogQty")?.value, 10) || 1;
        const discountType = parseInt(document.getElementById("catalogDiscountType")?.value, 10) || 0;
        const discountValue = discountType === 1
            ? parseFloat(document.getElementById("catalogDiscountValue")?.value) || 0
            : parseMoney(document.getElementById("catalogDiscountValue")?.value);

        const original = calcOriginal(type, qty);
        const final = applyDiscount(original, discountType, discountValue);
        const discountAmount = Math.max(0, original - final);

        document.getElementById("catalogOriginalPreview").textContent = money(original) + " تومان";
        document.getElementById("catalogDiscountPreview").textContent = discountAmount > 0 ? money(discountAmount) + " تومان" : "—";
        document.getElementById("catalogFinalPreview").textContent = money(final) + " تومان";
    }

    function updateLineBuilderLabels() {
        const type = getSelectedLineType() || 1;
        const qtyLabel = document.getElementById("lineQtyLabel");
        if (qtyLabel) qtyLabel.textContent = qtyLabels[type] || "تعداد";

        const discountType = parseInt(document.getElementById("lineDiscountType")?.value, 10) || 0;
        const discountLabel = document.getElementById("lineDiscountLabel");
        if (discountLabel) {
            discountLabel.textContent = discountType === 1 ? "درصد تخفیف" : discountType === 2 ? "مبلغ تخفیف" : "مقدار تخفیف";
        }
        updateLinePreview();
    }

    function updateLinePreview() {
        const host = document.getElementById("linePricePreview");
        if (!host || !basePricing) return;

        const type = getSelectedLineType();
        if (!type) {
            host.textContent = "";
            return;
        }

        const qty = parseInt(document.getElementById("lineQty")?.value, 10) || 1;
        const discountType = parseInt(document.getElementById("lineDiscountType")?.value, 10) || 0;
        const discountValue = discountType === 1
            ? parseFloat(document.getElementById("lineDiscountValue")?.value) || 0
            : parseMoney(document.getElementById("lineDiscountValue")?.value);

        const original = calcOriginal(type, qty);
        const final = applyDiscount(original, discountType, discountValue);
        host.textContent = `قیمت اصلی: ${money(original)} | قیمت نهایی: ${money(final)} تومان`;
    }

    function showCatalogTab() {
        const tabBtn = document.querySelector('[data-bs-target="#tabCatalog"]');
        if (tabBtn) bootstrap.Tab.getOrCreateInstance(tabBtn).show();
    }

    function ensureCatalogTable() {
        if (catalogTable) return catalogTable;
        catalogTable = PoolTable.createTable({
            container: "#catalogTable",
            data: [],
            emptyText: "آیتمی ثبت نشده است",
            columns: [
                PoolTable.col.text("name", "نام"),
                { title: "نوع", render: (r) => esc(itemTypes[r.itemType] || "") },
                { title: "تعداد", render: (r) => esc(r.quantity) },
                { title: "قیمت اصلی", render: (r) => money(r.originalPrice || r.price) },
                { title: "قیمت نهایی", render: (r) => money(r.price) },
                { title: "تخفیف", render: (r) => esc(discountNames[r.discountType] || "—") },
                PoolTable.col.status("isActive"),
                PoolTable.col.edit()
            ],
            onEdit: openCatalog,
            onStatusChange: PoolApi.createStatusToggle({
                getTable: () => catalogTable,
                url: urls.setCatalogActive,
                buildPayload: (row, isActive) => ({ id: row.id, isActive })
            })
        });
        return catalogTable;
    }

    function ensurePackageTable() {
        if (packageTable) return packageTable;
        packageTable = PoolTable.createTable({
            container: "#packageTable",
            data: [],
            emptyText: "بسته‌ای ثبت نشده است",
            columns: [
                PoolTable.col.text("name", "نام"),
                { title: "قیمت نهایی", render: (r) => money(r.price) },
                {
                    title: "آیتم‌ها",
                    render: (r) => (r.items || []).map((i) => {
                        const name = i.itemTypeName ?? i.ItemTypeName ?? i.catalogItemName ?? i.CatalogItemName;
                        const qty = i.quantity ?? i.Quantity;
                        return `${name} (${qty})`;
                    }).join("، ")
                },
                PoolTable.col.status("isActive")
            ],
            onStatusChange: PoolApi.createStatusToggle({
                getTable: () => packageTable,
                url: urls.setPackageActive,
                buildPayload: (row, isActive) => ({ id: row.id ?? row.Id, isActive })
            })
        });
        return packageTable;
    }

    async function loadCatalog() {
        const table = ensureCatalogTable();
        table.setLoading();
        const result = await PoolApi.post(urls.catalogList, {});
        if (!PoolApi.isSuccess(result)) {
            table.setError(PoolApi.getMessage(result, "خطا در بارگذاری آیتم‌ها"));
            return;
        }
        catalogItems = (result.data || result.Data || []).map((c) => ({
            id: c.id ?? c.Id,
            name: c.name ?? c.Name,
            itemType: c.itemType ?? c.ItemType,
            quantity: c.quantity ?? c.Quantity,
            discountType: c.discountType ?? c.DiscountType,
            discountValue: c.discountValue ?? c.DiscountValue,
            originalPrice: c.originalPrice ?? c.OriginalPrice,
            price: c.price ?? c.Price,
            membershipCredit: c.membershipCredit ?? c.MembershipCredit,
            smsQuantity: c.smsQuantity ?? c.SmsQuantity,
            isActive: c.isActive ?? c.IsActive,
            sortOrder: c.sortOrder ?? c.SortOrder,
            description: c.description ?? c.Description
        }));

        table.setData(catalogItems);
    }

    async function loadPackages() {
        const table = ensurePackageTable();
        table.setLoading();
        const result = await PoolApi.post(urls.packageList, {});
        if (!PoolApi.isSuccess(result)) {
            table.setError(PoolApi.getMessage(result, "خطا در بارگذاری بسته‌ها"));
            return;
        }
        const rows = result.data || result.Data || [];
        table.setData(rows);
    }

    function openCatalog(row) {
        document.getElementById("catalogId").value = row?.id || 0;
        document.getElementById("catalogName").value = row?.name || "";
        document.getElementById("catalogType").value = row?.itemType || 1;
        document.getElementById("catalogQty").value = row?.quantity || 1;
        document.getElementById("catalogDiscountType").value = row?.discountType || 0;
        const discountType = row?.discountType || 0;
        document.getElementById("catalogDiscountValue").value = discountType === 1
            ? (row?.discountValue || 0)
            : (row?.discountValue ? money(row.discountValue, { forInput: true }) : "0");
        document.getElementById("catalogDesc").value = row?.description || "";
        document.getElementById("catalogSort").value = row?.sortOrder || 0;
        document.getElementById("catalogActive").checked = row?.isActive !== false;
        updateCatalogQtyLabel();
        catalogModal.show();
    }

    function resetPackageModal() {
        document.getElementById("packageName").value = "";
        document.getElementById("packageDesc").value = "";
        document.getElementById("packageSort").value = "0";
        document.getElementById("packageActive").checked = true;
        document.getElementById("lineItemType").value = "1";
        document.getElementById("lineQty").value = "1";
        document.getElementById("lineDiscountType").value = "0";
        document.getElementById("lineDiscountValue").value = "0";
        packageDraftLines = [];
        renderPackageCards();
    }

    function openPackage() {
        resetPackageModal();
        updateLineItemTypeSelect();
        renderPackageBasePricingHints();
        updateLineBuilderLabels();
        packageModal.show();
    }

    function renderPackageCards() {
        const host = document.getElementById("packageLineCards");
        const empty = document.getElementById("packageCardsEmpty");
        const countEl = document.getElementById("packageLinesCount");
        const totalEl = document.getElementById("packageTotalPrice");
        const saveBtn = document.getElementById("btnSavePackage");

        if (!host || !empty) return;

        if (!packageDraftLines.length) {
            host.innerHTML = "";
            empty.classList.remove("d-none");
            countEl?.classList.add("d-none");
            if (totalEl) totalEl.textContent = "۰ تومان";
            if (saveBtn) saveBtn.disabled = true;
            return;
        }

        empty.classList.add("d-none");
        countEl?.classList.remove("d-none");
        if (countEl) countEl.textContent = `${packageDraftLines.length.toLocaleString("fa-IR")} آیتم`;

        let total = 0;
        host.innerHTML = packageDraftLines.map((line, index) => {
            total += line.finalPrice;
            const savings = Math.max(0, line.originalPrice - line.finalPrice);
            const type = line.itemType || 1;
            const icon = itemTypeIcons[type] || "bi-box-seam";
            const discountChip = line.discountType > 0
                ? `<span class="sub-line-chip sub-line-chip--discount">
                    <i class="bi bi-percent"></i>
                    ${esc(discountNames[line.discountType])}
                    · ${line.discountType === 1 ? esc(line.discountValue + "%") : money(line.discountValue)}
                   </span>`
                : `<span class="sub-line-chip"><i class="bi bi-check2-circle"></i> بدون تخفیف</span>`;

            return `<article class="sub-line-card sub-line-card--type-${type}" data-line-id="${line.tempId}">
                <div class="sub-line-card-top">
                    <button type="button" class="sub-line-card-remove btn-remove-draft-line" data-line-id="${line.tempId}" title="برداشتن از بسته" aria-label="برداشتن از بسته">
                        <i class="bi bi-x-lg"></i>
                    </button>
                    <div class="sub-line-card-head">
                        <span class="sub-line-card-icon"><i class="bi ${icon}"></i></span>
                        <div class="sub-line-card-title-wrap">
                            <h6 class="sub-line-card-name">${esc(line.catalogItemName)}</h6>
                            <span class="sub-line-card-type">${esc(itemTypes[type] || "")}</span>
                        </div>
                        <span class="sub-line-card-index">#${(index + 1).toLocaleString("fa-IR")}</span>
                    </div>
                </div>
                <div class="sub-line-card-body">
                    <div class="sub-line-card-chips">
                        <span class="sub-line-chip"><i class="bi bi-hash"></i> ${esc(line.quantity)} ${esc(qtyShort[type] || "")}</span>
                        ${discountChip}
                    </div>
                    <div class="sub-line-card-pricing">
                        <div class="sub-line-price-final-wrap">
                            <div>
                                <div class="sub-line-price-final-label">قیمت نهایی</div>
                            </div>
                            <div class="sub-line-price-final">${money(line.finalPrice)} <small>تومان</small></div>
                        </div>
                        ${savings > 0 || line.originalPrice !== line.finalPrice ? `
                        <div class="sub-line-price-meta">
                            <span class="sub-line-price-original">${money(line.originalPrice)}</span>
                            ${savings > 0 ? `<span class="sub-line-price-save">${money(savings)} صرفه‌جویی</span>` : ""}
                        </div>` : ""}
                    </div>
                </div>
            </article>`;
        }).join("");

        if (totalEl) totalEl.textContent = money(total) + " تومان";
        if (saveBtn) saveBtn.disabled = false;

        requestAnimationFrame(() => {
            const body = document.querySelector("#packageModal .modal-body");
            if (body) body.scrollTo({ top: body.scrollHeight, behavior: "smooth" });
        });
    }

    function addLineToPackage() {
        const type = getSelectedLineType();
        if (!type) {
            PoolDialog.alert({ title: "خطا", message: "سرویس پایه را انتخاب کنید", variant: "warning" });
            return;
        }

        const qty = parseInt(document.getElementById("lineQty")?.value, 10) || 1;
        const discountType = parseInt(document.getElementById("lineDiscountType")?.value, 10) || 0;
        const discountValue = discountType === 1
            ? parseFloat(document.getElementById("lineDiscountValue")?.value) || 0
            : parseMoney(document.getElementById("lineDiscountValue")?.value);

        const original = calcOriginal(type, qty);
        const final = applyDiscount(original, discountType, discountValue);

        packageDraftLines.push({
            tempId: lineIdSeq++,
            itemType: type,
            catalogItemName: itemTypes[type] || "سرویس",
            quantity: qty,
            quantityLabel: qtyLabels[type],
            discountType,
            discountValue,
            originalPrice: original,
            finalPrice: final
        });

        document.getElementById("lineQty").value = "1";
        document.getElementById("lineDiscountType").value = "0";
        document.getElementById("lineDiscountValue").value = "0";
        updateLineBuilderLabels();
        renderPackageCards();
    }

    document.getElementById("basePricingForm")?.addEventListener("submit", async (e) => {
        e.preventDefault();
        await PoolApi.post(urls.saveBasePricing, {
            membershipUnitPrice: parseMoney(document.getElementById("membershipUnitPrice").value),
            membershipUnitCredit: parseMoney(document.getElementById("membershipUnitCredit").value),
            smsUnitPrice: parseMoney(document.getElementById("smsUnitPrice").value),
            chatUnitPricePerDay: parseMoney(document.getElementById("chatUnitPrice").value),
            botUnitPrice: parseMoney(document.getElementById("botUnitPrice").value)
        });
        await loadBasePricing();
        updateLineItemTypeSelect();
        renderPackageBasePricingHints();
        await PoolDialog.alert({ title: "موفق", message: "قیمت‌های پایه ذخیره شد", variant: "success" });
    });

    document.getElementById("btnAddCatalog")?.addEventListener("click", () => openCatalog(null));
    document.getElementById("btnAddPackage")?.addEventListener("click", openPackage);
    document.getElementById("btnAddLineToPackage")?.addEventListener("click", addLineToPackage);

    document.getElementById("catalogType")?.addEventListener("change", updateCatalogQtyLabel);
    document.getElementById("catalogQty")?.addEventListener("input", updateCatalogPreview);
    document.getElementById("catalogDiscountType")?.addEventListener("change", () => {
        updateCatalogDiscountLabel();
        updateCatalogPreview();
    });
    document.getElementById("catalogDiscountValue")?.addEventListener("input", updateCatalogPreview);

    document.getElementById("lineItemType")?.addEventListener("change", updateLineBuilderLabels);
    document.getElementById("lineQty")?.addEventListener("input", updateLinePreview);
    document.getElementById("lineDiscountType")?.addEventListener("change", updateLineBuilderLabels);
    document.getElementById("lineDiscountValue")?.addEventListener("input", updateLinePreview);

    document.getElementById("packageLineCards")?.addEventListener("click", (e) => {
        const btn = e.target.closest(".btn-remove-draft-line");
        if (!btn) return;
        const id = parseInt(btn.dataset.lineId, 10);
        packageDraftLines = packageDraftLines.filter((l) => l.tempId !== id);
        renderPackageCards();
    });

    document.getElementById("catalogForm")?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const discountType = parseInt(document.getElementById("catalogDiscountType").value, 10) || 0;
        const result = await PoolApi.post(urls.saveCatalog, {
            id: parseInt(document.getElementById("catalogId").value, 10) || 0,
            name: document.getElementById("catalogName").value.trim(),
            description: document.getElementById("catalogDesc").value.trim(),
            itemType: parseInt(document.getElementById("catalogType").value, 10),
            quantity: parseInt(document.getElementById("catalogQty").value, 10) || 1,
            discountType,
            discountValue: discountType === 1
                ? parseFloat(document.getElementById("catalogDiscountValue").value) || 0
                : parseMoney(document.getElementById("catalogDiscountValue").value),
            sortOrder: parseInt(document.getElementById("catalogSort").value, 10) || 0,
            isActive: document.getElementById("catalogActive").checked
        });

        if (!PoolApi.isSuccess(result)) {
            await PoolDialog.alert({
                title: "خطا",
                message: PoolApi.getMessage(result, "ذخیره آیتم ناموفق بود. اگر تازه آپدیت کرده‌اید، برنامه را ری‌استارت کنید."),
                variant: "danger"
            });
            return;
        }

        catalogModal.hide();
        showCatalogTab();
        await loadCatalog();
        await PoolDialog.alert({ title: "موفق", message: "آیتم ذخیره شد", variant: "success" });
    });

    document.getElementById("packageForm")?.addEventListener("submit", async (e) => {
        e.preventDefault();
        if (!packageDraftLines.length) return;

        const result = await PoolApi.post(urls.savePackage, {
            id: 0,
            name: document.getElementById("packageName").value.trim(),
            description: document.getElementById("packageDesc").value.trim(),
            sortOrder: parseInt(document.getElementById("packageSort").value, 10) || 0,
            isActive: document.getElementById("packageActive").checked,
            items: packageDraftLines.map((l) => ({
                catalogItemId: 0,
                itemType: l.itemType,
                quantity: l.quantity,
                discountType: l.discountType,
                discountValue: l.discountValue
            }))
        });

        if (!PoolApi.isSuccess(result)) {
            await PoolDialog.alert({
                title: "خطا",
                message: PoolApi.getMessage(result, "ثبت بسته ناموفق بود"),
                variant: "danger"
            });
            return;
        }

        packageModal.hide();
        document.querySelector('[data-bs-target="#tabPackages"]') &&
            bootstrap.Tab.getOrCreateInstance(document.querySelector('[data-bs-target="#tabPackages"]')).show();
        await loadPackages();
        await PoolDialog.alert({ title: "موفق", message: "بسته ترکیبی ثبت شد", variant: "success" });
    });

    document.querySelector('[data-bs-target="#tabCatalog"]')?.addEventListener("shown.bs.tab", () => loadCatalog());
    document.querySelector('[data-bs-target="#tabPackages"]')?.addEventListener("shown.bs.tab", () => loadPackages());

    bindMoneyInputs();
    ensureCatalogTable();
    ensurePackageTable();
    loadBasePricing();
    loadCatalog();
    loadPackages();
})();

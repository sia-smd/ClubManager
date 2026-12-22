window.IncomeReportUi = (function () {
    const rowColors = [
        { bg: "#f0f9ff", accent: "#0ea5e9" },
        { bg: "#f0fdf4", accent: "#22c55e" },
        { bg: "#fff7ed", accent: "#f97316" },
        { bg: "#faf5ff", accent: "#a855f7" },
        { bg: "#fef2f2", accent: "#ef4444" },
        { bg: "#f8fafc", accent: "#64748b" }
    ];

    const incomeTableClass = "table admin-table mb-0 income-colored-table pool-table";
    const detailApiUrl = "/Credit/GetBuffetDetails";

    let detailModal = null;
    let detailLinesTable = null;
    let detailClickBound = false;

    function fmtMoney(n) {
        return PoolApi.formatMoney(n);
    }

    function dash(text) {
        return text ? PoolApi.escapeHtml(text) : "—";
    }

    function incomeRowAttrs(row, ctx) {
        const c = rowColors[(ctx.globalIndex - 1) % rowColors.length];
        return { class: "income-data-row", style: `background:${c.bg};border-right:4px solid ${c.accent}` };
    }

    function normalizeDetailRow(row) {
        if (!row) return row;
        return {
            id: row.id ?? row.Id,
            paidDate: row.paidDate ?? row.PaidDate,
            serviceName: row.serviceName ?? row.ServiceName,
            typeServiceName: row.typeServiceName ?? row.TypeServiceName,
            bankName: row.bankName ?? row.BankName,
            siteName: row.siteName ?? row.SiteName,
            paidTypeName: row.paidTypeName ?? row.PaidTypeName,
            transactionNumber: row.transactionNumber ?? row.TransactionNumber,
            finalPrice: row.finalPrice ?? row.FinalPrice ?? 0,
            discount: row.discount ?? row.Discount ?? 0,
            priceAmount: row.priceAmount ?? row.PriceAmount ?? 0,
            haveDetail: row.haveDetail ?? row.HaveDetail ?? false
        };
    }

    function normalizeDetailData(data) {
        if (!data) return {};
        return {
            creditId: data.creditId ?? data.CreditId,
            haveBuffetLines: data.haveBuffetLines ?? data.HaveBuffetLines ?? false,
            serviceName: data.serviceName ?? data.ServiceName,
            typeServiceName: data.typeServiceName ?? data.TypeServiceName,
            bankName: data.bankName ?? data.BankName,
            paidTypeName: data.paidTypeName ?? data.PaidTypeName,
            siteName: data.siteName ?? data.SiteName,
            transactionNumber: data.transactionNumber ?? data.TransactionNumber,
            paidDate: data.paidDate ?? data.PaidDate,
            customerName: data.customerName ?? data.CustomerName,
            priceAmount: data.priceAmount ?? data.PriceAmount ?? 0,
            discount: data.discount ?? data.Discount ?? 0,
            totalFinalPrice: data.totalFinalPrice ?? data.TotalFinalPrice ?? 0,
            description: data.description ?? data.Description,
            lines: (data.lines ?? data.Lines ?? []).map((line) => ({
                itemName: line.itemName ?? line.ItemName,
                unit: line.unit ?? line.Unit,
                quantity: line.quantity ?? line.Quantity,
                unitPrice: line.unitPrice ?? line.UnitPrice,
                price: line.price ?? line.Price,
                discount: line.discount ?? line.Discount
            }))
        };
    }

    function detailActionColumn() {
        return {
            title: "جزییات",
            className: "text-center",
            align: "center",
            width: "80px",
            render: (row) => {
                const normalized = normalizeDetailRow(row);
                const creditId = normalized.id;
                if (!creditId) {
                    return PoolApi.actionIconButton("bi-list-ul", "شناسه نامعتبر", "btn-outline-secondary", "disabled");
                }
                return PoolApi.actionIconButton(
                    "bi-list-ul",
                    "مشاهده جزئیات",
                    "btn-outline-primary btn-credit-detail",
                    `data-credit-id="${creditId}"`
                );
            }
        };
    }

    const summaryColumns = [
        PoolTable.col.index("#", { badge: true }),
        PoolTable.col.text("serviceName", "پکیج", { render: (r) => dash(r.serviceName) }),
        PoolTable.col.text("typeServiceName", "نوع سرویس", { render: (r) => dash(r.typeServiceName) }),
        PoolTable.col.text("bankName", "بانک", { render: (r) => dash(r.bankName) }),
        PoolTable.col.text("siteName", "سایت تخفیفی", { render: (r) => dash(r.siteName) }),
        PoolTable.col.text("paidTypeName", "روش پرداخت", { render: (r) => dash(r.paidTypeName) }),
        PoolTable.col.money("totalFinalPrice", "مبلغ نهایی", { cellClass: "income-money income-money-final" }),
        PoolTable.col.money("totalDiscount", "تخفیف", { cellClass: "income-money income-money-discount" }),
        PoolTable.col.money("totalPriceAmount", "مبلغ اصلی", { cellClass: "income-money income-money-original" }),
        {
            title: "تعداد",
            render: (r) => `<span class="badge rounded-pill bg-primary-subtle text-primary">${fmtMoney(r.count)}</span>`
        }
    ];

    function detailColumns(hideDate) {
        const cols = [
            PoolTable.col.index("#", { badge: true })
        ];
        if (!hideDate) {
            cols.push(PoolTable.col.text("paidDate", "تاریخ", {
                render: (r) => PoolApi.formatDate(r.paidDate)
            }));
        }
        cols.push(
            PoolTable.col.text("serviceName", "پکیج", { render: (r) => dash(r.serviceName) }),
            PoolTable.col.text("typeServiceName", "نوع سرویس", { render: (r) => dash(r.typeServiceName) }),
            PoolTable.col.text("bankName", "بانک", { render: (r) => dash(r.bankName) }),
            PoolTable.col.text("siteName", "سایت تخفیفی", { render: (r) => dash(r.siteName) }),
            PoolTable.col.text("paidTypeName", "روش پرداخت", { render: (r) => dash(r.paidTypeName) }),
            PoolTable.col.text("transactionNumber", "شماره تراکنش", { render: (r) => dash(r.transactionNumber) }),
            PoolTable.col.money("finalPrice", "مبلغ نهایی", { cellClass: "income-money income-money-final" }),
            PoolTable.col.money("discount", "تخفیف", { cellClass: "income-money income-money-discount" }),
            PoolTable.col.money("priceAmount", "مبلغ اصلی", { cellClass: "income-money income-money-original" }),
            detailActionColumn()
        );
        return cols;
    }

    function createIncomeTable(container, columns, options = {}) {
        const table = PoolTable.createTable({
            container,
            columns,
            tableClass: incomeTableClass,
            rowAttrs: incomeRowAttrs,
            pageSize: options.pageSize ?? 15,
            emptyText: options.emptyText || "رکوردی یافت نشد"
        });

        const originalSetData = table.setData.bind(table);
        table.setData = function (rows) {
            originalSetData((rows || []).map(normalizeDetailRow));
        };

        return table;
    }

    function renderTotals(el, data, variant) {
        if (!el || !data) return;
        const isDashboard = variant === "dashboard";
        const grandTotalFinalPrice = data.grandTotalFinalPrice ?? data.GrandTotalFinalPrice ?? 0;
        const grandTotalDiscount = data.grandTotalDiscount ?? data.GrandTotalDiscount ?? 0;
        const grandTotalPriceAmount = data.grandTotalPriceAmount ?? data.GrandTotalPriceAmount ?? 0;
        const totalCount = data.totalCount ?? data.TotalCount ?? 0;
        el.innerHTML = `
            <div class="income-totals-grid ${isDashboard ? "income-totals-dashboard" : ""}">
                <div class="income-total-card income-total-card-primary">
                    <span class="income-total-label">جمع درآمد (نهایی)</span>
                    <strong class="income-total-value">${fmtMoney(grandTotalFinalPrice)}</strong>
                    <span class="income-total-unit">ریال</span>
                </div>
                <div class="income-total-card income-total-card-discount">
                    <span class="income-total-label">جمع تخفیف</span>
                    <strong class="income-total-value">${fmtMoney(grandTotalDiscount)}</strong>
                    <span class="income-total-unit">ریال</span>
                </div>
                <div class="income-total-card income-total-card-original">
                    <span class="income-total-label">جمع مبلغ اصلی</span>
                    <strong class="income-total-value">${fmtMoney(grandTotalPriceAmount)}</strong>
                    <span class="income-total-unit">ریال</span>
                </div>
                <div class="income-total-card income-total-card-count">
                    <span class="income-total-label">تعداد رکورد</span>
                    <strong class="income-total-value">${fmtMoney(totalCount)}</strong>
                </div>
            </div>`;
    }

    async function openCreditDetail(creditId) {
        const modalEl = document.getElementById("creditDetailModal");
        const metaEl = document.getElementById("creditDetailMeta");
        const tableWrap = document.getElementById("creditDetailTableWrap");
        const loadingEl = document.getElementById("creditDetailLoading");
        const errorEl = document.getElementById("creditDetailError");
        const modalTitle = modalEl?.querySelector(".modal-title");

        if (!modalEl) return;

        if (!detailModal) {
            detailModal = bootstrap.Modal.getOrCreateInstance(modalEl);
        }

        if (metaEl) metaEl.innerHTML = "";
        if (errorEl) {
            errorEl.classList.add("d-none");
            errorEl.textContent = "";
        }
        if (loadingEl) loadingEl.classList.remove("d-none");
        if (tableWrap) tableWrap.classList.add("d-none");
        if (detailLinesTable) detailLinesTable.setLoading();

        detailModal.show();

        try {
            const result = await PoolApi.post(detailApiUrl, { creditId });
            if (loadingEl) loadingEl.classList.add("d-none");

            if (!PoolApi.isSuccess(result)) {
                if (errorEl) {
                    errorEl.textContent = PoolApi.getMessage(result, "خطا در بارگذاری جزئیات");
                    errorEl.classList.remove("d-none");
                }
                return;
            }

            const data = normalizeDetailData(result.data || {});
            if (modalTitle) {
                modalTitle.innerHTML = data.haveBuffetLines
                    ? '<i class="bi bi-list-ul"></i> جزئیات فروش فروشگاه'
                    : '<i class="bi bi-receipt"></i> جزئیات تراکنش';
            }

            if (metaEl) {
                metaEl.innerHTML = `
                    <div class="credit-detail-meta-row d-flex flex-wrap gap-3">
                        <span>شماره: <strong>#${fmtMoney(data.creditId)}</strong></span>
                        ${data.paidDate ? `<span>تاریخ: <strong>${PoolApi.formatDate(data.paidDate)}</strong></span>` : ""}
                        <span>جمع نهایی: <strong class="text-primary">${fmtMoney(data.totalFinalPrice)} ریال</strong></span>
                    </div>
                    <div class="credit-detail-summary mt-3">
                        <div class="row g-2 small">
                            <div class="col-md-6"><span class="text-muted">پکیج/خدمت:</span> <strong>${dash(data.serviceName)}</strong></div>
                            <div class="col-md-6"><span class="text-muted">نوع سرویس:</span> <strong>${dash(data.typeServiceName)}</strong></div>
                            <div class="col-md-6"><span class="text-muted">بانک:</span> <strong>${dash(data.bankName)}</strong></div>
                            <div class="col-md-6"><span class="text-muted">روش پرداخت:</span> <strong>${dash(data.paidTypeName)}</strong></div>
                            <div class="col-md-6"><span class="text-muted">سایت تخفیفی:</span> <strong>${dash(data.siteName)}</strong></div>
                            <div class="col-md-6"><span class="text-muted">شماره تراکنش:</span> <strong>${dash(data.transactionNumber)}</strong></div>
                            ${data.customerName ? `<div class="col-md-6"><span class="text-muted">مشتری:</span> <strong>${dash(data.customerName)}</strong></div>` : ""}
                            <div class="col-md-6"><span class="text-muted">مبلغ اصلی:</span> <strong>${fmtMoney(data.priceAmount)} ریال</strong></div>
                            <div class="col-md-6"><span class="text-muted">تخفیف:</span> <strong>${fmtMoney(data.discount)} ریال</strong></div>
                        </div>
                        ${data.description ? `<div class="small text-muted mt-2">${dash(data.description)}</div>` : ""}
                    </div>`;
            }

            if (data.haveBuffetLines && tableWrap) {
                tableWrap.classList.remove("d-none");
                if (!detailLinesTable) {
                    detailLinesTable = PoolTable.createTable({
                        container: tableWrap,
                        paging: false,
                        columns: [
                            PoolTable.col.index(),
                            PoolTable.col.text("itemName", "جنس"),
                            { title: "واحد", render: (r) => dash(r.unit) },
                            PoolTable.col.text("quantity", "تعداد"),
                            PoolTable.col.money("unitPrice", "قیمت واحد"),
                            PoolTable.col.money("price", "جمع")
                        ],
                        emptyText: "جزئیاتی ثبت نشده"
                    });
                }
                detailLinesTable.setData(data.lines || []);
            }
        } catch {
            if (loadingEl) loadingEl.classList.add("d-none");
            if (errorEl) {
                errorEl.textContent = "خطا در ارتباط با سرور";
                errorEl.classList.remove("d-none");
            }
        }
    }

    function initCreditDetailModal() {
        if (detailClickBound) return;
        detailClickBound = true;

        document.body.addEventListener("click", (e) => {
            const btn = e.target.closest(".btn-credit-detail");
            if (!btn || btn.disabled) return;
            e.preventDefault();
            e.stopPropagation();
            const creditId = parseInt(btn.getAttribute("data-credit-id"), 10);
            if (!creditId) return;
            openCreditDetail(creditId);
        });
    }

    return {
        fmtMoney,
        incomeRowAttrs,
        summaryColumns,
        detailColumns,
        createIncomeTable,
        renderTotals,
        initCreditDetailModal
    };
})();

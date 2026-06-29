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
        if (n == null) return "—";
        return Number(n).toLocaleString("fa-IR");
    }

    function dash(text) {
        return text ? PoolApi.escapeHtml(text) : "—";
    }

    function incomeRowAttrs(row, ctx) {
        const c = rowColors[(ctx.globalIndex - 1) % rowColors.length];
        return { class: "income-data-row", style: `background:${c.bg};border-right:4px solid ${c.accent}` };
    }

    function detailActionColumn() {
        return {
            title: "جزییات",
            className: "text-center",
            align: "center",
            width: "80px",
            render: (row) => {
                if (!row.haveDetail) {
                    return `<button type="button" class="btn btn-sm btn-outline-secondary" disabled title="بدون جزئیات">
                        <i class="bi bi-list-ul"></i></button>`;
                }
                return `<button type="button" class="btn btn-sm btn-outline-primary btn-credit-detail" data-credit-id="${row.id}" title="مشاهده اقلام بوفه">
                    <i class="bi bi-list-ul"></i></button>`;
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
            cols.push(PoolTable.col.text("paidDate", "تاریخ", { render: (r) => dash(r.paidDate) }));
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
        return PoolTable.createTable({
            container,
            columns,
            tableClass: incomeTableClass,
            rowAttrs: incomeRowAttrs,
            pageSize: options.pageSize ?? 15,
            emptyText: options.emptyText || "رکوردی یافت نشد"
        });
    }

    function renderTotals(el, data, variant) {
        if (!el || !data) return;
        const isDashboard = variant === "dashboard";
        el.innerHTML = `
            <div class="income-totals-grid ${isDashboard ? "income-totals-dashboard" : ""}">
                <div class="income-total-card income-total-card-primary">
                    <span class="income-total-label">جمع درآمد (نهایی)</span>
                    <strong class="income-total-value">${fmtMoney(data.grandTotalFinalPrice)}</strong>
                    <span class="income-total-unit">ریال</span>
                </div>
                <div class="income-total-card income-total-card-discount">
                    <span class="income-total-label">جمع تخفیف</span>
                    <strong class="income-total-value">${fmtMoney(data.grandTotalDiscount)}</strong>
                    <span class="income-total-unit">ریال</span>
                </div>
                <div class="income-total-card income-total-card-original">
                    <span class="income-total-label">جمع مبلغ اصلی</span>
                    <strong class="income-total-value">${fmtMoney(data.grandTotalPriceAmount)}</strong>
                    <span class="income-total-unit">ریال</span>
                </div>
                <div class="income-total-card income-total-card-count">
                    <span class="income-total-label">تعداد رکورد</span>
                    <strong class="income-total-value">${fmtMoney(data.totalCount)}</strong>
                </div>
            </div>`;
    }

    async function openCreditDetail(creditId) {
        const modalEl = document.getElementById("creditDetailModal");
        const metaEl = document.getElementById("creditDetailMeta");
        const tableWrap = document.getElementById("creditDetailTableWrap");
        const loadingEl = document.getElementById("creditDetailLoading");
        const errorEl = document.getElementById("creditDetailError");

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
        if (detailLinesTable) detailLinesTable.setLoading();

        detailModal.show();

        try {
            const result = await PoolApi.post(detailApiUrl, { creditId });
            if (loadingEl) loadingEl.classList.add("d-none");

            if (!PoolApi.isSuccess(result)) {
                if (detailLinesTable) {
                    detailLinesTable.setError(PoolApi.getMessage(result, "خطا در بارگذاری جزئیات"));
                }
                return;
            }

            const data = result.data || {};
            if (metaEl) {
                metaEl.innerHTML = `
                    <div class="credit-detail-meta-row">
                        <span>شماره تراکنش: <strong>#${fmtMoney(data.creditId)}</strong></span>
                        <span>جمع نهایی: <strong class="text-primary">${fmtMoney(data.totalFinalPrice)} ریال</strong></span>
                    </div>
                    ${data.description ? `<div class="small text-muted mt-1">${dash(data.description)}</div>` : ""}`;
            }

            if (!detailLinesTable && tableWrap) {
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

            if (detailLinesTable) {
                detailLinesTable.setData(data.lines || []);
            }
        } catch {
            if (loadingEl) loadingEl.classList.add("d-none");
            if (detailLinesTable) {
                detailLinesTable.setError("خطا در ارتباط با سرور");
            } else if (errorEl) {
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

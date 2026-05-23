window.IncomeReportUi = (function () {
    const rowColors = [
        { bg: "#f0f9ff", accent: "#0ea5e9" },
        { bg: "#f0fdf4", accent: "#22c55e" },
        { bg: "#fff7ed", accent: "#f97316" },
        { bg: "#faf5ff", accent: "#a855f7" },
        { bg: "#fef2f2", accent: "#ef4444" },
        { bg: "#f8fafc", accent: "#64748b" }
    ];

    function fmtMoney(n) {
        if (n == null) return "—";
        return Number(n).toLocaleString("fa-IR");
    }

    function dash(text) {
        return text ? PoolApi.escapeHtml(text) : "—";
    }

    function rowStyle(i) {
        const c = rowColors[i % rowColors.length];
        return `class="income-data-row" style="background:${c.bg};border-right:4px solid ${c.accent}"`;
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

    function renderSummaryTable(tbody, rows) {
        if (!rows.length) {
            tbody.innerHTML = '<tr><td colspan="10" class="text-center text-muted py-4">رکوردی یافت نشد</td></tr>';
            return;
        }
        tbody.innerHTML = rows.map((r, i) => `
            <tr ${rowStyle(i)}>
                <td><span class="income-row-badge">${i + 1}</span></td>
                <td>${dash(r.serviceName)}</td>
                <td>${dash(r.typeServiceName)}</td>
                <td>${dash(r.bankName)}</td>
                <td>${dash(r.siteName)}</td>
                <td>${dash(r.paidTypeName)}</td>
                <td class="income-money income-money-final">${fmtMoney(r.totalFinalPrice)}</td>
                <td class="income-money income-money-discount">${fmtMoney(r.totalDiscount)}</td>
                <td class="income-money income-money-original">${fmtMoney(r.totalPriceAmount)}</td>
                <td><span class="badge rounded-pill bg-primary-subtle text-primary">${fmtMoney(r.count)}</span></td>
            </tr>`).join("");
    }

    function renderDetailTable(tbody, rows, hideDate) {
        if (!rows.length) {
            const cols = hideDate ? 10 : 11;
            tbody.innerHTML = `<tr><td colspan="${cols}" class="text-center text-muted py-4">رکوردی یافت نشد</td></tr>`;
            return;
        }
        tbody.innerHTML = rows.map((r, i) => `
            <tr ${rowStyle(i)}>
                <td><span class="income-row-badge">${i + 1}</span></td>
                ${hideDate ? "" : `<td>${dash(r.paidDate)}</td>`}
                <td>${dash(r.serviceName)}</td>
                <td>${dash(r.typeServiceName)}</td>
                <td>${dash(r.bankName)}</td>
                <td>${dash(r.siteName)}</td>
                <td>${dash(r.paidTypeName)}</td>
                <td>${dash(r.transactionNumber)}</td>
                <td class="income-money income-money-final">${fmtMoney(r.finalPrice)}</td>
                <td class="income-money income-money-discount">${fmtMoney(r.discount)}</td>
                <td class="income-money income-money-original">${fmtMoney(r.priceAmount)}</td>
            </tr>`).join("");
    }

    return { fmtMoney, renderTotals, renderSummaryTable, renderDetailTable };
})();

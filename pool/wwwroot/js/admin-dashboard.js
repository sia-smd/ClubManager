(function () {
    const url = "/Report/TodayIncome";
    const tbody = document.getElementById("todayIncomeBody");
    const totalsEl = document.getElementById("todayIncomeTotals");
    const footerTotal = document.getElementById("todayIncomeGrandTotal");

    if (!tbody) return;

    async function loadTodayIncome() {
        tbody.innerHTML = '<tr><td colspan="10" class="text-center text-muted py-4">در حال بارگذاری...</td></tr>';
        try {
            const result = await PoolApi.post(url, {});
            if (!PoolApi.isSuccess(result)) {
                tbody.innerHTML = `<tr><td colspan="10" class="text-center text-danger py-4">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</td></tr>`;
                return;
            }
            const data = result.data || {};
            IncomeReportUi.renderSummaryTable(tbody, data.summaryRows || []);
            IncomeReportUi.renderTotals(totalsEl, data, "dashboard");
            if (footerTotal) {
                footerTotal.innerHTML = `<span class="income-grand-total-value">${IncomeReportUi.fmtMoney(data.grandTotalFinalPrice)}</span> <span class="income-grand-total-unit">ریال</span>`;
            }
        } catch {
            tbody.innerHTML = '<tr><td colspan="10" class="text-center text-danger py-4">خطا در بارگذاری گزارش</td></tr>';
        }
    }

    loadTodayIncome();
})();

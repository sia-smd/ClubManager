(function () {
    const url = "/Report/TodayIncome";
    const tableHost = document.getElementById("todayIncomeTable");
    const totalsEl = document.getElementById("todayIncomeTotals");
    const footerTotal = document.getElementById("todayIncomeGrandTotal");

    if (!tableHost) return;

    const table = IncomeReportUi.createIncomeTable(tableHost, IncomeReportUi.detailColumns(true), { pageSize: 10 });

    IncomeReportUi.initCreditDetailModal();

    async function loadTodayIncome() {
        table.setLoading();
        try {
            const result = await PoolApi.post(url, {});
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            const data = result.data || {};
            table.setData(data.detailRows || []);
            IncomeReportUi.renderTotals(totalsEl, data, "dashboard");
            if (footerTotal) {
                footerTotal.innerHTML = `<span class="income-grand-total-value">${IncomeReportUi.fmtMoney(data.grandTotalFinalPrice)}</span> <span class="income-grand-total-unit">ریال</span>`;
            }
        } catch {
            table.setError("خطا در بارگذاری گزارش");
        }
    }

    loadTodayIncome();
})();

(function () {
    const url = "/Credit/MyTodayList";
    const tableHost = document.getElementById("myTodayTable");
    const totalsEl = document.getElementById("myTodayTotals");
    const footerTotal = document.getElementById("myTodayGrandTotal");

    if (!tableHost) return;

    const table = IncomeReportUi.createIncomeTable(
        tableHost,
        IncomeReportUi.detailColumns(true),
        { emptyText: "امروز تراکنشی ثبت نکرده‌اید" }
    );

    async function load() {
        table.setLoading();
        try {
            const result = await PoolApi.post(url, {});
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            const data = result.data ?? result.Data ?? {};
            table.setData(data.detailRows || data.DetailRows || []);
            IncomeReportUi.renderTotals(totalsEl, data, "dashboard");
            if (footerTotal) {
                const grandTotal = data.grandTotalFinalPrice ?? data.GrandTotalFinalPrice ?? 0;
                footerTotal.innerHTML = `<span class="income-grand-total-value">${IncomeReportUi.fmtMoney(grandTotal)}</span> <span class="income-grand-total-unit">ریال</span>`;
            }
        } catch {
            table.setError("خطا در بارگذاری");
        }
    }

    load();
    IncomeReportUi.initCreditDetailModal();
})();

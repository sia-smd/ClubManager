(function () {
    const url = "/Credit/MyTodayList";
    const tbody = document.getElementById("myTodayBody");
    const totalsEl = document.getElementById("myTodayTotals");
    const footerTotal = document.getElementById("myTodayGrandTotal");

    if (!tbody) return;

    async function load() {
        tbody.innerHTML = '<tr><td colspan="10" class="text-center text-muted py-4">در حال بارگذاری...</td></tr>';
        try {
            const result = await PoolApi.post(url, {});
            if (!PoolApi.isSuccess(result)) {
                tbody.innerHTML = `<tr><td colspan="10" class="text-center text-danger py-4">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</td></tr>`;
                return;
            }
            const data = result.data || {};
            const rows = data.detailRows || [];
            if (!rows.length) {
                tbody.innerHTML = '<tr><td colspan="10" class="text-center text-muted py-4">امروز تراکنشی ثبت نکرده‌اید</td></tr>';
            } else {
                IncomeReportUi.renderDetailTable(tbody, rows, true);
            }
            IncomeReportUi.renderTotals(totalsEl, data, "dashboard");
            if (footerTotal) {
                footerTotal.innerHTML = `<span class="income-grand-total-value">${IncomeReportUi.fmtMoney(data.grandTotalFinalPrice)}</span> <span class="income-grand-total-unit">ریال</span>`;
            }
        } catch {
            tbody.innerHTML = '<tr><td colspan="10" class="text-center text-danger py-4">خطا در بارگذاری</td></tr>';
        }
    }

    load();
})();

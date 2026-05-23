(function () {
    const urls = {
        detail: "/Report/IncomeDetail",
        charts: "/Report/IncomeCharts"
    };
    const form = document.getElementById("incomeFilterForm");
    const tbody = document.getElementById("incomeDetailBody");
    const totalsEl = document.getElementById("incomeDetailTotals");
    const fromDisplay = document.getElementById("fromDateDisplay");
    const toDisplay = document.getElementById("toDateDisplay");
    const fromHidden = document.getElementById("fromDate");
    const toHidden = document.getElementById("toDate");

    function initDatePicker(input, hidden, selectedDate) {
        if (!input || typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
        new mds.MdsPersianDateTimePicker(input, {
            targetTextSelector: "#" + input.id,
            targetDateSelector: "#" + hidden.id,
            selectedDate: selectedDate,
            textFormat: "yyyy/MM/dd",
            dateFormat: "yyyy/MM/dd",
            persianNumber: true
        });
    }

    const today = new Date();
    const monthAgo = new Date(today);
    monthAgo.setDate(monthAgo.getDate() - 30);

    initDatePicker(fromDisplay, fromHidden, monthAgo);
    initDatePicker(toDisplay, toHidden, today);

    function getDatePayload() {
        return {
            fromDate: fromHidden.value || fromDisplay.value,
            toDate: toHidden.value || toDisplay.value
        };
    }

    async function loadCharts() {
        if (typeof AmCharts === "undefined" || !window.IncomeCharts) return;
        try {
            const result = await PoolApi.post(urls.charts, getDatePayload());
            if (!PoolApi.isSuccess(result)) return;
            const data = result.data || {};
            IncomeCharts.renderDailyIncomeChart("dailyIncomeChart", data.dailyIncome || []);
            IncomeCharts.renderTypeServiceChart("typeServiceChart", data.typeServiceSales || []);
        } catch {
            document.getElementById("dailyIncomeChart").innerHTML = '<div class="chart-empty text-danger">خطا در بارگذاری نمودار</div>';
            document.getElementById("typeServiceChart").innerHTML = '<div class="chart-empty text-danger">خطا در بارگذاری نمودار</div>';
        }
    }

    async function loadReport() {
        tbody.innerHTML = '<tr><td colspan="11" class="text-center text-muted py-4">در حال بارگذاری...</td></tr>';
        totalsEl.innerHTML = "";

        try {
            const result = await PoolApi.post(urls.detail, getDatePayload());
            if (!PoolApi.isSuccess(result)) {
                tbody.innerHTML = `<tr><td colspan="11" class="text-center text-danger py-4">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</td></tr>`;
                return;
            }
            const data = result.data || {};
            IncomeReportUi.renderTotals(totalsEl, data);
            IncomeReportUi.renderDetailTable(tbody, data.detailRows || []);
            await loadCharts();
        } catch {
            tbody.innerHTML = '<tr><td colspan="11" class="text-center text-danger py-4">خطا در بارگذاری گزارش</td></tr>';
        }
    }

    form.addEventListener("submit", function (e) {
        e.preventDefault();
        loadReport();
    });

    function start() {
        loadReport();
    }

    if (typeof AmCharts !== "undefined") {
        AmCharts.ready(start);
    } else {
        start();
    }
})();

(function () {
    "use strict";

    const urls = { list: "/MyStorePurchases/List" };

    function money(v) {
        return PoolApi.formatMoney(v);
    }

    function linesSummary(lines) {
        if (!lines || !lines.length) return "—";
        return lines.map((l) => {
            const unit = l.unit ? ` ${l.unit}` : "";
            return `${l.itemName} ×${l.quantity}${unit}`;
        }).join("، ");
    }

    function renderLinesDetail(lines) {
        if (!lines || !lines.length) return "";
        return `<ul class="mb-0 ps-3 small text-muted">${lines.map((l) => {
            const unit = l.unit ? ` (${PoolApi.escapeHtml(l.unit)})` : "";
            return `<li>${PoolApi.escapeHtml(l.itemName)}${unit} — ${l.quantity} × ${money(l.unitPrice)} = ${money(l.lineTotal)} ریال</li>`;
        }).join("")}</ul>`;
    }

    function renderTable(rows) {
        const body = rows.map((row) => `<tr>
            <td>${PoolApi.formatDate(row.paidDate || row.createDate)}</td>
            <td>${PoolApi.escapeHtml(linesSummary(row.lines))}</td>
            <td>${money(row.totalFinalPrice)} ریال</td>
            <td>${PoolApi.escapeHtml(row.paidTypeName || "—")}</td>
        </tr>`).join("");

        return `<div class="admin-card shadow-sm my-debt-payments-table-card">
            <div class="table-responsive my-debt-payments-desktop">
                <table class="table table-hover admin-table mb-0 pool-table">
                    <thead>
                        <tr>
                            <th>تاریخ</th>
                            <th>کالاها</th>
                            <th>مبلغ</th>
                            <th>روش پرداخت</th>
                        </tr>
                    </thead>
                    <tbody>${body}</tbody>
                </table>
            </div>
            <div class="my-debt-payments-cards">${rows.map(renderCard).join("")}</div>
        </div>`;
    }

    function renderCard(row) {
        return `<article class="my-class-card">
            <div class="my-class-card-head">
                <h3 class="my-class-card-title">${PoolApi.formatDate(row.paidDate || row.createDate)}</h3>
                <span class="badge bg-primary">${money(row.totalFinalPrice)} ریال</span>
            </div>
            <div class="my-class-card-grid">
                <div class="my-class-kv"><span>روش پرداخت</span><span>${PoolApi.escapeHtml(row.paidTypeName || "—")}</span></div>
            </div>
            <div class="mt-2">${renderLinesDetail(row.lines)}</div>
        </article>`;
    }

    async function loadList() {
        const host = document.getElementById("myStorePurchasesList");
        if (!host) return;
        host.innerHTML = `<div class="text-center text-muted py-5"><span class="spinner-border spinner-border-sm"></span> در حال بارگذاری...</div>`;
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                host.innerHTML = `<div class="alert alert-danger">${PoolApi.escapeHtml(PoolApi.getMessage(result, "خطا در بارگذاری"))}</div>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                host.innerHTML = `<div class="admin-card shadow-sm p-4 text-center text-muted">هنوز خریدی از فروشگاه برای شما ثبت نشده است.</div>`;
                return;
            }
            host.innerHTML = renderTable(rows);
        } catch {
            host.innerHTML = `<div class="alert alert-danger">خطا در ارتباط با سرور</div>`;
        }
    }

    loadList();
})();

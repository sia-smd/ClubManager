(function () {
    "use strict";

    const urls = { list: "/MyDebtPayments/List" };

    function money(v) {
        return PoolApi.formatMoney(v);
    }

    function statusBadge(status, farsi) {
        const cls = status === "Pending" ? "warning text-dark" : status === "Approved" ? "success" : "secondary";
        return `<span class="badge bg-${cls}">${PoolApi.escapeHtml(farsi || status || "")}</span>`;
    }

    function receiptButton(path, id) {
        if (!path) return "—";
        const href = PoolApi.escapeHtml(path);
        const ext = path.includes(".") ? path.substring(path.lastIndexOf(".")) : ".jpg";
        return `<a class="btn btn-sm btn-outline-secondary"
            href="${href}"
            download="receipt-${id}${ext}"
            title="دانلود رسید">
            <i class="bi bi-download" aria-hidden="true"></i>
            دانلود رسید
        </a>`;
    }

    function renderTable(rows) {
        const body = rows.map((row) => `<tr>
            <td>${PoolApi.escapeHtml(row.serviceName || "—")}</td>
            <td>${money(row.amount)} ریال</td>
            <td>${row.debtAtSubmit > 0 ? money(row.debtAtSubmit) + " ریال" : "—"}</td>
            <td>${PoolApi.formatDate(row.createDate)}</td>
            <td>${statusBadge(row.status, row.statusFarsi)}</td>
            <td>${row.reviewedAt ? PoolApi.formatDate(row.reviewedAt) : "—"}</td>
            <td>${receiptButton(row.receiptImagePath, row.id)}</td>
        </tr>`).join("");

        return `<div class="admin-card shadow-sm my-debt-payments-table-card">
            <div class="table-responsive my-debt-payments-desktop">
                <table class="table table-hover admin-table mb-0 pool-table">
                    <thead>
                        <tr>
                            <th>کلاس</th>
                            <th>مبلغ</th>
                            <th>بدهی لحظه ثبت</th>
                            <th>تاریخ ثبت</th>
                            <th>وضعیت</th>
                            <th>تاریخ بررسی</th>
                            <th>رسید</th>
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
                <h3 class="my-class-card-title">${PoolApi.escapeHtml(row.serviceName || "")}</h3>
                ${statusBadge(row.status, row.statusFarsi)}
            </div>
            <div class="my-class-card-grid">
                <div class="my-class-kv"><span>مبلغ</span><span>${money(row.amount)} ریال</span></div>
                <div class="my-class-kv"><span>بدهی لحظه ثبت</span><span>${row.debtAtSubmit > 0 ? money(row.debtAtSubmit) + " ریال" : "—"}</span></div>
                <div class="my-class-kv"><span>تاریخ ثبت</span><span>${PoolApi.formatDate(row.createDate)}</span></div>
                <div class="my-class-kv"><span>تاریخ بررسی</span><span>${row.reviewedAt ? PoolApi.formatDate(row.reviewedAt) : "—"}</span></div>
            </div>
            ${row.reviewNote ? `<div class="small text-muted mt-2">یادداشت: ${PoolApi.escapeHtml(row.reviewNote)}</div>` : ""}
            <div class="my-class-card-actions">${receiptButton(row.receiptImagePath, row.id)}</div>
        </article>`;
    }

    async function loadList() {
        const host = document.getElementById("myDebtPaymentsList");
        host.innerHTML = `<div class="text-center text-muted py-5"><span class="spinner-border spinner-border-sm"></span> در حال بارگذاری...</div>`;
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                host.innerHTML = `<div class="alert alert-danger">${PoolApi.escapeHtml(PoolApi.getMessage(result, "خطا"))}</div>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                host.innerHTML = `<div class="admin-card shadow-sm text-center text-muted py-5">هنوز درخواست پرداختی ثبت نکرده‌اید</div>`;
                return;
            }
            host.innerHTML = renderTable(rows);
        } catch {
            host.innerHTML = `<div class="alert alert-danger">خطا در ارتباط با سرور</div>`;
        }
    }

    document.addEventListener("DOMContentLoaded", loadList);
})();

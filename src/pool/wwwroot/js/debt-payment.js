(function () {
    "use strict";

    const urls = {
        list: "/DebtPayment/List",
        approve: "/DebtPayment/Approve",
        reject: "/DebtPayment/Reject"
    };

    let searchTimer = null;

    function money(v) {
        return PoolApi.formatMoney(v);
    }

    function statusBadge(status, farsi) {
        const cls = status === "Pending" ? "warning text-dark" : status === "Approved" ? "success" : "secondary";
        return `<span class="badge bg-${cls}">${PoolApi.escapeHtml(farsi || status || "")}</span>`;
    }

    function receiptButton(path, id, fullWidth) {
        if (!path) return "—";
        const href = PoolApi.escapeHtml(path);
        const ext = path.includes(".") ? path.substring(path.lastIndexOf(".")) : ".jpg";
        const w = fullWidth ? " w-100" : "";
        return `<a class="btn btn-sm btn-outline-secondary${w}"
            href="${href}"
            download="receipt-${id}${ext}"
            title="دانلود رسید">
            <i class="bi bi-download" aria-hidden="true"></i>
            دانلود رسید
        </a>`;
    }

    function actionsCell(row, fullWidth) {
        if (row.status !== "Pending") {
            const who = row.reviewedByName ? PoolApi.escapeHtml(row.reviewedByName) : "—";
            return `<span class="small text-muted">بررسی: ${who}</span>`;
        }
        const w = fullWidth ? " w-100" : "";
        return `<div class="d-flex flex-column gap-2${fullWidth ? "" : " flex-lg-row flex-wrap"}">
            <button type="button" class="btn btn-success btn-sm btn-debt-approve${w}" data-id="${row.id}">
                <i class="bi bi-check2-circle"></i> تأیید
            </button>
            <button type="button" class="btn btn-outline-danger btn-sm btn-debt-reject${w}" data-id="${row.id}">
                <i class="bi bi-x-circle"></i> رد
            </button>
        </div>`;
    }

    function renderCard(row) {
        const pending = row.status === "Pending";
        return `<article class="debt-req-card${pending ? " is-pending" : ""}">
            <div class="debt-req-head">
                <div class="min-w-0">
                    <div class="debt-req-name">${PoolApi.escapeHtml(row.memberName)}</div>
                    <div class="small text-muted">${PoolApi.escapeHtml(row.mobile || "—")}</div>
                    <div class="small fw-semibold mt-1">${PoolApi.escapeHtml(row.serviceName || "—")}</div>
                </div>
                ${statusBadge(row.status, row.statusFarsi)}
            </div>
            <div class="debt-req-grid debt-req-grid-mobile">
                <div class="my-class-kv"><span>مبلغ درخواست</span><span>${money(row.amount)} ریال</span></div>
                <div class="my-class-kv"><span>بدهی لحظه ثبت</span><span class="text-danger">${row.debtAtSubmit > 0 ? money(row.debtAtSubmit) + " ریال" : "—"}</span></div>
                <div class="my-class-kv"><span>تاریخ</span><span>${PoolApi.formatDate(row.createDate)}</span></div>
            </div>
            <div class="debt-req-card-footer">
                ${receiptButton(row.receiptImagePath, row.id, true)}
                ${actionsCell(row, true)}
            </div>
        </article>`;
    }

    function renderTable(rows) {
        const body = rows.map((row) => `<tr>
            <td>
                <div class="fw-semibold">${PoolApi.escapeHtml(row.memberName)}</div>
                <div class="small text-muted">${PoolApi.escapeHtml(row.mobile || "—")}</div>
            </td>
            <td>${PoolApi.escapeHtml(row.serviceName || "—")}</td>
            <td>${money(row.amount)}</td>
            <td class="text-danger">${row.debtAtSubmit > 0 ? money(row.debtAtSubmit) : "—"}</td>
            <td>${PoolApi.formatDate(row.createDate)}</td>
            <td>${statusBadge(row.status, row.statusFarsi)}</td>
            <td>${receiptButton(row.receiptImagePath, row.id, false)}</td>
            <td>${actionsCell(row, false)}</td>
        </tr>`).join("");

        return `<div class="table-responsive debt-payment-desktop">
            <table class="table table-hover admin-table mb-0 pool-table">
                <thead>
                    <tr>
                        <th>عضو</th>
                        <th>کلاس</th>
                        <th>مبلغ درخواست</th>
                        <th>بدهی لحظه ثبت</th>
                        <th>تاریخ</th>
                        <th>وضعیت</th>
                        <th>رسید</th>
                        <th>عملیات</th>
                    </tr>
                </thead>
                <tbody>${body}</tbody>
            </table>
        </div>`;
    }

    function renderList(rows) {
        if (!rows.length) {
            return `<div class="text-center text-muted py-5">درخواستی با این فیلتر یافت نشد</div>`;
        }
        return `${renderTable(rows)}<div class="debt-payment-cards">${rows.map(renderCard).join("")}</div>`;
    }

    function getFilters() {
        const classVal = document.getElementById("debtFilterClass").value;
        return {
            status: document.getElementById("debtFilterStatus").value || "Pending",
            memberSearch: document.getElementById("debtFilterSearch").value.trim() || null,
            companyServiceId: classVal ? parseInt(classVal, 10) : null
        };
    }

    function updateFilterSummary() {
        const parts = [];
        const search = document.getElementById("debtFilterSearch").value.trim();
        const status = document.getElementById("debtFilterStatus");
        const cls = document.getElementById("debtFilterClass");
        if (search) parts.push("جستجو");
        if (status.value !== "Pending") parts.push(status.options[status.selectedIndex].text);
        if (cls.value) parts.push(cls.options[cls.selectedIndex].text);
        const el = document.getElementById("debtFilterSummary");
        if (el) el.textContent = parts.length ? `(${parts.join(" · ")})` : "";
    }

    function populateClassFilter(classes, selectedId) {
        const sel = document.getElementById("debtFilterClass");
        const current = selectedId || sel.value;
        sel.innerHTML = `<option value="">همه کلاس‌ها</option>` +
            (classes || []).map((c) =>
                `<option value="${c.id}">${PoolApi.escapeHtml(c.name)}</option>`
            ).join("");
        if (current) sel.value = String(current);
    }

    function setResultCount(count) {
        const el = document.getElementById("debtResultCount");
        if (el) el.textContent = count > 0 ? `${money(count)} مورد` : "موردی یافت نشد";
    }

    function clearFilters() {
        document.getElementById("debtFilterSearch").value = "";
        document.getElementById("debtFilterStatus").value = "Pending";
        document.getElementById("debtFilterClass").value = "";
        updateFilterSummary();
        loadList();
    }

    async function loadList() {
        const host = document.getElementById("debtPaymentList");
        host.innerHTML = `<div class="text-center text-muted py-5"><span class="spinner-border spinner-border-sm"></span> در حال بارگذاری...</div>`;
        updateFilterSummary();
        try {
            const filters = getFilters();
            const result = await PoolApi.post(urls.list, filters);
            if (!PoolApi.isSuccess(result)) {
                host.innerHTML = `<div class="alert alert-danger">${PoolApi.escapeHtml(PoolApi.getMessage(result, "خطا"))}</div>`;
                return;
            }
            const data = result.data || {};
            const rows = data.items || data.Items || [];
            populateClassFilter(data.classes || data.Classes || [], filters.companyServiceId);
            setResultCount(rows.length);
            host.innerHTML = `<div class="admin-card shadow-sm debt-payment-list-card p-0">${renderList(rows)}</div>`;
        } catch {
            host.innerHTML = `<div class="alert alert-danger">خطا در ارتباط با سرور</div>`;
        }
    }

    async function review(url, id, confirmOpts) {
        const ok = await (window.PoolDialog?.confirm(confirmOpts) ?? Promise.resolve(true));
        if (!ok) return;

        const result = await PoolApi.post(url, { requestId: id, reviewNote: null });
        if (!PoolApi.isSuccess(result)) {
            await (window.PoolDialog?.alert({
                title: "خطا",
                message: PoolApi.getMessage(result, "عملیات ناموفق بود"),
                variant: "danger"
            }) ?? Promise.resolve());
            return;
        }
        await (window.PoolDialog?.alert({
            title: "موفق",
            message: PoolApi.getMessage(result, "انجام شد"),
            variant: "success"
        }) ?? Promise.resolve());
        await loadList();
    }

    document.addEventListener("DOMContentLoaded", () => {
        loadList();

        document.getElementById("debtFilterApply").addEventListener("click", loadList);
        document.getElementById("debtFilterReload").addEventListener("click", loadList);
        document.getElementById("debtFilterClear").addEventListener("click", clearFilters);
        document.getElementById("debtFilterStatus").addEventListener("change", loadList);
        document.getElementById("debtFilterClass").addEventListener("change", loadList);

        document.getElementById("debtFilterSearch").addEventListener("input", () => {
            clearTimeout(searchTimer);
            searchTimer = setTimeout(loadList, 450);
        });

        document.getElementById("debtPaymentList").addEventListener("click", async (e) => {
            const approve = e.target.closest(".btn-debt-approve");
            if (approve) {
                await review(urls.approve, parseInt(approve.dataset.id, 10), {
                    title: "تأیید پرداخت",
                    message: "با تأیید، مبلغ در حساب عضو ثبت می‌شود و از بدهی کم می‌شود.",
                    confirmText: "تأیید و ثبت",
                    cancelText: "انصراف",
                    variant: "success"
                });
                return;
            }

            const reject = e.target.closest(".btn-debt-reject");
            if (reject) {
                await review(urls.reject, parseInt(reject.dataset.id, 10), {
                    title: "رد درخواست",
                    message: "این درخواست رد شود؟ مبلغ در حساب عضو ثبت نخواهد شد.",
                    confirmText: "رد کردن",
                    cancelText: "انصراف",
                    variant: "danger"
                });
            }
        });
    });
})();

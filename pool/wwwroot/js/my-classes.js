(function () {
    "use strict";

    const urls = {
        list: "/MyClasses/List",
        detail: "/MyClasses/Detail",
        payDebt: "/MyClasses/PayDebt"
    };

    let payDebtModal;
    let rows = [];

    function money(v) {
        return PoolApi.formatMoney(v);
    }

    function statusBadge(status, isDebtor, debtAmount, hasPending) {
        const parts = [];
        if (hasPending) {
            parts.push(`<span class="badge bg-warning text-dark">در انتظار تأیید پرداخت</span>`);
        } else if (isDebtor) {
            parts.push(`<span class="badge bg-danger">بدهکار ${money(debtAmount)}</span>`);
        }
        const cls = status === "فعال" ? "success" : status === "پایان‌یافته" ? "secondary" : "danger";
        parts.push(`<span class="badge bg-${cls}">${PoolApi.escapeHtml(status || "")}</span>`);
        return parts.join(" ");
    }

    function scheduleText(row) {
        if (row.isOpenAccess) return PoolApi.escapeHtml(row.daysLabel || "—");
        const time = row.endTime ? `${row.startTime} – ${row.endTime}` : (row.startTime || "");
        return `${PoolApi.escapeHtml(row.daysLabel || "—")}${time ? `<br><span class="text-muted small">${PoolApi.escapeHtml(time)}</span>` : ""}`;
    }

    function sessionsText(row) {
        if (row.isOpenAccess) {
            return `${PoolApi.formatDate(row.membershipStart)} تا ${PoolApi.formatDate(row.membershipEnd)}`;
        }
        return `${row.attendedSessions} / ${row.sessionsBuy} (باقی: ${row.sessionsLeft})`;
    }

    function payDebtButton(row, extraClass) {
        if (!row.isDebtor || row.hasPendingDebtPayment) return "";
        const name = PoolApi.escapeHtml(row.serviceName || "").replace(/"/g, "&quot;");
        return `<button type="button"
            class="btn btn-success btn-pay-debt-cta ${extraClass || ""}"
            data-id="${row.userCompanyServiceId}"
            data-name="${name}"
            data-debt="${row.debtAmount}">
            <i class="bi bi-cash-coin" aria-hidden="true"></i>
            پرداخت بدهی
        </button>`;
    }

    function detailButton(row, extraClass) {
        const name = PoolApi.escapeHtml(row.serviceName || "").replace(/"/g, "&quot;");
        const teachers = PoolApi.escapeHtml(row.teachers || "").replace(/"/g, "&quot;");
        const schedule = PoolApi.escapeHtml(row.daysLabel || "").replace(/"/g, "&quot;");
        return `<button type="button"
            class="btn btn-outline-primary btn-my-class-detail ${extraClass || "btn-sm"}"
            data-id="${row.userCompanyServiceId}"
            data-name="${name}"
            data-teachers="${teachers}"
            data-schedule="${schedule}">
            <i class="bi bi-clipboard-check" aria-hidden="true"></i>
            جزئیات
        </button>`;
    }

    function moneyCell(row) {
        let html = money(row.finalPrice);
        if (row.hasPendingDebtPayment) {
            html += `<div class="small text-warning fw-semibold mt-1">درخواست پرداخت ${money(row.pendingDebtAmount)} ریال در انتظار تأیید</div>`;
        } else if (row.isDebtor) {
            html += `<div class="small text-danger fw-semibold mt-1">بدهی: ${money(row.debtAmount)} ریال</div>`;
        }
        return html;
    }

    function actionsCell(row) {
        const pay = payDebtButton(row, "btn-sm");
        if (!pay) return detailButton(row);
        return `<div class="d-inline-flex flex-wrap gap-1 align-items-center my-classes-actions">
            ${pay}
            ${detailButton(row)}
        </div>`;
    }

    function renderCard(row) {
        let debtBlock = "";
        if (row.hasPendingDebtPayment) {
            debtBlock = `<div class="my-class-card-pending">درخواست پرداخت <strong>${money(row.pendingDebtAmount)} ریال</strong> ثبت شده و منتظر تأیید باشگاه است.</div>`;
        } else if (row.isDebtor) {
            debtBlock = `<div class="my-class-card-debt">بدهی: <strong>${money(row.debtAmount)} ریال</strong></div>`;
        }

        const pay = payDebtButton(row, "btn-sm");
        const actions = pay ? `${pay}${detailButton(row)}` : detailButton(row);

        return `<article class="my-class-card${row.isDebtor || row.hasPendingDebtPayment ? " is-debtor" : ""}">
            <div class="my-class-card-head">
                <div>
                    <h3 class="my-class-card-title">${PoolApi.escapeHtml(row.serviceName || "")}</h3>
                    <div class="my-class-card-badges">${statusBadge(row.status, row.isDebtor, row.debtAmount, row.hasPendingDebtPayment)}</div>
                </div>
            </div>
            <div class="my-class-card-grid">
                <div class="my-class-kv">
                    <span>زمان‌بندی</span>
                    <span>${scheduleText(row)}</span>
                </div>
                <div class="my-class-kv">
                    <span>مربی</span>
                    <span>${PoolApi.escapeHtml(row.teachers || "—")}</span>
                </div>
                <div class="my-class-kv">
                    <span>${row.isOpenAccess ? "عضویت" : "جلسات"}</span>
                    <span>${sessionsText(row)}</span>
                </div>
                <div class="my-class-kv">
                    <span>مبلغ</span>
                    <span>${money(row.finalPrice)} ریال</span>
                </div>
            </div>
            ${debtBlock}
            <div class="my-class-card-actions">${actions}</div>
        </article>`;
    }

    function renderDesktopTable(list) {
        const body = list.map((row) => `<tr>
            <td><strong>${PoolApi.escapeHtml(row.serviceName || "")}</strong></td>
            <td>${scheduleText(row)}</td>
            <td>${PoolApi.escapeHtml(row.teachers || "—")}</td>
            <td>${statusBadge(row.status, row.isDebtor, row.debtAmount, row.hasPendingDebtPayment)}</td>
            <td>${sessionsText(row)}</td>
            <td>${moneyCell(row)}</td>
            <td>${actionsCell(row)}</td>
        </tr>`).join("");

        return `<div class="table-responsive my-classes-desktop">
            <table class="table table-hover admin-table mb-0 pool-table">
                <thead>
                    <tr>
                        <th>کلاس</th>
                        <th>زمان‌بندی</th>
                        <th>مربی</th>
                        <th>وضعیت</th>
                        <th>جلسات / عضویت</th>
                        <th>مبلغ</th>
                        <th>عملیات</th>
                    </tr>
                </thead>
                <tbody>${body}</tbody>
            </table>
        </div>`;
    }

    function setLoading() {
        document.getElementById("myClassesList").innerHTML =
            `<div class="text-center text-muted py-5"><span class="spinner-border spinner-border-sm"></span> در حال بارگذاری...</div>`;
    }

    function setError(message) {
        document.getElementById("myClassesList").innerHTML =
            `<div class="alert alert-danger m-3 mb-3">${PoolApi.escapeHtml(message)}</div>`;
    }

    function setEmpty(message) {
        document.getElementById("myClassesList").innerHTML =
            `<div class="text-center text-muted py-5">${PoolApi.escapeHtml(message)}</div>`;
    }

    function renderList(list) {
        if (!list.length) {
            setEmpty("هنوز در کلاسی ثبت‌نام نشده‌اید");
            return;
        }

        const cards = `<div class="my-classes-cards">${list.map(renderCard).join("")}</div>`;
        const desktop = renderDesktopTable(list);
        document.getElementById("myClassesList").innerHTML = desktop + cards;
    }

    async function loadClasses() {
        setLoading();
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                setError(PoolApi.getMessage(result, "خطا در بارگذاری کلاس‌ها"));
                return;
            }
            rows = result.data || [];
            renderList(rows);
        } catch {
            setError("خطا در ارتباط با سرور");
        }
    }

    function infoRow(label, value) {
        return `<div class="d-flex justify-content-between border-bottom py-2"><span class="text-muted">${label}</span><span>${value || "—"}</span></div>`;
    }

    function renderDetail(data, meta) {
        const s = data.student || {};
        const p = data.payment;
        const sessions = data.sessions || [];
        const isOpenAccess = s.isOpenAccess;
        const isDebtor = !!(p?.isDebtor || s.isDebtor);
        const debtAmount = p?.debtAmount || s.debtAmount || 0;
        const enrollmentId = s.userCompanyServiceId || meta.id;
        const listRow = rows.find((r) => r.userCompanyServiceId === enrollmentId);
        const hasPending = !!(meta.hasPending || listRow?.hasPendingDebtPayment);
        const pendingAmount = meta.pendingAmount || listRow?.pendingDebtAmount || 0;

        let html = `<div class="mb-3"><h6 class="fw-bold">${PoolApi.escapeHtml(meta.name || "")}</h6>${statusBadge(s.status || "", isDebtor, debtAmount, hasPending)}</div>`;
        html += infoRow("زمان‌بندی", PoolApi.escapeHtml(meta.schedule || "—"));
        html += infoRow("مربی", PoolApi.escapeHtml(meta.teachers || "—"));

        if (!isOpenAccess) {
            html += infoRow("جلسات خریداری", `${s.sessionsBuy ?? 0}`);
            html += infoRow("حضور ثبت‌شده", `${s.attendedSessions ?? 0}`);
            html += infoRow("جلسات باقی‌مانده", `${s.sessionsLeft ?? 0}`);
        } else {
            html += infoRow("شروع عضویت", PoolApi.formatDate(s.membershipStart));
            html += infoRow("پایان عضویت", PoolApi.formatDate(s.membershipEnd));
            html += infoRow("حضور ثبت‌شده", `${s.attendedSessions ?? 0}`);
        }

        if (p) {
            html += `<hr><h6 class="fw-semibold mt-3">اطلاعات پرداخت</h6>`;
            html += infoRow("مبلغ دوره", money(p.finalPrice));
            html += infoRow("مبلغ پرداختی", money(p.paidAmount));
            if (p.isDebtor) {
                html += infoRow("بدهی شما", `<span class="text-danger fw-semibold">${money(p.debtAmount)}</span>`);
            }
            html += infoRow("تاریخ پرداخت", PoolApi.formatDate(p.paidDate));
            html += infoRow("روش پرداخت", PoolApi.escapeHtml(p.paidTypeName || "—"));
            html += infoRow("بانک", PoolApi.escapeHtml(p.bankName || "—"));
        } else if (s.finalPrice) {
            html += `<hr><h6 class="fw-semibold mt-3">اطلاعات پرداخت</h6>`;
            html += infoRow("مبلغ ثبت‌نام", money(s.finalPrice));
            if (s.isDebtor) {
                html += infoRow("بدهی شما", `<span class="text-danger fw-semibold">${money(s.debtAmount)}</span>`);
            }
            html += infoRow("تاریخ پرداخت", PoolApi.formatDate(s.paidDate));
        }

        if (hasPending) {
            html += `<div class="alert alert-warning mt-3 mb-0">
                درخواست پرداخت بدهی به مبلغ <strong>${money(pendingAmount)} ریال</strong> ثبت شده و پس از تأیید باشگاه در حساب شما اعمال می‌شود.
            </div>`;
        } else if (isDebtor && enrollmentId) {
            html += `<div class="alert alert-danger d-flex flex-column gap-2 mt-3 mb-0">
                <div>
                    <div class="fw-bold">شما برای این دوره بدهکار هستید</div>
                    <div>مبلغ بدهی: <strong>${money(debtAmount)} ریال</strong></div>
                </div>
                <button type="button" class="btn btn-success btn-pay-debt-cta w-100"
                    data-id="${enrollmentId}"
                    data-name="${PoolApi.escapeHtml(meta.name || "").replace(/"/g, "&quot;")}"
                    data-debt="${debtAmount}">
                    <i class="bi bi-cash-coin"></i> الان بدهی‌ام را پرداخت می‌کنم
                </button>
            </div>`;
        }

        const sessionTitle = isOpenAccess ? "سوابق ورود و حضور" : "لیست جلسات و حضور";
        html += `<hr><h6 class="fw-semibold mt-3">${sessionTitle}</h6>`;

        if (sessions.length > 0) {
            html += `<div class="my-class-session-list">`;
            sessions.forEach((sess) => {
                const attended = sess.isAttended
                    ? `<span class="badge bg-success">حاضر</span>`
                    : `<span class="badge bg-light text-muted">غایب</span>`;
                const dateCol = isOpenAccess
                    ? PoolApi.formatDate(sess.attendedAt || sess.scheduledDate)
                    : PoolApi.formatDate(sess.scheduledDate);
                const time = `${sess.startTime || "—"}${sess.endTime ? " – " + sess.endTime : ""}`;
                html += `<div class="my-class-session-item">
                    <div>
                        <div class="fw-semibold">جلسه ${sess.sessionNumber}</div>
                        <div class="small text-muted">${dateCol} · ${time}</div>
                    </div>
                    ${attended}
                </div>`;
            });
            html += `</div>`;
        } else {
            html += `<p class="text-muted small mb-0">${isOpenAccess ? "هنوز ورودی ثبت نشده" : "جلسه‌ای ثبت نشده"}</p>`;
        }

        return html;
    }

    async function openDetail(id, meta) {
        document.getElementById("myClassDetailTitle").textContent = meta.name || "جزئیات کلاس";
        document.getElementById("myClassDetailBody").innerHTML =
            `<div class="text-center py-4 text-muted"><span class="spinner-border spinner-border-sm"></span> در حال بارگذاری...</div>`;
        bootstrap.Modal.getOrCreateInstance(document.getElementById("myClassDetailModal")).show();

        try {
            const result = await PoolApi.post(urls.detail, { userCompanyServiceId: id });
            if (!PoolApi.isSuccess(result)) {
                document.getElementById("myClassDetailBody").innerHTML =
                    `<div class="alert alert-danger mb-0">${PoolApi.escapeHtml(PoolApi.getMessage(result, "خطا در بارگذاری جزئیات"))}</div>`;
                return;
            }
            document.getElementById("myClassDetailBody").innerHTML = renderDetail(result.data || {}, { ...meta, id });
        } catch {
            document.getElementById("myClassDetailBody").innerHTML =
                `<div class="alert alert-danger mb-0">خطا در ارتباط با سرور</div>`;
        }
    }

    function openPayDebt(id, name, debtAmount) {
        const alertEl = document.getElementById("payDebtAlert");
        PoolApi.hideAlert(alertEl);
        document.getElementById("payDebtEnrollmentId").value = String(id);
        document.getElementById("payDebtServiceName").textContent = name || "—";
        document.getElementById("payDebtCurrent").textContent = `${money(debtAmount)} ریال`;
        document.getElementById("payDebtAmount").value = PoolApi.formatMoney(debtAmount, { forInput: true, showZero: true });
        document.getElementById("payDebtReceipt").value = "";
        if (window.PoolFileUpload) PoolFileUpload.reset("payDebtReceipt");
        document.getElementById("payDebtForm").dataset.maxDebt = String(debtAmount || 0);

        const detailModal = bootstrap.Modal.getInstance(document.getElementById("myClassDetailModal"));
        if (detailModal) detailModal.hide();

        payDebtModal.show();
    }

    async function submitPayDebt(e) {
        e.preventDefault();
        const alertEl = document.getElementById("payDebtAlert");
        PoolApi.hideAlert(alertEl);

        const enrollmentId = parseInt(document.getElementById("payDebtEnrollmentId").value, 10);
        const amount = PoolApi.parseMoney(document.getElementById("payDebtAmount").value);
        const maxDebt = parseInt(document.getElementById("payDebtForm").dataset.maxDebt || "0", 10);
        const receiptInput = document.getElementById("payDebtReceipt");
        const receipt = receiptInput?.files?.[0];
        const submitBtn = document.getElementById("payDebtSubmit");

        if (!(enrollmentId > 0)) {
            PoolApi.showAlert(alertEl, "شناسه کلاس نامعتبر است");
            return;
        }
        if (!(amount > 0)) {
            PoolApi.showAlert(alertEl, "مبلغ پرداختی را وارد کنید");
            return;
        }
        if (maxDebt > 0 && amount > maxDebt) {
            PoolApi.showAlert(alertEl, "مبلغ پرداختی نمی‌تواند بیشتر از بدهی باشد");
            return;
        }
        if (!receipt) {
            PoolApi.showAlert(alertEl, "عکس رسید را انتخاب کنید");
            return;
        }

        const formData = new FormData();
        formData.append("userCompanyServiceId", String(enrollmentId));
        formData.append("amount", String(amount));
        formData.append("receipt", receipt);

        submitBtn.disabled = true;
        try {
            const result = await PoolApi.postForm(urls.payDebt, formData);
            if (!PoolApi.isSuccess(result)) {
                PoolApi.showAlert(alertEl, PoolApi.getMessage(result, "ثبت پرداخت ناموفق بود"));
                return;
            }

            payDebtModal.hide();
            await (window.PoolDialog?.alert({
                title: "درخواست ثبت شد",
                message: PoolApi.getMessage(
                    result,
                    "درخواست پرداخت بدهی ثبت شد و پس از تأیید باشگاه در حساب شما اعمال می‌شود."
                ),
                variant: "success"
            }) ?? Promise.resolve());
            await loadClasses();
        } catch {
            PoolApi.showAlert(alertEl, "خطا در ارتباط با سرور");
        } finally {
            submitBtn.disabled = false;
        }
    }

    document.addEventListener("DOMContentLoaded", () => {
        loadClasses();
        payDebtModal = bootstrap.Modal.getOrCreateInstance(document.getElementById("payDebtModal"));
        PoolApi.bindMoneyInput(document.getElementById("payDebtAmount"));

        document.getElementById("myClassesList").addEventListener("click", (e) => {
            const detailBtn = e.target.closest(".btn-my-class-detail");
            if (detailBtn) {
                const id = parseInt(detailBtn.dataset.id, 10);
                if (id > 0) {
                    openDetail(id, {
                        name: detailBtn.dataset.name || "",
                        teachers: detailBtn.dataset.teachers || "",
                        schedule: detailBtn.dataset.schedule || ""
                    });
                }
                return;
            }

            const payBtn = e.target.closest(".btn-pay-debt-cta");
            if (payBtn) {
                const id = parseInt(payBtn.dataset.id, 10);
                if (id > 0) {
                    openPayDebt(id, payBtn.dataset.name || "", parseInt(payBtn.dataset.debt || "0", 10));
                }
            }
        });

        document.getElementById("myClassDetailBody").addEventListener("click", (e) => {
            const payBtn = e.target.closest(".btn-pay-debt-cta");
            if (!payBtn) return;
            const id = parseInt(payBtn.dataset.id, 10);
            if (id > 0) {
                openPayDebt(id, payBtn.dataset.name || "", parseInt(payBtn.dataset.debt || "0", 10));
            }
        });

        document.getElementById("payDebtForm").addEventListener("submit", submitPayDebt);
    });
})();

(function () {
    "use strict";

    const urls = {
        list: "/MyClasses/List",
        detail: "/MyClasses/Detail"
    };

    let table;

    function money(v) {
        return PoolApi.formatMoney(v);
    }

    function statusBadge(status, isDebtor, debtAmount) {
        const parts = [];
        if (isDebtor) {
            parts.push(`<span class="badge bg-danger">بدهکار ${money(debtAmount)}</span>`);
        }
        const cls = status === "فعال" ? "success" : status === "پایان‌یافته" ? "secondary" : "danger";
        parts.push(`<span class="badge bg-${cls}">${PoolApi.escapeHtml(status || "")}</span>`);
        return parts.join(" ");
    }

    function moneyCell(row) {
        let html = money(row.finalPrice);
        if (row.isDebtor) {
            html += `<div class="small text-danger">بدهی: ${money(row.debtAmount)}</div>`;
        }
        return html;
    }

    function sessionsCell(row) {
        if (row.isOpenAccess) {
            return `<span class="text-muted small">${PoolApi.formatDate(row.membershipStart)} تا ${PoolApi.formatDate(row.membershipEnd)}</span>`;
        }
        return `${row.attendedSessions} / ${row.sessionsBuy} <span class="text-muted">(باقی: ${row.sessionsLeft})</span>`;
    }

    function initTable() {
        table = PoolTable.createTable({
            container: "#myClassesTable",
            pageSize: 10,
            emptyText: "هنوز در کلاسی ثبت‌نام نشده‌اید",
            columns: [
                { key: "serviceName", title: "کلاس", render: (r) => `<strong>${PoolApi.escapeHtml(r.serviceName)}</strong>` },
                {
                    key: "daysLabel",
                    title: "زمان‌بندی",
                    render: (r) => {
                        if (r.isOpenAccess) return PoolApi.escapeHtml(r.daysLabel);
                        const time = r.endTime ? `${r.startTime} – ${r.endTime}` : r.startTime;
                        return `${PoolApi.escapeHtml(r.daysLabel)}<br><span class="text-muted small">${PoolApi.escapeHtml(time)}</span>`;
                    }
                },
                { key: "teachers", title: "مربی", render: (r) => PoolApi.escapeHtml(r.teachers || "—") },
                { key: "status", title: "وضعیت", render: (r) => statusBadge(r.status, r.isDebtor, r.debtAmount) },
                { key: "sessions", title: "جلسات / عضویت", render: sessionsCell },
                { key: "finalPrice", title: "مبلغ", render: moneyCell },
                { key: "paidDate", title: "تاریخ پرداخت", render: (r) => PoolApi.formatDate(r.paidDate) || "—" },
                {
                    key: "actions",
                    title: "",
                    render: (r) => PoolApi.actionIconButton(
                        "bi-clipboard-check",
                        "حضور و غیاب من",
                        "btn-outline-primary btn-my-class-detail",
                        `data-id="${r.userCompanyServiceId}"` +
                        ` data-name="${PoolApi.escapeHtml(r.serviceName || "").replace(/"/g, "&quot;")}"` +
                        ` data-teachers="${PoolApi.escapeHtml(r.teachers || "").replace(/"/g, "&quot;")}"` +
                        ` data-schedule="${PoolApi.escapeHtml(r.daysLabel || "").replace(/"/g, "&quot;")}"`)
                }
            ]
        });
    }

    async function loadClasses() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result, "خطا در بارگذاری کلاس‌ها"));
                return;
            }
            table.setData(result.data || []);
        } catch {
            table.setError("خطا در ارتباط با سرور");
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

        let html = `<div class="mb-3"><h6 class="fw-bold">${PoolApi.escapeHtml(meta.name || "")}</h6>${statusBadge(s.status || "", s.isDebtor, s.debtAmount)}</div>`;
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
        }

        const sessionTitle = isOpenAccess ? "سوابق ورود و حضور" : "لیست جلسات و حضور";
        html += `<hr><h6 class="fw-semibold mt-3">${sessionTitle}</h6>`;

        if (sessions.length > 0) {
            html += `<div class="table-responsive"><table class="table table-sm table-hover mb-0"><thead><tr>`;
            html += isOpenAccess
                ? `<th>ردیف</th><th>تاریخ</th><th>ساعت</th><th>حضور</th>`
                : `<th>#</th><th>تاریخ</th><th>ساعت</th><th>حضور</th>`;
            html += `</tr></thead><tbody>`;
            sessions.forEach(sess => {
                const attended = sess.isAttended
                    ? `<span class="badge bg-success">حاضر</span>`
                    : `<span class="badge bg-light text-muted">غایب</span>`;
                const dateCol = isOpenAccess
                    ? PoolApi.formatDate(sess.attendedAt || sess.scheduledDate)
                    : PoolApi.formatDate(sess.scheduledDate);
                html += `<tr><td>${sess.sessionNumber}</td><td>${dateCol}</td>`;
                html += `<td>${sess.startTime || "—"}${sess.endTime ? " – " + sess.endTime : ""}</td><td>${attended}</td></tr>`;
            });
            html += `</tbody></table></div>`;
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
            document.getElementById("myClassDetailBody").innerHTML = renderDetail(result.data || {}, meta);
        } catch {
            document.getElementById("myClassDetailBody").innerHTML =
                `<div class="alert alert-danger mb-0">خطا در ارتباط با سرور</div>`;
        }
    }

    document.addEventListener("DOMContentLoaded", () => {
        initTable();
        loadClasses();

        document.getElementById("myClassesTable").addEventListener("click", (e) => {
            const btn = e.target.closest(".btn-my-class-detail");
            if (!btn) return;
            const id = parseInt(btn.dataset.id, 10);
            if (id > 0) {
                openDetail(id, {
                    name: btn.dataset.name || "",
                    teachers: btn.dataset.teachers || "",
                    schedule: btn.dataset.schedule || ""
                });
            }
        });
    });
})();

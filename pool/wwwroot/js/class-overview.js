(function () {
    const urls = {
        classes: "/ClassOverview/Classes",
        students: "/ClassOverview/Students",
        studentDetail: "/ClassOverview/StudentDetail",
        removeStudent: "/ClassOverview/RemoveStudent"
    };

    const classList = document.getElementById("classList");
    const studentList = document.getElementById("studentList");
    const studentPanelTitle = document.getElementById("studentPanelTitle");
    const classSummary = document.getElementById("classSummary");
    const detailModalEl = document.getElementById("studentDetailModal");
    const detailModal = detailModalEl ? bootstrap.Modal.getOrCreateInstance(detailModalEl) : null;
    const removeStudentModalEl = document.getElementById("removeStudentModal");
    const removeStudentModal = removeStudentModalEl ? bootstrap.Modal.getOrCreateInstance(removeStudentModalEl) : null;
    const removeStudentNameEl = document.getElementById("removeStudentName");
    const btnConfirmRemoveStudent = document.getElementById("btnConfirmRemoveStudent");

    let selectedServiceId = null;
    let selectedClassName = "";
    let selectedClassMeta = null;
    let pendingRemoveStudent = null;

    function money(v) {
        return PoolApi.formatMoney(v || 0, { showZero: true });
    }

    function renderClassSummary(cls) {
        if (!cls) {
            classSummary.classList.add("d-none");
            return;
        }
        classSummary.classList.remove("d-none");
        classSummary.innerHTML = `
            <span>${PoolApi.escapeHtml(cls.daysLabel)} · ${cls.startTime} – ${cls.endTime}</span>
            <span class="mx-2">|</span>
            <span>استاد: ${PoolApi.escapeHtml(cls.teachers)}</span>
            <span class="mx-2">|</span>
            <span>${cls.packageSessions} جلسه · ${money(cls.packagePrice)} ریال</span>
            <span class="mx-2">|</span>
            <span>${cls.activeStudents} فعال · ${cls.removedStudents || 0} حذف‌شده · ${cls.totalStudents} کل</span>`;
    }

    async function loadClasses() {
        classList.innerHTML = '<div class="text-muted small py-3 text-center">در حال بارگذاری...</div>';
        try {
            const result = await PoolApi.post(urls.classes, {});
            if (!PoolApi.isSuccess(result)) {
                classList.innerHTML = `<div class="text-danger small">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</div>`;
                return;
            }
            const items = result.data || [];
            if (!items.length) {
                classList.innerHTML = '<div class="text-muted small py-3">کلاسی با جلسه تعریف نشده است</div>';
                return;
            }
            classList.innerHTML = items.map((c) => `
                <button type="button"
                    class="list-group-item list-group-item-action class-item mb-2 border rounded ${selectedServiceId === c.companyServiceId ? "active" : ""}"
                    data-id="${c.companyServiceId}" data-name="${PoolApi.escapeHtml(c.serviceName)}">
                    <div class="d-flex justify-content-between align-items-start gap-2">
                        <div class="fw-semibold">${PoolApi.escapeHtml(c.serviceName)}</div>
                        ${c.isActive ? '<span class="badge bg-success">فعال</span>' : '<span class="badge bg-secondary">غیرفعال</span>'}
                    </div>
                    <div class="small text-muted mt-1">${PoolApi.escapeHtml(c.daysLabel)} · ${c.startTime} – ${c.endTime}</div>
                    <div class="small">${PoolApi.escapeHtml(c.teachers)}</div>
                    <div class="small text-muted">${c.activeStudents} فعال · ${c.removedStudents || 0} حذف‌شده · ${c.totalStudents} کل</div>
                </button>`).join("");

            classList.querySelectorAll(".class-item").forEach((btn) => {
                btn.addEventListener("click", () => {
                    const id = parseInt(btn.getAttribute("data-id"), 10);
                    selectedServiceId = id;
                    selectedClassName = btn.getAttribute("data-name") || "";
                    selectedClassMeta = items.find((x) => x.companyServiceId === id) || null;
                    loadClasses();
                    loadStudents();
                });
            });

            if (selectedServiceId) {
                selectedClassMeta = items.find((x) => x.companyServiceId === selectedServiceId) || null;
            }
        } catch {
            classList.innerHTML = '<div class="text-danger small">خطا در بارگذاری</div>';
        }
    }

    async function loadStudents() {
        if (!selectedServiceId) return;
        studentPanelTitle.textContent = `شاگردان: ${selectedClassName}`;
        renderClassSummary(selectedClassMeta);
        studentList.innerHTML = '<div class="text-muted small py-3 text-center">در حال بارگذاری...</div>';
        try {
            const result = await PoolApi.post(urls.students, { companyServiceId: selectedServiceId });
            if (!PoolApi.isSuccess(result)) {
                studentList.innerHTML = `<div class="text-danger small">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</div>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                studentList.innerHTML = '<div class="text-muted small py-4 text-center">هنوز شاگردی ثبت‌نام نشده است</div>';
                return;
            }
            studentList.innerHTML = `
                <div class="table-responsive">
                    <table class="table table-hover admin-table mb-0">
                        <thead>
                            <tr>
                                <th>#</th>
                                <th>نام</th>
                                <th>موبایل</th>
                                <th>جلسات</th>
                                <th>حضور</th>
                                <th>مبلغ</th>
                                <th>تاریخ پرداخت</th>
                                <th>تاریخ حذف</th>
                                <th>وضعیت</th>
                                <th></th>
                            </tr>
                        </thead>
                        <tbody>
                            ${rows.map((s, i) => {
                                const removed = s.isRemoved || s.status === "حذف‌شده";
                                const rowClass = removed ? "student-removed-row" : "";
                                const statusBadge = removed
                                    ? '<span class="badge bg-light text-danger border">حذف‌شده</span>'
                                    : (s.status === "فعال"
                                        ? '<span class="badge bg-success">فعال</span>'
                                        : '<span class="badge bg-secondary">پایان‌یافته</span>');
                                const sessionsCell = removed
                                    ? `${s.attendedSessions} / ${s.sessionsBuy}`
                                    : `${s.sessionsLeft} / ${s.sessionsBuy}`;
                                const actions = removed
                                    ? `<button type="button" class="btn btn-sm btn-outline-secondary btn-detail" data-id="${s.userCompanyServiceId}" data-name="${PoolApi.escapeHtml(s.fullName)}">جزئیات</button>`
                                    : `<button type="button" class="btn btn-sm btn-outline-primary btn-detail me-1" data-id="${s.userCompanyServiceId}" data-name="${PoolApi.escapeHtml(s.fullName)}">جزئیات</button>
                                        <button type="button" class="btn btn-sm btn-outline-danger btn-remove-student" data-id="${s.userCompanyServiceId}" data-name="${PoolApi.escapeHtml(s.fullName)}">حذف</button>`;
                                return `
                                <tr class="${rowClass}">
                                    <td>${i + 1}</td>
                                    <td class="${removed ? "text-decoration-line-through text-muted" : ""}">${PoolApi.escapeHtml(s.fullName)}</td>
                                    <td dir="ltr">${PoolApi.escapeHtml(s.mobile || "—")}</td>
                                    <td>${sessionsCell}</td>
                                    <td>${s.attendedSessions}</td>
                                    <td>${money(s.finalPrice)}</td>
                                    <td>${PoolApi.formatDate(s.paidDate)}</td>
                                    <td>${removed ? PoolApi.formatDate(s.removedAt) : "—"}</td>
                                    <td>${statusBadge}</td>
                                    <td class="text-end text-nowrap">${actions}</td>
                                </tr>`;
                            }).join("")}
                        </tbody>
                    </table>
                </div>`;

            studentList.querySelectorAll(".btn-detail").forEach((btn) => {
                btn.addEventListener("click", () => openStudentDetail(
                    parseInt(btn.getAttribute("data-id"), 10),
                    btn.getAttribute("data-name") || ""
                ));
            });

            studentList.querySelectorAll(".btn-remove-student").forEach((btn) => {
                btn.addEventListener("click", () => {
                    pendingRemoveStudent = {
                        id: parseInt(btn.getAttribute("data-id"), 10),
                        name: btn.getAttribute("data-name") || ""
                    };
                    if (removeStudentNameEl) {
                        removeStudentNameEl.textContent = pendingRemoveStudent.name;
                    }
                    removeStudentModal?.show();
                });
            });
        } catch {
            studentList.innerHTML = '<div class="text-danger small">خطا در بارگذاری</div>';
        }
    }

    function infoRow(label, value) {
        return `<div class="d-flex justify-content-between gap-2 mb-2">
            <span class="text-muted">${label}</span>
            <span>${value}</span>
        </div>`;
    }

    async function openStudentDetail(enrollmentId, name) {
        document.getElementById("studentDetailTitle").textContent = `جزئیات: ${name}`;
        document.getElementById("studentDetailLoading").classList.remove("d-none");
        document.getElementById("studentDetailContent").classList.add("d-none");
        document.getElementById("studentDetailError").classList.add("d-none");
        detailModal?.show();

        try {
            const result = await PoolApi.post(urls.studentDetail, { userCompanyServiceId: enrollmentId });
            if (!PoolApi.isSuccess(result)) {
                document.getElementById("studentDetailLoading").classList.add("d-none");
                const err = document.getElementById("studentDetailError");
                err.textContent = PoolApi.getMessage(result);
                err.classList.remove("d-none");
                return;
            }
            const data = result.data || {};
            const student = data.student || {};
            const payment = data.payment;
            const sessions = data.sessions || [];

            const paymentEl = document.getElementById("paymentInfo");
            if (payment) {
                paymentEl.innerHTML = [
                    infoRow("مبلغ نهایی", `${money(payment.finalPrice)} ریال`),
                    infoRow("قیمت اصلی", `${money(payment.priceAmount)} ریال`),
                    infoRow("تخفیف", `${money(payment.discount)} ریال`),
                    infoRow("روش پرداخت", PoolApi.escapeHtml(payment.paidTypeName || "—")),
                    infoRow("بانک", PoolApi.escapeHtml(payment.bankName || "—")),
                    infoRow("شماره تراکنش", PoolApi.escapeHtml(payment.transactionNumber || "—")),
                    infoRow("سایت تخفیف", PoolApi.escapeHtml(payment.discountSiteName || "—")),
                    infoRow("تاریخ پرداخت", PoolApi.formatDate(payment.paidDate)),
                    infoRow("ثبت توسط", PoolApi.escapeHtml(payment.registeredByName || "—"))
                ].join("");
            } else {
                paymentEl.innerHTML = `<div class="text-muted small">اطلاعات پرداخت یافت نشد</div>
                    <div class="mt-2">${infoRow("مبلغ ثبت‌نام", `${money(student.finalPrice)} ریال`)}</div>`;
            }

            document.getElementById("sessionStats").innerHTML = [
                infoRow("کل جلسات", student.sessionsBuy),
                infoRow("باقی‌مانده", student.sessionsLeft),
                infoRow("حضور ثبت‌شده", student.attendedSessions),
                infoRow("وضعیت", student.isRemoved || student.status === "حذف‌شده"
                    ? '<span class="badge bg-light text-danger border">حذف‌شده</span>'
                    : `<span class="badge ${student.status === "فعال" ? "bg-success" : "bg-secondary"}">${PoolApi.escapeHtml(student.status)}</span>`),
                ...(student.isRemoved || student.status === "حذف‌شده"
                    ? [infoRow("تاریخ حذف", PoolApi.formatDate(student.removedAt))]
                    : [])
            ].join("");

            document.getElementById("sessionTableBody").innerHTML = sessions.length
                ? sessions.map((s) => `
                    <tr>
                        <td>${s.sessionNumber}</td>
                        <td>${PoolApi.formatDate(s.scheduledDate)}</td>
                        <td>${s.startTime || "—"} – ${s.endTime || "—"}</td>
                        <td>${s.isAttended
                            ? '<span class="badge bg-success">حاضر</span>'
                            : '<span class="badge bg-light text-dark border">غایب</span>'}</td>
                        <td class="small">${s.isAttended
                            ? `${PoolApi.formatDate(s.attendedAt)} ${s.markedByName ? "· " + PoolApi.escapeHtml(s.markedByName) : ""}`
                            : "—"}</td>
                    </tr>`).join("")
                : '<tr><td colspan="5" class="text-muted text-center">جلسه‌ای ثبت نشده</td></tr>';

            document.getElementById("studentDetailLoading").classList.add("d-none");
            document.getElementById("studentDetailContent").classList.remove("d-none");
        } catch {
            document.getElementById("studentDetailLoading").classList.add("d-none");
            const err = document.getElementById("studentDetailError");
            err.textContent = "خطا در بارگذاری جزئیات";
            err.classList.remove("d-none");
        }
    }

    async function confirmRemoveStudent() {
        if (!pendingRemoveStudent) return;
        btnConfirmRemoveStudent.disabled = true;
        try {
            const result = await PoolApi.post(urls.removeStudent, {
                userCompanyServiceId: pendingRemoveStudent.id
            });
            if (!PoolApi.isSuccess(result)) {
                alert(PoolApi.getMessage(result, "خطا در حذف شاگرد"));
                return;
            }
            removeStudentModal?.hide();
            pendingRemoveStudent = null;
            await loadStudents();
            await loadClasses();
        } catch {
            alert("خطا در ارتباط با سرور");
        } finally {
            btnConfirmRemoveStudent.disabled = false;
        }
    }

    btnConfirmRemoveStudent?.addEventListener("click", confirmRemoveStudent);

    loadClasses();
})();

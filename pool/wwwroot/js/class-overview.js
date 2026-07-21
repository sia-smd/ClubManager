(function () {
    const urls = {
        classes: "/ClassOverview/Classes",
        students: "/ClassOverview/Students",
        studentDetail: "/ClassOverview/StudentDetail",
        removeStudent: "/ClassOverview/RemoveStudent"
    };

    const classList = document.getElementById("classList");
    const classMobileTrigger = document.getElementById("classMobileTrigger");
    const classMobileSelectedLabel = document.getElementById("classMobileSelectedLabel");
    const classMobileMenu = document.getElementById("classMobileMenu");
    const classMobileHint = document.getElementById("classMobileHint");
    const studentList = document.getElementById("studentList");
    const studentPanelTitle = document.getElementById("studentPanelTitle");
    const classSummary = document.getElementById("classSummary");
    const detailModalEl = document.getElementById("studentDetailModal");
    const detailModal = detailModalEl ? bootstrap.Modal.getOrCreateInstance(detailModalEl) : null;
    const removeStudentModalEl = document.getElementById("removeStudentModal");
    const removeStudentModal = removeStudentModalEl ? bootstrap.Modal.getOrCreateInstance(removeStudentModalEl) : null;
    const removeStudentNameEl = document.getElementById("removeStudentName");
    const btnConfirmRemoveStudent = document.getElementById("btnConfirmRemoveStudent");

    let allClasses = [];
    let selectedServiceId = null;
    let selectedClassName = "";
    let selectedClassMeta = null;
    let pendingRemoveStudent = null;

    function money(v) {
        return PoolApi.formatMoney(v || 0, { showZero: true });
    }

    function statChip(label, value, extraClass) {
        return `<span class="class-overview-stat ${extraClass || ""}">${label}: ${value}</span>`;
    }

    function summaryChip(icon, text) {
        return `<span class="class-overview-summary-chip"><i class="bi ${icon}"></i>${text}</span>`;
    }

    function formatTimeShort(start, end) {
        const trim = (t) => {
            let v = (t || "").trim();
            if (!v) return "";
            v = v.replace(/^0(\d)/, "$1");
            if (v.endsWith(":00")) v = v.slice(0, -3);
            return v;
        };
        const s = trim(start);
        const e = trim(end);
        if (!s) return "";
        return e ? `${s} تا ${e}` : s;
    }

    function compactDaysLabel(daysLabel) {
        return (daysLabel || "").replace(/،\s*/g, " ").replace(/\s+/g, " ").trim();
    }

    function classMobileOptionLine(c) {
        if (!c) return "";
        if (c.isOpenAccess) {
            return `${c.serviceName} · ${c.packageDurationDays} روز`;
        }
        const days = compactDaysLabel(c.daysLabel);
        const time = formatTimeShort(c.startTime, c.endTime);
        return `${days} ${time}`.trim();
    }

    function classMobileTriggerLine(c) {
        if (!c) return "";
        if (c.isOpenAccess) {
            return `${c.serviceName} · ${c.packageDurationDays} روز`;
        }
        return `${c.serviceName} · ${classMobileOptionLine(c)}`;
    }

    function updateMobileTriggerText() {
        if (!classMobileSelectedLabel) return;
        classMobileSelectedLabel.textContent = selectedClassMeta
            ? classMobileTriggerLine(selectedClassMeta)
            : "انتخاب کنید";
    }

    function classOptionLabel(c) {
        return c.serviceName;
    }

    function classMobileHintText(c) {
        if (!c) return "";
        if (c.isOpenAccess) {
            return `عضویت ${c.packageDurationDays} روزه · دسترسی آزاد · ${money(c.packagePrice)} ریال · ${c.totalStudents} شاگرد`;
        }
        return `${c.daysLabel} · ${c.startTime}–${c.endTime} · ${c.packageSessions} جلسه · ${c.totalStudents} شاگرد`;
    }

    function renderClassSummary(cls) {
        if (!cls) {
            classSummary.innerHTML = "";
            return;
        }

        if (cls.isOpenAccess) {
            classSummary.innerHTML = [
                summaryChip("bi-door-open", `عضویت ${cls.packageDurationDays} روزه`),
                summaryChip("bi-infinity", "دسترسی آزاد"),
                summaryChip("bi-cash-stack", `${money(cls.packagePrice)} ریال`),
                statChip("فعال", cls.activeStudents, "is-active"),
                statChip("حذف‌شده", cls.removedStudents || 0, "is-removed"),
                statChip("کل", cls.totalStudents, "is-total")
            ].join("");
            return;
        }

        classSummary.innerHTML = [
            summaryChip("bi-calendar-week", `${PoolApi.escapeHtml(cls.daysLabel)} · ${cls.startTime} – ${cls.endTime}`),
            summaryChip("bi-person-workspace", `استاد: ${PoolApi.escapeHtml(cls.teachers)}`),
            summaryChip("bi-collection-play", `${cls.packageSessions} جلسه`),
            summaryChip("bi-cash-stack", `${money(cls.packagePrice)} ریال`),
            statChip("فعال", cls.activeStudents, "is-active"),
            statChip("حذف‌شده", cls.removedStudents || 0, "is-removed"),
            statChip("کل", cls.totalStudents, "is-total")
        ].join("");
    }

    function renderMobileHint() {
        if (!classMobileHint) return;
        classMobileHint.textContent = classMobileHintText(selectedClassMeta);
    }

    function renderClassCard(c) {
        const isSelected = selectedServiceId === c.companyServiceId;
        const typeBadge = c.isOpenAccess
            ? '<span class="class-overview-type-badge open"><i class="bi bi-door-open me-1"></i>باشگاه</span>'
            : '<span class="class-overview-type-badge scheduled"><i class="bi bi-calendar3 me-1"></i>کلاس</span>';
        const statusBadge = c.isActive
            ? '<span class="badge bg-success-subtle text-success border border-success-subtle">فعال</span>'
            : '<span class="badge bg-secondary-subtle text-secondary border">غیرفعال</span>';

        const metaRows = c.isOpenAccess
            ? `
                <div class="class-overview-meta-row">
                    <i class="bi bi-hourglass-split"></i>
                    <span>عضویت ${c.packageDurationDays} روزه · دسترسی آزاد</span>
                </div>
                <div class="class-overview-meta-row">
                    <i class="bi bi-cash-coin"></i>
                    <span>${money(c.packagePrice)} ریال</span>
                </div>`
            : `
                <div class="class-overview-meta-row">
                    <i class="bi bi-calendar-week"></i>
                    <span>${PoolApi.escapeHtml(c.daysLabel)} · ${c.startTime} – ${c.endTime}</span>
                </div>
                <div class="class-overview-meta-row">
                    <i class="bi bi-person-workspace"></i>
                    <span>${PoolApi.escapeHtml(c.teachers)}</span>
                </div>
                <div class="class-overview-meta-row">
                    <i class="bi bi-collection-play"></i>
                    <span>${c.packageSessions} جلسه · ${money(c.packagePrice)} ریال</span>
                </div>`;

        return `
            <button type="button"
                class="class-overview-card ${c.isOpenAccess ? "is-open-access" : "is-scheduled"} ${isSelected ? "active" : ""}"
                data-id="${c.companyServiceId}" data-name="${PoolApi.escapeHtml(c.serviceName)}">
                <div class="class-overview-card-header">
                    <div class="class-overview-card-title">${PoolApi.escapeHtml(c.serviceName)}</div>
                    <div class="d-flex flex-column align-items-end gap-1">
                        ${typeBadge}
                        ${statusBadge}
                    </div>
                </div>
                <div class="class-overview-card-meta">${metaRows}</div>
                <div class="class-overview-stats">
                    ${statChip("فعال", c.activeStudents, "is-active")}
                    ${statChip("حذف‌شده", c.removedStudents || 0, "is-removed")}
                    ${statChip("کل", c.totalStudents, "is-total")}
                </div>
            </button>`;
    }

    function renderDesktopClassList() {
        if (!classList) return;
        if (!allClasses.length) {
            classList.innerHTML = '<div class="text-muted small py-3">کلاس یا عضویت باشگاهی تعریف نشده است</div>';
            return;
        }
        classList.innerHTML = `<div class="class-overview-list">${allClasses.map(renderClassCard).join("")}</div>`;
        classList.querySelectorAll(".class-overview-card").forEach((btn) => {
            btn.addEventListener("click", () => {
                selectClass(parseInt(btn.getAttribute("data-id"), 10), false);
            });
        });
    }

    function renderMobileClassPicker() {
        if (!classMobileMenu) return;

        if (selectedClassMeta) {
            updateMobileTriggerText();
        } else if (classMobileSelectedLabel) {
            classMobileSelectedLabel.textContent = "انتخاب کنید";
        }

        classMobileMenu.innerHTML = allClasses.map((c) => {
            const isActive = c.companyServiceId === selectedServiceId;
            return `
                <button type="button"
                    class="class-overview-mobile-option ${isActive ? "active" : ""}"
                    data-id="${c.companyServiceId}"
                    title="${PoolApi.escapeHtml(classMobileTriggerLine(c))}">
                    <span class="class-overview-mobile-option-line">${PoolApi.escapeHtml(classMobileOptionLine(c))}</span>
                </button>`;
        }).join("");

        classMobileMenu.querySelectorAll(".class-overview-mobile-option").forEach((btn) => {
            btn.addEventListener("click", () => {
                const id = parseInt(btn.getAttribute("data-id"), 10);
                if (!Number.isNaN(id)) {
                    selectClass(id, false);
                    bootstrap.Dropdown.getOrCreateInstance(classMobileTrigger)?.hide();
                }
            });
        });

        renderMobileHint();
    }

    function updateSelectionUi() {
        if (classList) {
            classList.querySelectorAll(".class-overview-card").forEach((btn) => {
                const id = parseInt(btn.getAttribute("data-id"), 10);
                btn.classList.toggle("active", id === selectedServiceId);
            });
        }
        if (classMobileMenu) {
            classMobileMenu.querySelectorAll(".class-overview-mobile-option").forEach((btn) => {
                const id = parseInt(btn.getAttribute("data-id"), 10);
                btn.classList.toggle("active", id === selectedServiceId);
            });
        }
        if (classMobileSelectedLabel && selectedClassMeta) {
            updateMobileTriggerText();
        }
        renderMobileHint();
        studentPanelTitle.textContent = selectedClassName ? `شاگردان: ${selectedClassName}` : "شاگردان";
        renderClassSummary(selectedClassMeta);
    }

    async function selectClass(serviceId, reloadClasses) {
        const found = allClasses.find((x) => x.companyServiceId === serviceId);
        if (!found) return;

        selectedServiceId = serviceId;
        selectedClassName = found.serviceName;
        selectedClassMeta = found;
        updateSelectionUi();
        await loadStudents();

        if (reloadClasses) {
            await loadClasses(true);
        }
    }

    async function loadClasses(keepSelection) {
        if (!keepSelection && classList) {
            classList.innerHTML = '<div class="text-muted small py-3 text-center">در حال بارگذاری...</div>';
        }
        try {
            const result = await PoolApi.post(urls.classes, {});
            if (!PoolApi.isSuccess(result)) {
                const msg = `<div class="text-danger small">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</div>`;
                if (classList) classList.innerHTML = msg;
                studentList.innerHTML = msg;
                return;
            }

            allClasses = result.data || [];
            if (!allClasses.length) {
                const empty = '<div class="text-muted small py-3">کلاس یا عضویت باشگاهی تعریف نشده است</div>';
                if (classList) classList.innerHTML = empty;
                studentList.innerHTML = empty;
                return;
            }

            if (!keepSelection || !selectedServiceId || !allClasses.some((x) => x.companyServiceId === selectedServiceId)) {
                selectedServiceId = allClasses[0].companyServiceId;
                selectedClassName = allClasses[0].serviceName;
                selectedClassMeta = allClasses[0];
            } else {
                selectedClassMeta = allClasses.find((x) => x.companyServiceId === selectedServiceId) || allClasses[0];
                selectedClassName = selectedClassMeta.serviceName;
            }

            renderDesktopClassList();
            renderMobileClassPicker();
            updateSelectionUi();
            await loadStudents();
        } catch {
            const err = '<div class="text-danger small">خطا در بارگذاری</div>';
            if (classList) classList.innerHTML = err;
            studentList.innerHTML = err;
        }
    }

    function studentStatusBadge(s, removed) {
        if (removed) {
            return '<span class="badge bg-light text-danger border">حذف‌شده</span>';
        }
        const parts = [];
        if (s.isDebtor) {
            parts.push(`<span class="badge bg-danger">بدهکار ${money(s.debtAmount)}</span>`);
        }
        if (s.status === "فعال") {
            parts.push('<span class="badge bg-success">فعال</span>');
        } else {
            parts.push('<span class="badge bg-secondary">پایان‌یافته</span>');
        }
        return parts.join(" ");
    }

    function studentMoneyCell(s) {
        let html = `${money(s.finalPrice)} ریال`;
        if (s.isDebtor) {
            html += `<div class="small text-danger">بدهی: ${money(s.debtAmount)} ریال</div>`;
        } else if (s.paidAmount != null && s.paidAmount !== s.finalPrice) {
            html += `<div class="small text-muted">پرداختی: ${money(s.paidAmount)} ریال</div>`;
        }
        return html;
    }

    function studentSessionsCell(s, removed) {
        if (s.isOpenAccess) {
            return `${PoolApi.formatDate(s.membershipStart)} – ${PoolApi.formatDate(s.membershipEnd)}`;
        }
        if (removed) {
            return `${s.attendedSessions} / ${s.sessionsBuy}`;
        }
        return `${s.sessionsLeft} / ${s.sessionsBuy}`;
    }

    function studentActionButtons(s, removed) {
        const attrs = `data-id="${s.userCompanyServiceId}" data-name="${PoolApi.escapeHtml(s.fullName)}"`;
        if (removed) {
            return PoolApi.actionIconButton("bi-eye", "مشاهده جزئیات", "btn-outline-secondary btn-detail", attrs);
        }
        return `<div class="d-flex gap-1 justify-content-center pool-table-actions">
            ${PoolApi.actionIconButton("bi-eye", "مشاهده جزئیات", "btn-outline-primary btn-detail", attrs)}
            ${PoolApi.actionIconButton("bi-person-x", "حذف از کلاس", "btn-outline-danger btn-remove-student", attrs)}
        </div>`;
    }

    function renderStudentCards(rows, isOpenAccess) {
        const sessionsLabel = isOpenAccess ? "مدت عضویت" : "جلسات";
        return `<div class="student-cards-mobile d-lg-none">${rows.map((s) => {
            const removed = s.isRemoved || s.status === "حذف‌شده";
            return `
            <article class="student-overview-card ${removed ? "is-removed" : ""}">
                <div class="student-overview-card-head">
                    <div>
                        <div class="student-overview-card-name ${removed ? "is-removed" : ""}">${PoolApi.escapeHtml(s.fullName)}</div>
                        <div class="student-overview-card-mobile" dir="ltr">${PoolApi.escapeHtml(s.mobile || "—")}</div>
                    </div>
                    ${studentStatusBadge(s, removed)}
                </div>
                <div class="student-overview-card-grid">
                    <div class="student-overview-kv">
                        <span>${sessionsLabel}</span>
                        <span>${studentSessionsCell(s, removed)}</span>
                    </div>
                    <div class="student-overview-kv">
                        <span>حضور</span>
                        <span>${s.attendedSessions}</span>
                    </div>
                    <div class="student-overview-kv">
                        <span>مبلغ</span>
                        <span>${studentMoneyCell(s)}</span>
                    </div>
                    <div class="student-overview-kv">
                        <span>تاریخ پرداخت</span>
                        <span>${PoolApi.formatDate(s.paidDate)}</span>
                    </div>
                    ${removed ? `
                    <div class="student-overview-kv is-wide">
                        <span>تاریخ حذف</span>
                        <span>${PoolApi.formatDate(s.removedAt)}</span>
                    </div>` : ""}
                </div>
                <div class="student-overview-card-actions">
                    ${studentActionButtons(s, removed)}
                </div>
            </article>`;
        }).join("")}</div>`;
    }

    function renderStudentTable(rows, isOpenAccess) {
        const sessionsHeader = isOpenAccess ? "مدت عضویت" : "جلسات";
        return `
            <div class="table-responsive d-none d-lg-block">
                <table class="table table-hover admin-table mb-0">
                    <thead>
                        <tr>
                            <th>#</th>
                            <th>نام</th>
                            <th>موبایل</th>
                            <th>${sessionsHeader}</th>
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
                            return `
                            <tr class="${removed ? "student-removed-row" : ""}">
                                <td>${i + 1}</td>
                                <td class="${removed ? "text-decoration-line-through text-muted" : ""}">${PoolApi.escapeHtml(s.fullName)}</td>
                                <td dir="ltr">${PoolApi.escapeHtml(s.mobile || "—")}</td>
                                <td>${studentSessionsCell(s, removed)}</td>
                                <td>${s.attendedSessions}</td>
                                <td>${studentMoneyCell(s)}</td>
                                <td>${PoolApi.formatDate(s.paidDate)}</td>
                                <td>${removed ? PoolApi.formatDate(s.removedAt) : "—"}</td>
                                <td>${studentStatusBadge(s, removed)}</td>
                                <td class="text-end text-nowrap">${studentActionButtons(s, removed)}</td>
                            </tr>`;
                        }).join("")}
                    </tbody>
                </table>
            </div>`;
    }

    function bindStudentActions(root) {
        root.querySelectorAll(".btn-detail").forEach((btn) => {
            btn.addEventListener("click", () => openStudentDetail(
                parseInt(btn.getAttribute("data-id"), 10),
                btn.getAttribute("data-name") || ""
            ));
        });

        root.querySelectorAll(".btn-remove-student").forEach((btn) => {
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
    }

    async function loadStudents() {
        if (!selectedServiceId) return;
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

            const isOpenAccess = selectedClassMeta?.isOpenAccess;
            studentList.innerHTML = renderStudentCards(rows, isOpenAccess) + renderStudentTable(rows, isOpenAccess);
            bindStudentActions(studentList);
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
                const rows = [
                    infoRow("مبلغ دوره", `${money(payment.finalPrice)} ریال`),
                    infoRow("مبلغ پرداختی", `${money(payment.paidAmount)} ریال`),
                    infoRow("قیمت اصلی", `${money(payment.priceAmount)} ریال`),
                    infoRow("تخفیف", `${money(payment.discount)} ریال`)
                ];
                if (payment.isDebtor) {
                    rows.push(infoRow("بدهی", `<span class="text-danger fw-semibold">${money(payment.debtAmount)} ریال</span>`));
                }
                rows.push(
                    infoRow("روش پرداخت", PoolApi.escapeHtml(payment.paidTypeName || "—")),
                    infoRow("بانک", PoolApi.escapeHtml(payment.bankName || "—")),
                    infoRow("شماره تراکنش", PoolApi.escapeHtml(payment.transactionNumber || "—")),
                    infoRow("سایت تخفیف", PoolApi.escapeHtml(payment.discountSiteName || "—")),
                    infoRow("تاریخ پرداخت", PoolApi.formatDate(payment.paidDate)),
                    infoRow("ثبت توسط", PoolApi.escapeHtml(payment.registeredByName || "—"))
                );
                paymentEl.innerHTML = rows.join("");
            } else {
                paymentEl.innerHTML = `<div class="text-muted small">اطلاعات پرداخت یافت نشد</div>
                    <div class="mt-2">${infoRow("مبلغ ثبت‌نام", `${money(student.finalPrice)} ریال`)}</div>
                    ${student.isDebtor ? `<div class="mt-2">${infoRow("بدهی", `<span class="text-danger fw-semibold">${money(student.debtAmount)} ریال</span>`)}</div>` : ""}`;
            }

            const isOpenAccess = student.isOpenAccess;
            const sessionListTitle = document.getElementById("sessionListTitle");
            const sessionStatsTitle = document.getElementById("sessionStatsTitle");
            if (sessionListTitle) {
                sessionListTitle.textContent = isOpenAccess
                    ? "سوابق ورود و حضور"
                    : "لیست جلسات و حضور";
            }
            if (sessionStatsTitle) {
                sessionStatsTitle.textContent = isOpenAccess ? "وضعیت عضویت" : "وضعیت جلسات";
            }

            document.getElementById("sessionStats").innerHTML = isOpenAccess
                ? [
                    infoRow("شروع عضویت", PoolApi.formatDate(student.membershipStart)),
                    infoRow("پایان عضویت", PoolApi.formatDate(student.membershipEnd)),
                    infoRow("حضور ثبت‌شده", student.attendedSessions),
                    infoRow("وضعیت", student.isRemoved || student.status === "حذف‌شده"
                        ? '<span class="badge bg-light text-danger border">حذف‌شده</span>'
                        : `<span class="badge ${student.status === "فعال" ? "bg-success" : "bg-secondary"}">${PoolApi.escapeHtml(student.status)}</span>`),
                    ...(student.isRemoved || student.status === "حذف‌شده"
                        ? [infoRow("تاریخ حذف", PoolApi.formatDate(student.removedAt))]
                        : [])
                ].join("")
                : [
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
                        <td>${isOpenAccess ? PoolApi.formatDate(s.scheduledDate) || s.sessionNumber : s.sessionNumber}</td>
                        <td>${isOpenAccess ? (s.attendedAt ? PoolApi.formatDate(s.attendedAt) : PoolApi.formatDate(s.scheduledDate)) : PoolApi.formatDate(s.scheduledDate)}</td>
                        <td>${s.startTime || "—"} – ${s.endTime || "—"}</td>
                        <td>${s.isAttended
                            ? '<span class="badge bg-success">حاضر</span>'
                            : '<span class="badge bg-light text-dark border">غایب</span>'}</td>
                        <td class="small">${s.isAttended
                            ? `${PoolApi.formatDate(s.attendedAt)} ${s.markedByName ? "· " + PoolApi.escapeHtml(s.markedByName) : ""}`
                            : "—"}</td>
                    </tr>`).join("")
                : `<tr><td colspan="5" class="text-muted text-center">${isOpenAccess ? "هنوز ورودی ثبت نشده" : "جلسه‌ای ثبت نشده"}</td></tr>`;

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
                await PoolDialog.alert({
                    title: "خطا",
                    message: PoolApi.getMessage(result, "خطا در حذف شاگرد"),
                    variant: "danger"
                });
                return;
            }
            removeStudentModal?.hide();
            pendingRemoveStudent = null;
            await loadClasses(true);
        } catch {
            await PoolDialog.alert({
                title: "خطا",
                message: "خطا در ارتباط با سرور",
                variant: "danger"
            });
        } finally {
            btnConfirmRemoveStudent.disabled = false;
        }
    }

    btnConfirmRemoveStudent?.addEventListener("click", confirmRemoveStudent);

    loadClasses();
})();

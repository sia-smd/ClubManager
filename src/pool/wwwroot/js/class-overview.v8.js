(function () {
    const urls = {
        classes: "/ClassOverview/Classes",
        students: "/ClassOverview/Students",
        studentDetail: "/ClassOverview/StudentDetail",
        removeStudent: "/ClassOverview/RemoveStudent",
        classSmsRecipients: "/Subscription/SmsClassRecipients",
        sendSms: "/Subscription/SendSms"
    };

    const WEEK_DAYS = [
        { dow: 6, label: "شنبه", short: "ش" },
        { dow: 0, label: "یکشنبه", short: "ی" },
        { dow: 1, label: "دوشنبه", short: "د" },
        { dow: 2, label: "سه‌شنبه", short: "س" },
        { dow: 3, label: "چهارشنبه", short: "چ" },
        { dow: 4, label: "پنجشنبه", short: "پ" },
        { dow: 5, label: "جمعه", short: "ج" }
    ];

    const classTimetable = document.getElementById("classTimetable");
    const openAccessSection = document.getElementById("openAccessSection");
    const openAccessList = document.getElementById("openAccessList");
    const unscheduledSection = document.getElementById("unscheduledSection");
    const unscheduledList = document.getElementById("unscheduledList");
    const classSidebarSearch = document.getElementById("classSidebarSearch");
    const classSidebarCount = document.getElementById("classSidebarCount");
    const studentList = document.getElementById("studentList");
    const studentPanelTitle = document.getElementById("studentPanelTitle");
    const classSummary = document.getElementById("classSummary");
    const canSendSms = document.querySelector(".co-page")?.getAttribute("data-can-send-sms") === "1";
    const btnClassSendSms = document.getElementById("btnClassSendSms");
    const classSmsModalEl = document.getElementById("classSmsModal");
    const classSmsModal = classSmsModalEl ? bootstrap.Modal.getOrCreateInstance(classSmsModalEl) : null;
    const classSmsMeta = document.getElementById("classSmsMeta");
    const classSmsBody = document.getElementById("classSmsBody");
    const classSmsAlert = document.getElementById("classSmsAlert");
    const btnConfirmClassSms = document.getElementById("btnConfirmClassSms");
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
    let classSearchQuery = "";
    let classSmsRecipients = [];

    function money(v) {
        return PoolApi.formatMoney(v || 0, { showZero: true });
    }

    function statChip(label, value, extraClass) {
        return `<span class="class-overview-stat ${extraClass || ""}">${label}: ${value}</span>`;
    }

    function summaryChip(icon, text) {
        return `<span class="class-overview-summary-chip"><i class="bi ${icon}"></i>${text}</span>`;
    }

    function normalizeTimeKey(raw) {
        const v = (raw || "").trim();
        if (!v || v === "—" || v === "دسترسی آزاد") return "";
        const m = v.match(/^(\d{1,2}):(\d{2})/);
        if (!m) return "";
        return `${String(parseInt(m[1], 10)).padStart(2, "0")}:${m[2]}`;
    }

    function timeToMinutes(key) {
        const parts = (key || "").split(":");
        if (parts.length < 2) return 0;
        return (parseInt(parts[0], 10) || 0) * 60 + (parseInt(parts[1], 10) || 0);
    }

    function formatTimeDisplay(key) {
        if (!key) return "";
        return key.replace(/^0(\d)/, "$1");
    }

    function getClassDays(c) {
        const days = Array.isArray(c.daysOfWeek) ? c.daysOfWeek : [];
        return days.map((d) => parseInt(d, 10)).filter((d) => !Number.isNaN(d));
    }

    function isScheduledClass(c) {
        if (!c || c.isOpenAccess) return false;
        const start = normalizeTimeKey(c.startTime);
        return start.length > 0 && getClassDays(c).length > 0;
    }

    function getFilteredClasses() {
        const q = (classSearchQuery || "").trim().toLowerCase();
        if (!q) return allClasses.slice();
        return allClasses.filter((c) => {
            const name = (c.serviceName || "").toLowerCase();
            const days = (c.daysLabel || "").toLowerCase();
            const teachers = (c.teachers || "").toLowerCase();
            return name.includes(q) || days.includes(q) || teachers.includes(q);
        });
    }

    function updateSidebarCount(visibleCount) {
        if (!classSidebarCount) return;
        const total = allClasses.length;
        if (!total) {
            classSidebarCount.textContent = "";
            return;
        }
        classSidebarCount.textContent = visibleCount === total
            ? `${total} مورد`
            : `${visibleCount} از ${total}`;
    }

    function renderClassSummary(cls) {
        if (!classSummary) return;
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

    function renderSlotCard(c) {
        const isSelected = selectedServiceId === c.companyServiceId;
        const end = normalizeTimeKey(c.endTime);
        const timeLabel = end
            ? `${formatTimeDisplay(normalizeTimeKey(c.startTime))}–${formatTimeDisplay(end)}`
            : formatTimeDisplay(normalizeTimeKey(c.startTime));
        return `
            <button type="button"
                class="class-timetable-slot ${isSelected ? "active" : ""}"
                data-id="${c.companyServiceId}"
                title="${PoolApi.escapeHtml(c.serviceName)}">
                <span class="class-timetable-slot-name">${PoolApi.escapeHtml(c.serviceName)}</span>
                <span class="class-timetable-slot-meta">
                    <span>${PoolApi.escapeHtml(timeLabel)}</span>
                    <span>${c.activeStudents} فعال</span>
                </span>
                ${c.teachers && c.teachers !== "—"
                    ? `<span class="class-timetable-slot-teacher">${PoolApi.escapeHtml(c.teachers)}</span>`
                    : ""}
            </button>`;
    }

    function renderExtraCard(c) {
        const isSelected = selectedServiceId === c.companyServiceId;
        const sub = c.isOpenAccess
            ? `عضویت ${c.packageDurationDays} روزه · ${c.activeStudents} فعال`
            : `${PoolApi.escapeHtml(c.daysLabel || "بدون برنامه")} · ${c.activeStudents} فعال`;
        return `
            <button type="button"
                class="class-overview-extra-card ${isSelected ? "active" : ""}"
                data-id="${c.companyServiceId}">
                <span class="class-overview-extra-card-name">${PoolApi.escapeHtml(c.serviceName)}</span>
                <span class="class-overview-extra-card-sub">${sub}</span>
            </button>`;
    }

    function bindClassPickers(root) {
        if (!root) return;
        root.querySelectorAll("[data-id]").forEach((btn) => {
            btn.addEventListener("click", () => {
                const id = parseInt(btn.getAttribute("data-id"), 10);
                if (!Number.isNaN(id)) selectClass(id, false);
            });
        });
    }

    function renderTimetable() {
        if (!classTimetable) return;

        const rows = getFilteredClasses();
        updateSidebarCount(rows.length);

        if (!allClasses.length) {
            classTimetable.innerHTML = '<div class="text-muted small py-3 text-center">کلاس یا عضویت باشگاهی تعریف نشده است</div>';
            if (openAccessSection) openAccessSection.classList.add("d-none");
            if (unscheduledSection) unscheduledSection.classList.add("d-none");
            return;
        }

        if (!rows.length) {
            classTimetable.innerHTML = '<div class="text-muted small py-3 text-center">نتیجه‌ای پیدا نشد</div>';
            if (openAccessSection) openAccessSection.classList.add("d-none");
            if (unscheduledSection) unscheduledSection.classList.add("d-none");
            return;
        }

        const scheduled = rows.filter(isScheduledClass);
        const openAccess = rows.filter((c) => c.isOpenAccess);
        const unscheduled = rows.filter((c) => !c.isOpenAccess && !isScheduledClass(c));

        const timeKeys = [...new Set(scheduled.map((c) => normalizeTimeKey(c.startTime)).filter(Boolean))]
            .sort((a, b) => timeToMinutes(a) - timeToMinutes(b));

        if (!timeKeys.length) {
            classTimetable.innerHTML = '<div class="text-muted small py-3 text-center">کلاسی با برنامه زمانی ثبت نشده است</div>';
        } else {
            const byCell = {};
            scheduled.forEach((c) => {
                const timeKey = normalizeTimeKey(c.startTime);
                getClassDays(c).forEach((dow) => {
                    const key = `${dow}|${timeKey}`;
                    if (!byCell[key]) byCell[key] = [];
                    byCell[key].push(c);
                });
            });

            const head = WEEK_DAYS.map((d) =>
                `<th scope="col" class="class-timetable-day">
                    <span class="class-timetable-day-full">${d.label}</span>
                    <span class="class-timetable-day-short">${d.short}</span>
                </th>`
            ).join("");

            const body = timeKeys.map((timeKey) => {
                const cells = WEEK_DAYS.map((d) => {
                    const items = byCell[`${d.dow}|${timeKey}`] || [];
                    const content = items.length
                        ? items.map(renderSlotCard).join("")
                        : '<span class="class-timetable-empty">—</span>';
                    return `<td class="class-timetable-cell">${content}</td>`;
                }).join("");
                return `
                    <tr>
                        <th scope="row" class="class-timetable-time">${formatTimeDisplay(timeKey)}</th>
                        ${cells}
                    </tr>`;
            }).join("");

            classTimetable.innerHTML = `
                <div class="class-timetable-scroll">
                    <table class="class-timetable">
                        <thead>
                            <tr>
                                <th scope="col" class="class-timetable-time-head">ساعت</th>
                                ${head}
                            </tr>
                        </thead>
                        <tbody>${body}</tbody>
                    </table>
                </div>`;
            bindClassPickers(classTimetable);
        }

        if (openAccessSection && openAccessList) {
            if (openAccess.length) {
                openAccessSection.classList.remove("d-none");
                openAccessList.innerHTML = openAccess.map(renderExtraCard).join("");
                bindClassPickers(openAccessList);
            } else {
                openAccessSection.classList.add("d-none");
                openAccessList.innerHTML = "";
            }
        }

        if (unscheduledSection && unscheduledList) {
            if (unscheduled.length) {
                unscheduledSection.classList.remove("d-none");
                unscheduledList.innerHTML = unscheduled.map(renderExtraCard).join("");
                bindClassPickers(unscheduledList);
            } else {
                unscheduledSection.classList.add("d-none");
                unscheduledList.innerHTML = "";
            }
        }
    }

    function bindSidebarSearch() {
        if (!classSidebarSearch || classSidebarSearch.dataset.bound === "1") return;
        classSidebarSearch.dataset.bound = "1";
        classSidebarSearch.addEventListener("input", () => {
            classSearchQuery = classSidebarSearch.value || "";
            renderTimetable();
            updateSelectionUi();
        });
    }

    function updateSelectionUi() {
        document.querySelectorAll(".class-timetable-slot, .class-overview-extra-card").forEach((btn) => {
            const id = parseInt(btn.getAttribute("data-id"), 10);
            btn.classList.toggle("active", id === selectedServiceId);
        });
        if (studentPanelTitle) {
            studentPanelTitle.textContent = selectedClassName ? `شاگردان: ${selectedClassName}` : "شاگردان";
        }
        renderClassSummary(selectedClassMeta);
        if (btnClassSendSms) btnClassSendSms.disabled = !selectedServiceId;
    }

    function showClassSmsAlert(message, ok) {
        if (!classSmsAlert) return;
        classSmsAlert.textContent = message;
        classSmsAlert.className = "alert mt-3 mb-0 py-2 small " + (ok ? "alert-success" : "alert-danger");
        classSmsAlert.classList.remove("d-none");
    }

    function hideClassSmsAlert() {
        classSmsAlert?.classList.add("d-none");
    }

    async function openClassSmsModal() {
        if (!canSendSms || !selectedServiceId || !classSmsModal) return;
        hideClassSmsAlert();
        if (classSmsBody) classSmsBody.value = "";
        classSmsRecipients = [];
        if (classSmsMeta) {
            classSmsMeta.textContent = `کلاس: ${selectedClassName || "—"} · در حال آماده‌سازی گیرندگان...`;
        }
        classSmsModal.show();
        if (btnConfirmClassSms) btnConfirmClassSms.disabled = true;

        try {
            const result = await PoolApi.post(urls.classSmsRecipients, {
                companyServiceId: selectedServiceId
            });
            if (!PoolApi.isSuccess(result)) {
                if (classSmsMeta) classSmsMeta.textContent = PoolApi.getMessage(result);
                showClassSmsAlert(PoolApi.getMessage(result), false);
                return;
            }
            classSmsRecipients = result.data || [];
            if (classSmsMeta) {
                classSmsMeta.textContent = classSmsRecipients.length
                    ? `کلاس: ${selectedClassName} · ${classSmsRecipients.length.toLocaleString("fa-IR")} شاگرد فعال با موبایل`
                    : `کلاس: ${selectedClassName} · شاگرد فعالی با موبایل یافت نشد`;
            }
            if (btnConfirmClassSms) {
                btnConfirmClassSms.disabled = classSmsRecipients.length === 0;
            }
            if (!classSmsRecipients.length) {
                showClassSmsAlert("برای این کلاس گیرنده‌ای با شماره موبایل معتبر وجود ندارد", false);
            }
        } catch {
            if (classSmsMeta) classSmsMeta.textContent = "خطا در بارگذاری گیرندگان";
            showClassSmsAlert("خطا در ارتباط با سرور", false);
        }
    }

    async function confirmClassSms() {
        const body = (classSmsBody?.value || "").trim();
        if (!body) {
            showClassSmsAlert("متن پیامک را وارد کنید", false);
            return;
        }
        if (!classSmsRecipients.length) {
            showClassSmsAlert("گیرنده‌ای انتخاب نشده است", false);
            return;
        }

        hideClassSmsAlert();
        if (btnConfirmClassSms) btnConfirmClassSms.disabled = true;
        try {
            const result = await PoolApi.post(urls.sendSms, {
                userIds: classSmsRecipients.map((x) => x.userId),
                messageBody: body
            });
            showClassSmsAlert(PoolApi.getMessage(result, "نتیجه ارسال"), PoolApi.isSuccess(result));
            if (PoolApi.isSuccess(result)) {
                if (classSmsBody) classSmsBody.value = "";
                setTimeout(() => classSmsModal?.hide(), 900);
            }
        } catch {
            showClassSmsAlert("خطا در ارتباط با سرور", false);
        } finally {
            if (btnConfirmClassSms) {
                btnConfirmClassSms.disabled = classSmsRecipients.length === 0;
            }
        }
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

    function pickDefaultClass(list) {
        if (!list.length) return null;
        const scheduled = list.find(isScheduledClass);
        if (scheduled) return scheduled;
        return list[0];
    }

    async function loadClasses(keepSelection) {
        if (!keepSelection && classTimetable) {
            classTimetable.innerHTML = '<div class="text-muted small py-3 text-center">در حال بارگذاری...</div>';
        }
        try {
            const result = await PoolApi.post(urls.classes, {});
            if (!PoolApi.isSuccess(result)) {
                const msg = `<div class="text-danger small text-center">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</div>`;
                if (classTimetable) classTimetable.innerHTML = msg;
                studentList.innerHTML = msg;
                return;
            }

            allClasses = result.data || [];
            if (!allClasses.length) {
                const empty = '<div class="text-muted small py-3 text-center">کلاس یا عضویت باشگاهی تعریف نشده است</div>';
                if (classTimetable) classTimetable.innerHTML = empty;
                studentList.innerHTML = empty;
                selectedServiceId = null;
                selectedClassMeta = null;
                selectedClassName = "";
                updateSelectionUi();
                return;
            }

            if (!keepSelection || !selectedServiceId || !allClasses.some((x) => x.companyServiceId === selectedServiceId)) {
                const def = pickDefaultClass(allClasses);
                selectedServiceId = def.companyServiceId;
                selectedClassName = def.serviceName;
                selectedClassMeta = def;
            } else {
                selectedClassMeta = allClasses.find((x) => x.companyServiceId === selectedServiceId) || allClasses[0];
                selectedClassName = selectedClassMeta.serviceName;
            }

            renderTimetable();
            updateSelectionUi();
            await loadStudents();
        } catch {
            const err = '<div class="text-danger small text-center">خطا در بارگذاری</div>';
            if (classTimetable) classTimetable.innerHTML = err;
            studentList.innerHTML = err;
        }
    }

    function studentDisplayName(s) {
        const name = (s.fullName || "").trim();
        if (name) return name;
        return "بدون نام";
    }

    function studentPhone(s) {
        return (s.mobile || "").trim() || "—";
    }

    function studentStatusBadge(s, removed, compact) {
        if (removed) {
            return '<span class="co-chip is-removed">حذف</span>';
        }
        const parts = [];
        if (s.isDebtor) {
            parts.push('<span class="co-chip is-debt">بدهی</span>');
        }
        if (s.status === "فعال") {
            parts.push('<span class="co-chip is-active">فعال</span>');
        } else if (!compact) {
            parts.push('<span class="co-chip is-done">پایان</span>');
        }
        return parts.join("");
    }

    function studentMoneyText(s) {
        if (s.isDebtor) {
            return `${money(s.finalPrice)} · بدهی ${money(s.debtAmount)}`;
        }
        return money(s.finalPrice);
    }

    function studentSessionsCell(s, removed, short) {
        if (s.isOpenAccess) {
            if (short) {
                return PoolApi.formatDate(s.membershipEnd) || "—";
            }
            return `${PoolApi.formatDate(s.membershipStart)} – ${PoolApi.formatDate(s.membershipEnd)}`;
        }
        if (removed) {
            return `${s.attendedSessions}/${s.sessionsBuy}`;
        }
        return `${s.sessionsLeft}/${s.sessionsBuy}`;
    }

    function studentActionButtons(s, removed) {
        const attrs = `data-id="${s.userCompanyServiceId}" data-name="${PoolApi.escapeHtml(studentDisplayName(s))}"`;
        if (removed) {
            return PoolApi.actionIconButton("bi-eye", "جزئیات", "btn-outline-secondary btn-detail", attrs);
        }
        return `${PoolApi.actionIconButton("bi-eye", "جزئیات", "btn-outline-primary btn-detail", attrs)}${PoolApi.actionIconButton("bi-person-x", "حذف", "btn-outline-danger btn-remove-student", attrs)}`;
    }

    function renderStudentMobileList(rows, isOpenAccess) {
        const sessionsLabel = isOpenAccess ? "پایان عضویت" : "جلسات";
        return `
            <div class="co-stu-list">
                ${rows.map((s) => {
                    const removed = s.isRemoved || s.status === "حذف‌شده";
                    const name = studentDisplayName(s);
                    const debtClass = s.isDebtor ? " is-debt" : "";
                    const debtVal = s.isDebtor ? money(s.debtAmount) : "۰";
                    return `
                    <article class="co-stu${removed ? " is-removed" : ""}">
                        <div class="co-stu-head">
                            <div class="co-stu-who">
                                <div class="co-stu-name">${PoolApi.escapeHtml(name)}</div>
                                <div class="co-stu-phone" dir="ltr">${PoolApi.escapeHtml(studentPhone(s))}</div>
                            </div>
                            <div class="co-stu-badges">${studentStatusBadge(s, removed, true)}</div>
                        </div>
                        <div class="co-stu-grid">
                            <div class="co-stu-cell">
                                <span class="co-stu-k">${sessionsLabel}</span>
                                <span class="co-stu-v">${studentSessionsCell(s, removed, true)}</span>
                            </div>
                            <div class="co-stu-cell">
                                <span class="co-stu-k">مبلغ</span>
                                <span class="co-stu-v">${money(s.finalPrice)}</span>
                            </div>
                            <div class="co-stu-cell${debtClass}">
                                <span class="co-stu-k">بدهی</span>
                                <span class="co-stu-v">${debtVal}</span>
                            </div>
                        </div>
                        <div class="co-stu-actions">
                            <button type="button" class="co-stu-btn is-primary btn-detail"
                                data-id="${s.userCompanyServiceId}"
                                data-name="${PoolApi.escapeHtml(name)}">جزئیات</button>
                            ${removed ? "" : `<button type="button" class="co-stu-btn is-danger btn-remove-student"
                                data-id="${s.userCompanyServiceId}"
                                data-name="${PoolApi.escapeHtml(name)}">حذف</button>`}
                        </div>
                    </article>`;
                }).join("")}
            </div>`;
    }

    function renderStudentTable(rows, isOpenAccess) {
        const sessionsHeader = isOpenAccess ? "عضویت" : "جلسات";
        return `
            <div class="student-overview-table-wrap">
                <table class="table table-hover admin-table mb-0 student-overview-table">
                    <thead>
                        <tr>
                            <th class="col-name">شاگرد</th>
                            <th class="col-sessions">${sessionsHeader}</th>
                            <th class="col-money">مبلغ</th>
                            <th class="col-status">وضعیت</th>
                            <th class="col-actions"></th>
                        </tr>
                    </thead>
                    <tbody>
                        ${rows.map((s) => {
                            const removed = s.isRemoved || s.status === "حذف‌شده";
                            return `
                            <tr class="${removed ? "student-removed-row" : ""}">
                                <td class="col-name">
                                    <div class="student-name-line ${removed ? "is-removed" : ""}">${PoolApi.escapeHtml(studentDisplayName(s))}</div>
                                    <div class="student-mobile-line" dir="ltr">${PoolApi.escapeHtml(s.mobile || "—")}</div>
                                </td>
                                <td class="col-sessions">${studentSessionsCell(s, removed, false)}</td>
                                <td class="col-money">${studentMoneyText(s)}</td>
                                <td class="col-status">${studentStatusBadge(s, removed, false)}</td>
                                <td class="col-actions"><div class="d-flex gap-1 justify-content-end">${studentActionButtons(s, removed)}</div></td>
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
            studentList.innerHTML = renderStudentMobileList(rows, isOpenAccess) + renderStudentTable(rows, isOpenAccess);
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
    btnClassSendSms?.addEventListener("click", openClassSmsModal);
    btnConfirmClassSms?.addEventListener("click", confirmClassSms);

    bindSidebarSearch();
    loadClasses();
})();

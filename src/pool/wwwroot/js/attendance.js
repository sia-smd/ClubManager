(function () {
    const urls = {
        todayClasses: "/Attendance/TodayClasses",
        students: "/Attendance/Students",
        mark: "/Attendance/Mark"
    };

    const classList = document.getElementById("classList");
    const studentList = document.getElementById("studentList");
    const studentPanelTitle = document.getElementById("studentPanelTitle");

    let selectedClassId = null;
    let selectedClassName = "";

    function formatTimeRange(start, end) {
        const trim = (t) => {
            let v = (t || "").trim();
            if (!v) return "";
            v = v.replace(/^0(\d)/, "$1");
            return v;
        };
        const s = trim(start);
        const e = trim(end);
        if (!s) return "—";
        return e ? `${s} – ${e}` : s;
    }

    function renderClassCard(c) {
        const open = !!c.isAttendanceOpen;
        const selected = selectedClassId === c.classScheduleId;
        const statusLabel = open ? "ثبت حضور فعال" : "خارج از زمان";
        const statusClass = open ? "is-open" : "is-closed";
        const teachers = (c.teachers || "").trim() || "بدون استاد";
        const days = (c.daysLabel || "").trim() || "بدون برنامه";

        return `
            <button type="button"
                class="attendance-class-card ${selected ? "is-selected" : ""} ${statusClass}"
                data-id="${c.classScheduleId}"
                data-name="${PoolApi.escapeHtml(c.serviceName)}"
                data-open="${open}">
                <div class="attendance-class-card-top">
                    <div class="attendance-class-title">${PoolApi.escapeHtml(c.serviceName)}</div>
                    <span class="attendance-class-badge ${statusClass}">${statusLabel}</span>
                </div>
                <div class="attendance-class-time">
                    <i class="bi bi-clock"></i>
                    <span>${formatTimeRange(c.startTime, c.endTime)}</span>
                </div>
                <div class="attendance-class-meta">
                    <span><i class="bi bi-calendar-week"></i> ${PoolApi.escapeHtml(days)}</span>
                    <span><i class="bi bi-person-workspace"></i> ${PoolApi.escapeHtml(teachers)}</span>
                    <span><i class="bi bi-people"></i> ${c.enrolledCount} شاگرد</span>
                </div>
                ${c.statusMessage ? `<div class="attendance-class-note ${statusClass}">${PoolApi.escapeHtml(c.statusMessage)}</div>` : ""}
            </button>`;
    }

    async function loadClasses() {
        classList.innerHTML = '<div class="text-muted small py-3 text-center">در حال بارگذاری...</div>';
        try {
            const result = await PoolApi.post(urls.todayClasses, {});
            if (!PoolApi.isSuccess(result)) {
                classList.innerHTML = `<div class="text-danger small">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</div>`;
                return;
            }
            const items = result.data || [];
            if (!items.length) {
                classList.innerHTML = `
                    <div class="attendance-empty is-compact">
                        <i class="bi bi-calendar-x"></i>
                        <p>الان کلاسی برای ثبت حضور باز نیست</p>
                        <p class="small text-muted mb-0">فقط کلاس‌هایی که در بازه زمانی حضور (۳۰ دقیقه قبل تا ۳۰ دقیقه بعد) هستند نمایش داده می‌شوند.</p>
                    </div>`;
                return;
            }

            classList.innerHTML = items.map(renderClassCard).join("");

            classList.querySelectorAll(".attendance-class-card").forEach((btn) => {
                btn.addEventListener("click", () => {
                    selectedClassId = parseInt(btn.getAttribute("data-id"), 10);
                    selectedClassName = btn.getAttribute("data-name") || "";
                    loadClasses();
                    loadStudents();
                });
            });
        } catch {
            classList.innerHTML = '<div class="text-danger small">خطا در بارگذاری</div>';
        }
    }

    async function loadStudents() {
        if (!selectedClassId) return;
        const selectedBtn = classList.querySelector(`.attendance-class-card[data-id="${selectedClassId}"]`);
        if (selectedBtn && selectedBtn.getAttribute("data-open") !== "true") {
            studentPanelTitle.textContent = `شاگردان: ${selectedClassName}`;
            studentList.innerHTML = `
                <div class="attendance-empty">
                    <i class="bi bi-hourglass-split"></i>
                    <p>زمان ثبت حضور برای این کلاس باز نیست</p>
                </div>`;
            return;
        }
        studentPanelTitle.textContent = `شاگردان: ${selectedClassName}`;
        studentList.innerHTML = '<div class="text-muted small py-3 text-center">در حال بارگذاری...</div>';
        try {
            const result = await PoolApi.post(urls.students, { classScheduleId: selectedClassId });
            if (!PoolApi.isSuccess(result)) {
                studentList.innerHTML = `<div class="text-danger small">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</div>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                studentList.innerHTML = `
                    <div class="attendance-empty">
                        <i class="bi bi-person-x"></i>
                        <p>شاگرد فعالی یافت نشد</p>
                    </div>`;
                return;
            }
            studentList.innerHTML = `
                <div class="pool-table-wrap">
                    <table class="table table-hover admin-table mb-0 attendance-student-table">
                        <thead><tr>
                            <th class="col-idx">#</th>
                            <th class="col-name">شاگرد</th>
                            <th class="col-session">جلسه</th>
                            <th class="col-left">باقی</th>
                            <th class="col-action"></th>
                        </tr></thead>
                        <tbody>${rows.map((s, i) => `
                            <tr class="${s.isAttendedToday ? "is-present" : ""}">
                                <td class="col-idx">${i + 1}</td>
                                <td class="col-name">
                                    <div class="fw-semibold">${PoolApi.escapeHtml(s.fullName)}</div>
                                    <div class="small text-muted" dir="ltr">${PoolApi.escapeHtml(s.mobile || "—")}</div>
                                </td>
                                <td class="col-session">${s.todaySessionNumber ?? "—"}</td>
                                <td class="col-left">${s.sessionsLeft}</td>
                                <td class="col-action">
                                    ${s.isAttendedToday
                                        ? '<span class="badge bg-success"><i class="bi bi-check-circle-fill"></i> حاضر</span>'
                                        : PoolApi.actionIconButton(
                                            "bi-clipboard-check",
                                            "ثبت حضور",
                                            "btn-primary btn-present",
                                            `data-enrollment="${s.userCompanyServiceId}" data-session="${s.todaySessionId || ""}"`
                                        )}
                                </td>
                            </tr>`).join("")}
                        </tbody>
                    </table>
                </div>`;

            studentList.querySelectorAll(".btn-present").forEach((btn) => {
                btn.addEventListener("click", async () => {
                    btn.disabled = true;
                    const payload = {
                        userCompanyServiceId: parseInt(btn.getAttribute("data-enrollment"), 10),
                        present: true
                    };
                    const sid = btn.getAttribute("data-session");
                    if (sid) payload.userSessionId = parseInt(sid, 10);
                    try {
                        const res = await PoolApi.post(urls.mark, payload);
                        if (PoolApi.isSuccess(res)) {
                            await loadStudents();
                            await loadClasses();
                            return;
                        }
                        await PoolDialog.alert({
                            title: "خطا",
                            message: PoolApi.getMessage(res, "خطا در ثبت حضور"),
                            variant: "danger"
                        });
                    } catch {
                        await PoolDialog.alert({
                            title: "خطا",
                            message: "خطا در ثبت حضور",
                            variant: "danger"
                        });
                    } finally {
                        btn.disabled = false;
                    }
                });
            });
        } catch {
            studentList.innerHTML = '<div class="text-danger small">خطا در بارگذاری</div>';
        }
    }

    loadClasses();
})();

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
                classList.innerHTML = '<div class="text-muted small py-3">امروز کلاسی برنامه‌ریزی نشده است</div>';
                return;
            }
            classList.innerHTML = items.map((c) => `
                <button type="button" class="list-group-item list-group-item-action class-item mb-2 border rounded ${selectedClassId === c.classScheduleId ? "active" : ""} ${c.isAttendanceOpen ? "" : "opacity-75"}"
                    data-id="${c.classScheduleId}" data-name="${PoolApi.escapeHtml(c.serviceName)}" data-open="${c.isAttendanceOpen}">
                    <div class="fw-semibold">${PoolApi.escapeHtml(c.serviceName)}</div>
                    <div class="small text-muted">${PoolApi.escapeHtml(c.daysLabel || "")} · ${c.startTime} – ${c.endTime}</div>
                    <div class="small">${PoolApi.escapeHtml(c.teachers || "بدون استاد")} · ${c.enrolledCount} شاگرد</div>
                    <div class="small ${c.isAttendanceOpen ? "text-success" : "text-warning"}">${PoolApi.escapeHtml(c.statusMessage || "")}</div>
                </button>`).join("");

            classList.querySelectorAll(".class-item").forEach((btn) => {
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
        const selectedBtn = classList.querySelector(`.class-item[data-id="${selectedClassId}"]`);
        if (selectedBtn && selectedBtn.getAttribute("data-open") !== "true") {
            studentPanelTitle.textContent = `شاگردان: ${selectedClassName}`;
            studentList.innerHTML = '<div class="text-warning small py-4 text-center">زمان ثبت حضور برای این کلاس هنوز باز نشده یا بسته شده است</div>';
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
                studentList.innerHTML = '<div class="text-muted small py-4 text-center">شاگرد فعالی یافت نشد</div>';
                return;
            }
            studentList.innerHTML = `
                <div class="table-responsive">
                    <table class="table table-hover admin-table mb-0">
                        <thead><tr>
                            <th>#</th><th>نام</th><th>موبایل</th><th>جلسه</th><th>باقی</th><th></th>
                        </tr></thead>
                        <tbody>${rows.map((s, i) => `
                            <tr class="${s.isAttendedToday ? "table-success" : ""}">
                                <td>${i + 1}</td>
                                <td>${PoolApi.escapeHtml(s.fullName)}</td>
                                <td dir="ltr">${PoolApi.escapeHtml(s.mobile || "—")}</td>
                                <td>${s.todaySessionNumber ?? "—"}</td>
                                <td>${s.sessionsLeft}</td>
                                <td class="text-end">
                                    ${s.isAttendedToday
                                        ? '<span class="badge bg-success"><i class="bi bi-check-circle-fill"></i> حاضر شده</span>'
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

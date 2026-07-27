(function () {
    const urls = {
        list: "/CompanyService/List",
        create: "/CompanyService/Create",
        update: "/CompanyService/Update",
        getSchedule: "/CompanyService/GetSchedule",
        saveSchedule: "/CompanyService/SaveSchedule",
        teachers: "/CompanyService/Teachers",
        addTeacher: "/CompanyService/AddTeacher",
        removeTeacher: "/CompanyService/RemoveTeacher",
        staffOptions: "/CompanyService/StaffOptions"
    };

    const days = [
        { v: 6, t: "شنبه" }, { v: 0, t: "یکشنبه" }, { v: 1, t: "دوشنبه" },
        { v: 2, t: "سه‌شنبه" }, { v: 3, t: "چهارشنبه" }, { v: 4, t: "پنجشنبه" }, { v: 5, t: "جمعه" }
    ];

    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const btnAdd = document.getElementById("btnAdd");
    const sessionInput = document.getElementById("session");
    const priceInput = document.getElementById("price");
    const durationDaysInput = document.getElementById("durationDays");
    const packageStartDisplay = document.getElementById("packageStartDisplay");
    const packageStartHidden = document.getElementById("packageStartDate");
    const packageEndDisplay = document.getElementById("packageEndDisplay");
    const packageEndHidden = document.getElementById("packageEndDate");
    const classScheduleSection = document.getElementById("classScheduleSection");
    const daysOfWeekBox = document.getElementById("daysOfWeekBox");
    const newTeacherSelect = document.getElementById("newTeacherUserId");
    const newTeacherStartDisplay = document.getElementById("newTeacherStartDisplay");
    const newTeacherStartHidden = document.getElementById("newTeacherStartDate");
    const teachersTableWrap = document.getElementById("teachersTableWrap");
    const btnAddTeacher = document.getElementById("btnAddTeacher");
    const addTeacherRow = document.getElementById("addTeacherRow");
    const teacherFormAlert = document.getElementById("teacherFormAlert");
    const removeTeacherModalEl = document.getElementById("removeTeacherModal");
    const removeTeacherModal = removeTeacherModalEl ? bootstrap.Modal.getOrCreateInstance(removeTeacherModalEl) : null;
    const removeTeacherEndDisplay = document.getElementById("removeTeacherEndDisplay");
    const removeTeacherEndHidden = document.getElementById("removeTeacherEndDate");
    const removeTeacherNameEl = document.getElementById("removeTeacherName");
    const btnConfirmRemoveTeacher = document.getElementById("btnConfirmRemoveTeacher");

    let staffOptions = [];
    let pendingTeachers = [];
    let loadedTeachers = [];
    let isEditMode = false;
    let currentCompanyServiceId = 0;
    let datePickerReady = false;
    let packageDatePickersReady = false;
    let removeDatePickerReady = false;
    let pendingRemove = null;
    let allPackages = [];

    if (daysOfWeekBox) {
        daysOfWeekBox.innerHTML = days.map((d) => `
        <div class="form-check">
            <input class="form-check-input day-check" type="checkbox" value="${d.v}" id="day_${d.v}" />
            <label class="form-check-label" for="day_${d.v}">${d.t}</label>
        </div>`).join("");
    }

    function todayIso() {
        const d = new Date();
        const pad = (n) => String(n).padStart(2, "0");
        return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
    }

    function addDaysIso(iso, days) {
        const d = new Date(`${iso}T00:00:00`);
        if (Number.isNaN(d.getTime())) return iso;
        d.setDate(d.getDate() + days);
        const pad = (n) => String(n).padStart(2, "0");
        return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
    }

    function initPackageDatePickers() {
        if (packageDatePickersReady || typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
        if (!packageStartDisplay || !packageEndDisplay) return;
        try {
            new mds.MdsPersianDateTimePicker(packageStartDisplay, {
                targetTextSelector: "#packageStartDisplay",
                targetDateSelector: "#packageStartDate",
                selectedDate: new Date(),
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
            new mds.MdsPersianDateTimePicker(packageEndDisplay, {
                targetTextSelector: "#packageEndDisplay",
                targetDateSelector: "#packageEndDate",
                selectedDate: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000),
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
            packageDatePickersReady = true;
        } catch (err) {
            console.warn("package datepicker init failed", err);
        }
    }

    function setPackageDates(startIso, endIso) {
        initPackageDatePickers();
        const start = startIso || todayIso();
        const end = endIso || addDaysIso(start, 30);
        if (packageStartHidden) packageStartHidden.value = start;
        if (packageEndHidden) packageEndHidden.value = end;
    }

    function resolvePackageDate(hiddenEl, displayEl) {
        const raw = hiddenEl?.value || displayEl?.value || "";
        return normalizeDigits(raw.trim());
    }

    function normalizeDigits(str) {
        const persian = "۰۱۲۳۴۵۶۷۸۹";
        const arabic = "٠١٢٣٤٥٦٧٨٩";
        return String(str).replace(/[۰-۹٠-٩]/g, (ch) => {
            let i = persian.indexOf(ch);
            if (i >= 0) return String(i);
            i = arabic.indexOf(ch);
            return i >= 0 ? String(i) : ch;
        });
    }

    function showTeacherAlert(message) {
        if (!teacherFormAlert) {
            PoolApi.showAlert(formAlert, message);
            return;
        }
        teacherFormAlert.textContent = message;
        teacherFormAlert.classList.remove("d-none", "alert-success");
        teacherFormAlert.classList.add("alert-danger");
        teacherFormAlert.scrollIntoView({ block: "nearest", behavior: "smooth" });
    }

    function hideTeacherAlert() {
        teacherFormAlert?.classList.add("d-none");
    }

    function resolveStartDate() {
        const raw = newTeacherStartHidden?.value || newTeacherStartDisplay?.value || "";
        const normalized = normalizeDigits(raw.trim());
        return normalized || todayIso();
    }

    function initTeacherDatePicker() {
        if (datePickerReady || !newTeacherStartDisplay || typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
        try {
            new mds.MdsPersianDateTimePicker(newTeacherStartDisplay, {
                targetTextSelector: "#newTeacherStartDisplay",
                targetDateSelector: "#newTeacherStartDate",
                selectedDate: new Date(),
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
            datePickerReady = true;
            if (newTeacherStartHidden && !newTeacherStartHidden.value) {
                newTeacherStartHidden.value = todayIso();
            }
        } catch (err) {
            console.warn("teacher datepicker init failed", err);
        }
    }

    function normalizeStaff(option) {
        const id = Number(option.id ?? option.Id ?? 0);
        const name = (option.name ?? option.Name ?? "").trim();
        return { id, name };
    }

    async function loadStaffOptions() {
        if (!newTeacherSelect) return;

        newTeacherSelect.innerHTML = '<option value="">در حال بارگذاری...</option>';
        const result = await PoolApi.post(urls.staffOptions, {});
        if (!PoolApi.isSuccess(result)) {
            newTeacherSelect.innerHTML = '<option value="">خطا در بارگذاری مربیان</option>';
            return;
        }

        staffOptions = (result.data || [])
            .map(normalizeStaff)
            .filter((s) => s.id > 0);

        if (staffOptions.length === 0) {
            newTeacherSelect.innerHTML = '<option value="">مربی فعالی با نقش مربی/استاد/مدرس یافت نشد</option>';
            return;
        }

        newTeacherSelect.innerHTML = '<option value="">انتخاب کنید...</option>' +
            staffOptions.map((s) => {
                const label = s.name || `کاربر ${s.id}`;
                return `<option value="${s.id}">${PoolApi.escapeHtml(label)}</option>`;
            }).join("");
    }

    function toggleScheduleSection() {
        const show = parseInt(sessionInput.value, 10) > 0;
        classScheduleSection.style.display = show ? "" : "none";
        if (show) {
            initTeacherDatePicker();
            loadStaffOptions();
        }
    }

    sessionInput?.addEventListener("input", toggleScheduleSection);

    PoolApi.bindMoneyInput(priceInput);

    function getSelectedDays() {
        return Array.from(document.querySelectorAll(".day-check:checked"))
            .map((el) => parseInt(el.value, 10));
    }

    function setSelectedDays(dayList) {
        const set = new Set(dayList || []);
        document.querySelectorAll(".day-check").forEach((el) => {
            el.checked = set.has(parseInt(el.value, 10));
        });
    }

    function getStaffName(userId) {
        const id = Number(userId);
        const found = staffOptions.find((s) => s.id === id);
        return found?.name || `کاربر ${id}`;
    }

    function formatJalaliDate(value) {
        return PoolApi.formatDate(value);
    }

    function initRemoveTeacherDatePicker() {
        if (removeDatePickerReady || !removeTeacherEndDisplay || typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
        try {
            new mds.MdsPersianDateTimePicker(removeTeacherEndDisplay, {
                targetTextSelector: "#removeTeacherEndDisplay",
                targetDateSelector: "#removeTeacherEndDate",
                selectedDate: new Date(),
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
            removeDatePickerReady = true;
        } catch (err) {
            console.warn("remove teacher datepicker init failed", err);
        }
    }

    function openRemoveTeacherDialog(teacher) {
        pendingRemove = teacher;
        if (removeTeacherNameEl) {
            removeTeacherNameEl.textContent = `استاد «${teacher.teacherName}» از این تاریخ به بعد حذف می‌شود. می‌توانید بعداً دوباره به‌عنوان استاد جدید اضافه کنید.`;
        }
        if (removeTeacherEndHidden) removeTeacherEndHidden.value = todayIso();
        if (removeTeacherEndDisplay) removeTeacherEndDisplay.value = "";
        initRemoveTeacherDatePicker();
        removeTeacherModal?.show();
    }

    function sortTeacherRows(rows) {
        return rows.slice().sort((a, b) => {
            if (a.isActive !== b.isActive) return a.isActive ? -1 : 1;
            const aStart = a.startDate || "";
            const bStart = b.startDate || "";
            return bStart.localeCompare(aStart);
        });
    }

    function renderTeachersTable() {
        const rawRows = isEditMode ? loadedTeachers : pendingTeachers.map((t, i) => ({
            id: `pending-${i}`,
            userId: t.userId,
            teacherName: getStaffName(t.userId),
            startDate: t.startDate,
            endDate: null,
            isActive: true,
            sessionsMarked: 0,
            isPending: true
        }));

        const rows = sortTeacherRows(rawRows);

        if (!rows.length) {
            teachersTableWrap.innerHTML = '<div class="text-muted small text-center py-2">استادی ثبت نشده</div>';
            return;
        }

        teachersTableWrap.innerHTML = `
            <div class="pool-table-wrap">
                <table class="table table-sm table-hover mb-0 teacher-history-table">
                    <thead>
                        <tr>
                            <th>استاد</th>
                            <th>از تاریخ</th>
                            <th>تا تاریخ</th>
                            <th>جلسات</th>
                            <th>وضعیت</th>
                            <th></th>
                        </tr>
                    </thead>
                    <tbody>
                        ${rows.map((t) => {
                            const removed = !t.isActive;
                            const rowClass = removed ? "teacher-removed" : "";
                            const statusBadge = t.isActive
                                ? '<span class="badge bg-success">فعال</span>'
                                : '<span class="badge bg-secondary">حذف‌شده</span>';
                            const endCell = removed
                                ? formatJalaliDate(t.endDate)
                                : '<span class="text-muted">—</span>';
                            const sessionsCell = removed
                                ? `<span class="fw-semibold">${t.sessionsMarked ?? 0}</span> <span class="small text-muted">جلسه</span>`
                                : (t.sessionsMarked ?? 0);
                            const removeBtn = t.isActive
                                ? PoolApi.actionIconButton(
                                    "bi-person-dash",
                                    "حذف استاد",
                                    "btn-outline-danger btn-remove-teacher",
                                    `data-id="${t.id}" data-pending="${t.isPending ? "1" : "0"}" data-name="${PoolApi.escapeHtml(t.teacherName)}"`
                                )
                                : `<span class="small text-muted">سابقه</span>`;
                            const nameExtra = removed
                                ? '<div class="small text-muted">همکاری قبلی</div>'
                                : "";
                            return `
                                <tr class="${rowClass}">
                                    <td class="${removed ? "text-decoration-line-through text-muted" : "fw-semibold"}">
                                        ${PoolApi.escapeHtml(t.teacherName)}${nameExtra}
                                    </td>
                                    <td>${formatJalaliDate(t.startDate)}</td>
                                    <td>${endCell}</td>
                                    <td>${sessionsCell}</td>
                                    <td>${statusBadge}</td>
                                    <td class="text-end">${removeBtn}</td>
                                </tr>`;
                        }).join("")}
                    </tbody>
                </table>
            </div>`;

        teachersTableWrap.querySelectorAll(".btn-remove-teacher").forEach((btn) => {
            btn.addEventListener("click", () => {
                const id = btn.getAttribute("data-id");
                const isPending = btn.getAttribute("data-pending") === "1";
                const name = btn.getAttribute("data-name") || "";
                if (isPending) {
                    const idx = parseInt(id.replace("pending-", ""), 10);
                    pendingTeachers.splice(idx, 1);
                    renderTeachersTable();
                    return;
                }
                openRemoveTeacherDialog({
                    id: parseInt(id, 10),
                    teacherName: name,
                    isPending: false
                });
            });
        });
    }

    async function loadTeachers(companyServiceId) {
        if (!companyServiceId) {
            loadedTeachers = [];
            renderTeachersTable();
            return;
        }
        try {
            const res = await PoolApi.post(urls.teachers, { companyServiceId });
            loadedTeachers = PoolApi.isSuccess(res) ? (res.data || []) : [];
        } catch {
            loadedTeachers = [];
        }
        renderTeachersTable();
    }

    function resetTeachers() {
        pendingTeachers = [];
        loadedTeachers = [];
        newTeacherSelect.value = "";
        hideTeacherAlert();
        if (newTeacherStartHidden) newTeacherStartHidden.value = todayIso();
        if (newTeacherStartDisplay) newTeacherStartDisplay.value = "";
        renderTeachersTable();
    }

    async function ensureScheduleSaved() {
        if (!currentCompanyServiceId) return false;
        const current = allPackages.find((p) => p.id === currentCompanyServiceId);
        if (current?.isStructureLocked) return true;

        const days = getSelectedDays();
        if (!days.length) {
            showTeacherAlert("ابتدا حداقل یک روز برگزاری کلاس را انتخاب کنید");
            return false;
        }
        const res = await PoolApi.post(urls.saveSchedule, {
            companyServiceId: currentCompanyServiceId,
            daysOfWeek: days,
            startTime: document.getElementById("classStartTime").value || "08:00",
            endTime: document.getElementById("classEndTime").value || "09:30"
        });
        if (!PoolApi.isSuccess(res)) {
            showTeacherAlert(PoolApi.getMessage(res, "خطا در ذخیره برنامه کلاس"));
            return false;
        }
        return true;
    }

    async function addTeacher() {
        hideTeacherAlert();
        const userId = parseInt(newTeacherSelect.value, 10);
        const startDate = resolveStartDate();
        if (!userId || Number.isNaN(userId)) {
            showTeacherAlert("استاد را انتخاب کنید");
            return;
        }

        if (isEditMode && currentCompanyServiceId > 0) {
            btnAddTeacher.disabled = true;
            try {
                const scheduleOk = await ensureScheduleSaved();
                if (!scheduleOk) return;

                const res = await PoolApi.post(urls.addTeacher, {
                    companyServiceId: currentCompanyServiceId,
                    userId,
                    startDate
                });
                if (!PoolApi.isSuccess(res)) {
                    showTeacherAlert(PoolApi.getMessage(res, "خطا در افزودن استاد"));
                    return;
                }
                newTeacherSelect.value = "";
                if (res.data) {
                    loadedTeachers = [res.data, ...loadedTeachers.filter((t) => t.id !== res.data.id)];
                } else {
                    await loadTeachers(currentCompanyServiceId);
                }
                renderTeachersTable();
            } catch {
                showTeacherAlert("خطا در ارتباط با سرور");
            } finally {
                btnAddTeacher.disabled = false;
            }
            return;
        }

        if (pendingTeachers.some((t) => t.userId === userId)) {
            showTeacherAlert("این استاد در لیست فعال است. اگر قبلاً حذف شده، نیازی به کار دیگری نیست.");
            return;
        }
        pendingTeachers.push({ userId, startDate });
        newTeacherSelect.value = "";
        renderTeachersTable();
    }

    async function confirmRemoveTeacher() {
        if (!pendingRemove || pendingRemove.isPending) return;

        const endDate = removeTeacherEndHidden?.value || removeTeacherEndDisplay?.value || todayIso();
        btnConfirmRemoveTeacher.disabled = true;
        try {
            const res = await PoolApi.post(urls.removeTeacher, {
                classTeacherId: pendingRemove.id,
                endDate
            });
            if (!PoolApi.isSuccess(res)) {
                showTeacherAlert(PoolApi.getMessage(res, "خطا در حذف استاد"));
                return;
            }
            hideTeacherAlert();
            removeTeacherModal?.hide();
            pendingRemove = null;
            await loadTeachers(currentCompanyServiceId);
        } catch {
            showTeacherAlert("خطا در ارتباط با سرور");
        } finally {
            btnConfirmRemoveTeacher.disabled = false;
        }
    }

    btnConfirmRemoveTeacher?.addEventListener("click", confirmRemoveTeacher);

    addTeacherRow?.addEventListener("click", function (e) {
        const btn = e.target.closest("#btnAddTeacher");
        if (!btn) return;
        e.preventDefault();
        e.stopPropagation();
        addTeacher();
    });

    addTeacherRow?.addEventListener("keydown", function (e) {
        if (e.key === "Enter") {
            e.preventDefault();
            addTeacher();
        }
    });

    function normalizePackage(item) {
        return {
            id: item.id ?? item.Id,
            serviceName: item.serviceName ?? item.ServiceName ?? "",
            price: item.price ?? item.Price ?? 0,
            session: item.session ?? item.Session,
            durationDays: item.durationDays ?? item.DurationDays,
            startDate: item.startDate ?? item.StartDate ?? "",
            endDate: item.endDate ?? item.EndDate ?? "",
            description: item.description ?? item.Description ?? "",
            isActive: item.isActive ?? item.IsActive,
            isStructureLocked: !!(item.isStructureLocked ?? item.IsStructureLocked)
        };
    }

    let table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("serviceName", "نام پکیج"),
            PoolTable.col.money("price", "قیمت"),
            PoolTable.col.text("session", "جلسه"),
            PoolTable.col.text("durationDays", "مدت (روز)"),
            {
                key: "period",
                title: "بازه",
                render: (r) => {
                    const a = PoolApi.formatDate(r.startDate);
                    const b = PoolApi.formatDate(r.endDate);
                    if (!a && !b) return "—";
                    return `${a || "—"} تا ${b || "—"}`;
                }
            },
            PoolTable.col.status("isActive"),
            PoolTable.col.edit()
        ],
        emptyText: "پکیجی ثبت نشده است",
        onEdit: (item) => openModal("edit", item),
        onStatusChange: PoolApi.createStatusToggle({
            getTable: () => table,
            url: "/CompanyService/SetActive",
            buildPayload: (row, isActive) => ({ id: row.id, isActive })
        })
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            allPackages = (result.data || []).map(normalizePackage);
            table.setData(allPackages);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function setStructureLock(locked) {
        const disable = !!locked;
        const ids = [
            "session", "durationDays", "description", "isActive",
            "classStartTime", "classEndTime",
            "packageStartDisplay", "packageEndDisplay"
        ];
        ids.forEach((id) => {
            const el = document.getElementById(id);
            if (el) el.disabled = disable;
        });
        document.querySelectorAll(".day-check").forEach((el) => {
            el.disabled = disable;
        });
        let hint = document.getElementById("structureLockHint");
        if (disable) {
            if (!hint) {
                hint = document.createElement("div");
                hint.id = "structureLockHint";
                hint.className = "alert alert-warning py-2 small mb-3";
                form?.querySelector(".modal-body")?.prepend(hint);
            }
            hint.textContent = "این پکیج خریدار دارد؛ فقط نام و قیمت قابل ویرایش است.";
            hint.classList.remove("d-none");
        } else if (hint) {
            hint.classList.add("d-none");
        }
    }

    async function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        isEditMode = mode === "edit";
        currentCompanyServiceId = isEditMode ? item.id : 0;
        recordId.value = isEditMode ? item.id : "0";
        modalTitle.textContent = isEditMode ? "ویرایش پکیج" : "افزودن پکیج";
        document.getElementById("serviceName").value = item?.serviceName || "";
        document.getElementById("price").value = item?.price ? PoolApi.formatMoney(item.price, { forInput: true }) : "";
        sessionInput.value = item?.session ?? "";
        durationDaysInput.value = item?.durationDays ?? 30;
        document.getElementById("description").value = item?.description || "";
        document.getElementById("isActive").checked = item?.isActive !== false;
        setSelectedDays([]);
        resetTeachers();
        document.getElementById("classStartTime").value = "08:00";
        document.getElementById("classEndTime").value = "09:30";
        setPackageDates(
            item?.startDate || todayIso(),
            item?.endDate || addDaysIso(item?.startDate || todayIso(), Number(item?.durationDays) || 30)
        );
        toggleScheduleSection();
        setStructureLock(isEditMode && item?.isStructureLocked);

        if (isEditMode && item?.id && parseInt(sessionInput.value, 10) > 0) {
            try {
                const res = await PoolApi.post(urls.getSchedule, { companyServiceId: item.id });
                if (PoolApi.isSuccess(res) && res.data) {
                    setSelectedDays(res.data.daysOfWeek);
                    document.getElementById("classStartTime").value = res.data.startTime || "08:00";
                    document.getElementById("classEndTime").value = res.data.endTime || "09:30";
                    loadedTeachers = res.data.teachers || [];
                    renderTeachersTable();
                } else {
                    await loadTeachers(item.id);
                }
            } catch {
                await loadTeachers(item.id);
            }
            // بعد از لود برنامه، قفل روزها را دوباره اعمال کن
            setStructureLock(!!item?.isStructureLocked);
        }

        modal?.show();
    }

    if (btnAdd) {
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openModal("add", null);
        });
    }

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;
        const isEdit = parseInt(recordId.value, 10) > 0;
        const current = isEdit ? allPackages.find((p) => p.id === parseInt(recordId.value, 10)) : null;
        const locked = !!(current?.isStructureLocked);

        if (locked) {
            const payload = {
                id: parseInt(recordId.value, 10),
                serviceName: document.getElementById("serviceName").value.trim(),
                price: PoolApi.parseMoney(document.getElementById("price").value),
                session: current.session ?? null,
                durationDays: current.durationDays ?? 30,
                startDate: current.startDate,
                endDate: current.endDate,
                description: current.description || null,
                isActive: current.isActive !== false
            };
            try {
                const result = await PoolApi.post(urls.update, payload);
                if (PoolApi.isSuccess(result)) {
                    modal?.hide();
                    await loadTable();
                    return;
                }
                PoolApi.showAlert(formAlert, PoolApi.getMessage(result, "خطا در ذخیره"));
            } catch {
                PoolApi.showAlert(formAlert, "خطا در ارتباط با سرور");
            } finally {
                btn.disabled = false;
            }
            return;
        }

        const sessionVal = sessionInput.value;
        const daysVal = durationDaysInput.value;
        const sessionNum = sessionVal ? parseInt(sessionVal, 10) : null;
        const durationDays = daysVal ? parseInt(daysVal, 10) : 0;
        const startDate = resolvePackageDate(packageStartHidden, packageStartDisplay);
        const endDate = resolvePackageDate(packageEndHidden, packageEndDisplay);

        if (!durationDays || durationDays <= 0) {
            PoolApi.showAlert(formAlert, "تعداد روز استفاده الزامی است");
            btn.disabled = false;
            return;
        }
        if (!startDate || !endDate) {
            PoolApi.showAlert(formAlert, "تاریخ شروع و پایان الزامی است");
            btn.disabled = false;
            return;
        }

        const payload = {
            serviceName: document.getElementById("serviceName").value.trim(),
            price: PoolApi.parseMoney(document.getElementById("price").value),
            session: sessionNum,
            durationDays,
            startDate,
            endDate,
            description: document.getElementById("description").value.trim() || null,
            isActive: document.getElementById("isActive").checked
        };

        if (sessionNum > 0) {
            payload.daysOfWeek = getSelectedDays();
            payload.classStartTime = document.getElementById("classStartTime").value;
            payload.classEndTime = document.getElementById("classEndTime").value;
            if (!isEdit && pendingTeachers.length > 0) {
                payload.teachers = pendingTeachers.map((t) => ({
                    userId: t.userId,
                    startDate: t.startDate
                }));
            }
        }

        if (isEdit) payload.id = parseInt(recordId.value, 10);

        try {
            const result = await PoolApi.post(isEdit ? urls.update : urls.create, payload);
            if (PoolApi.isSuccess(result)) {
                modal?.hide();
                await loadTable();
                return;
            }
            PoolApi.showAlert(formAlert, PoolApi.getMessage(result, "خطا در ذخیره"));
        } catch {
            PoolApi.showAlert(formAlert, "خطا در ارتباط با سرور");
        } finally {
            btn.disabled = false;
        }
    });

    loadTable();
})();

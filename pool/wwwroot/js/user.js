(function () {
    const urls = {
        list: "/User/List",
        roles: "/User/GetRoles",
        create: "/User/CreateUser",
        update: "/User/UpdateUser",
        checkNationalId: "/User/CheckNationalId",
        sendSms: "/Subscription/SendSms"
    };
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const modalTitle = document.getElementById("modalTitle");
    const formAlert = document.getElementById("formAlert");
    const roleSelect = document.getElementById("roleId");
    const userIdInput = document.getElementById("userId");
    const btnAdd = document.getElementById("btnAdd");
    const btnSave = document.getElementById("btnSave");
    const firstNameInput = document.getElementById("firstName");
    const lastNameInput = document.getElementById("lastName");
    const nationalIdInput = document.getElementById("nationalId");
    const mobileInput = document.getElementById("mobile");
    const nationalIdHint = document.getElementById("nationalIdHint");
    const passwordInput = document.getElementById("password");
    const passwordFieldWrap = document.getElementById("passwordFieldWrap");
    const passwordHelp = document.getElementById("passwordHelp");
    const userSmsModalEl = document.getElementById("userSmsModal");
    const userSmsModal = userSmsModalEl ? bootstrap.Modal.getOrCreateInstance(userSmsModalEl) : null;

    const profileFields = [firstNameInput, lastNameInput, nationalIdInput, passwordInput].filter(Boolean);

    let identifierCheckTimer = null;
    let editUserId = 0;
    let rolesLoaded = false;
    let roleOptions = [];
    let smsTargetUserId = 0;
    let existingUserMode = false;
    let existingUserInClub = false;
    let allUsers = [];
    let searchTimer = null;

    function digitCount(value) {
        return (PoolApi.normalizeDigits(value || "").match(/\d/g) || []).length;
    }

    function parseLookupResult(result) {
        const data = result?.data ?? result?.Data ?? {};
        return {
            exists: data.exists === true,
            user: data.user ?? data.User ?? null
        };
    }

    function setNationalIdHint(message, visible) {
        if (!nationalIdHint) return;
        if (message) nationalIdHint.textContent = message;
        nationalIdHint.classList.toggle("d-none", !visible);
    }

    function setFieldRequired(el, required) {
        if (!el) return;
        if (required) el.setAttribute("required", "required");
        else el.removeAttribute("required");
    }

    function resetNewUserForm() {
        profileFields.forEach((el) => { el.disabled = false; });
        if (passwordFieldWrap) passwordFieldWrap.classList.remove("d-none");
        setNationalIdHint("", false);
        setFieldRequired(firstNameInput, true);
        setFieldRequired(lastNameInput, true);
        setFieldRequired(nationalIdInput, true);
        setPasswordMode(false);
        if (modalTitle) modalTitle.textContent = "افزودن کاربر جدید";
        if (btnSave) btnSave.disabled = false;
        existingUserMode = false;
        existingUserInClub = false;
    }

    function setExistingUserMode(active, user) {
        if (editUserId > 0 || !active) {
            resetNewUserForm();
            return;
        }

        existingUserMode = true;
        existingUserInClub = !!(user?.alreadyInCompany);
        const isSystemSuperAdmin = !!(user?.isSystemSuperAdmin);

        if (isSystemSuperAdmin) {
            profileFields.forEach((el) => { el.disabled = true; });
            if (mobileInput) mobileInput.disabled = false;
            setFieldRequired(firstNameInput, false);
            setFieldRequired(lastNameInput, false);
            setFieldRequired(nationalIdInput, false);
            setFieldRequired(passwordInput, false);
            if (passwordFieldWrap) passwordFieldWrap.classList.add("d-none");
            setNationalIdHint("این حساب سوپرادمین سیستم است و نمی‌توان آن را به باشگاه اضافه کرد.", true);
            if (btnSave) btnSave.disabled = true;
            if (modalTitle) modalTitle.textContent = "افزودن کاربر";
            existingUserMode = false;
            return;
        }

        profileFields.forEach((el) => { el.disabled = true; });
        setFieldRequired(firstNameInput, false);
        setFieldRequired(lastNameInput, false);
        setFieldRequired(nationalIdInput, false);
        setFieldRequired(passwordInput, false);

        if (firstNameInput) firstNameInput.value = user?.firstName || "";
        if (lastNameInput) lastNameInput.value = user?.lastName || "";
        if (nationalIdInput) nationalIdInput.value = user?.nationalId || "";
        if (passwordInput) passwordInput.value = "";
        if (passwordFieldWrap) passwordFieldWrap.classList.add("d-none");

        if (existingUserInClub) {
            const roleLabel = user?.clubRoleName ? `«${user.clubRoleName}»` : "عضو";
            setNationalIdHint(
                `این شخص قبلاً در باشگاه شما با نقش ${roleLabel} ثبت شده است. برای تغییر نقش، از ویرایش استفاده کنید.`,
                true
            );
            if (btnSave) btnSave.disabled = true;
        } else {
            setNationalIdHint("این شخص در سامانه ثبت شده — فقط نقش او در این باشگاه را انتخاب کنید.", true);
            if (btnSave) btnSave.disabled = false;
        }

        if (modalTitle) modalTitle.textContent = "افزودن عضو موجود به باشگاه";
    }

    async function checkIdentifiers() {
        if (editUserId > 0) {
            resetNewUserForm();
            return;
        }

        const nationalId = nationalIdInput?.value.trim() || "";
        const mobile = mobileInput?.value.trim() || "";
        const nationalDigits = digitCount(nationalId);
        const mobileDigits = digitCount(mobile);

        if (nationalDigits < 8 && mobileDigits < 10) {
            resetNewUserForm();
            return;
        }

        try {
            const result = await PoolApi.post(urls.checkNationalId, {
                nationalId: nationalId || null,
                mobile: mobile || null,
                excludeUserId: null
            });

            if (!PoolApi.isSuccess(result)) {
                resetNewUserForm();
                return;
            }

            const lookup = parseLookupResult(result);
            if (lookup.exists) {
                setExistingUserMode(true, lookup.user || {
                    mobile,
                    firstName: "",
                    lastName: "",
                    nationalId: "",
                    alreadyInCompany: false
                });
            } else {
                resetNewUserForm();
            }
        } catch {
            resetNewUserForm();
        }
    }

    function scheduleIdentifierCheck() {
        clearTimeout(identifierCheckTimer);
        identifierCheckTimer = setTimeout(checkIdentifiers, 350);
    }

    if (nationalIdInput) {
        nationalIdInput.addEventListener("input", scheduleIdentifierCheck);
        nationalIdInput.addEventListener("blur", checkIdentifiers);
    }

    if (mobileInput) {
        mobileInput.addEventListener("input", scheduleIdentifierCheck);
        mobileInput.addEventListener("blur", checkIdentifiers);
    }

    function normalizeRole(role) {
        return {
            id: role.id ?? role.Id,
            farsiName: role.farsiName ?? role.FarsiName,
            roleName: role.roleName ?? role.RoleName
        };
    }

    async function loadRoles(force) {
        if (rolesLoaded && !force) return;
        try {
            const result = await PoolApi.post(urls.roles, {});
            if (!PoolApi.isSuccess(result)) return;

            const roles = (result.data || [])
                .map(normalizeRole)
                .filter((r) => r.id > 0 && (r.roleName || "").toLowerCase() !== "superadmin");
            roleOptions = roles;
            roleSelect.innerHTML = '<option value="">انتخاب نقش...</option>' +
                roles.map(r => {
                    const label = r.farsiName || r.roleName || ("نقش " + r.id);
                    return `<option value="${r.id}">${PoolApi.escapeHtml(label)}</option>`;
                }).join("");
            rolesLoaded = roles.length > 0;
            populateSearchRoleFilter(roles);
        } catch {
            roleSelect.innerHTML = '<option value="">خطا در بارگذاری نقش‌ها</option>';
            rolesLoaded = false;
        }
    }

    function populateSearchRoleFilter(roles) {
        const sel = document.getElementById("userSearchRole");
        if (!sel) return;
        const current = sel.value;
        sel.innerHTML = '<option value="">همه نقش‌ها</option>' +
            (roles || []).map((r) => {
                const label = r.farsiName || r.roleName || ("نقش " + r.id);
                return `<option value="${r.id}">${PoolApi.escapeHtml(label)}</option>`;
            }).join("");
        if (current && [...sel.options].some((o) => o.value === current)) {
            sel.value = current;
        }
    }

    function normalizeSearchText(value) {
        return PoolApi.normalizeDigits(String(value || ""))
            .toLowerCase()
            .replace(/\s+/g, " ")
            .trim();
    }

    function getFilteredUsers() {
        const q = normalizeSearchText(document.getElementById("userSearchInput")?.value || "");
        const roleId = parseInt(document.getElementById("userSearchRole")?.value || "", 10);
        return allUsers.filter((u) => {
            if (roleId > 0 && Number(u.roleId) !== roleId) return false;
            if (!q) return true;
            const hay = normalizeSearchText([
                u.firstName,
                u.lastName,
                `${u.firstName || ""} ${u.lastName || ""}`,
                u.mobile,
                u.nationalId,
                u.roleFarsiName,
                u.roleName
            ].join(" "));
            return hay.includes(q);
        });
    }

    function updateSearchCount(filteredLength) {
        const el = document.getElementById("userSearchCount");
        if (!el) return;
        const total = allUsers.length;
        const hasFilter = !!(document.getElementById("userSearchInput")?.value.trim()
            || document.getElementById("userSearchRole")?.value);
        if (!total) {
            el.textContent = "";
            return;
        }
        if (!hasFilter) {
            el.textContent = `${total.toLocaleString("fa-IR")} کاربر`;
            return;
        }
        el.textContent = `${filteredLength.toLocaleString("fa-IR")} از ${total.toLocaleString("fa-IR")} کاربر`;
    }

    function applyUserFilters() {
        const filtered = getFilteredUsers();
        table.setData(filtered);
        updateSearchCount(filtered.length);
    }

    let table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("firstName", "نام"),
            PoolTable.col.text("lastName", "نام خانوادگی"),
            PoolTable.col.text("mobile", "موبایل"),
            PoolTable.col.text("nationalId", "کد ملی"),
            {
                title: "نقش",
                render: (row) => PoolApi.escapeHtml(row.roleFarsiName || row.roleName || "—")
            },
            PoolTable.col.status("isActive"),
            {
                title: "",
                align: "center",
                className: "text-center text-nowrap",
                width: "88px",
                render: (row) => {
                    const name = PoolApi.escapeHtml(((row.firstName || "") + " " + (row.lastName || "")).trim() || "کاربر");
                    const mobile = PoolApi.escapeHtml(row.mobile || "");
                    return `<div class="d-flex gap-1 justify-content-center pool-table-actions">
                        ${PoolApi.actionIconButton("bi-pencil-square", "ویرایش", "btn-outline-primary btn-user-edit", `data-id="${row.id}"`)}
                        ${PoolApi.actionIconButton("bi-chat-left-text-fill", "ارسال پیامک", "btn-outline-success btn-user-sms", `data-id="${row.id}" data-name="${name}" data-mobile="${mobile}"`)}
                    </div>`;
                }
            }
        ],
        emptyText: "کاربری ثبت نشده است",
        onStatusChange: PoolApi.createStatusToggle({
            getTable: () => table,
            url: "/User/SetActive",
            buildPayload: (row, isActive) => ({ id: row.id, isActive })
        })
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                allUsers = [];
                table.setError(PoolApi.getMessage(result));
                updateSearchCount(0);
                return;
            }
            allUsers = result.data || [];
            applyUserFilters();
        } catch {
            allUsers = [];
            table.setError("خطا در ارتباط با سرور");
            updateSearchCount(0);
        }
    }

    document.getElementById("userSearchInput")?.addEventListener("input", () => {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(applyUserFilters, 250);
    });
    document.getElementById("userSearchRole")?.addEventListener("change", applyUserFilters);
    document.getElementById("userSearchClear")?.addEventListener("click", () => {
        const input = document.getElementById("userSearchInput");
        const role = document.getElementById("userSearchRole");
        if (input) input.value = "";
        if (role) role.value = "";
        applyUserFilters();
        input?.focus();
    });
    document.getElementById("userSearchReload")?.addEventListener("click", () => {
        loadTable();
    });

    function setPasswordMode(isEdit) {
        if (!passwordInput || existingUserMode) return;
        if (isEdit) {
            passwordInput.value = "";
            passwordInput.removeAttribute("required");
            if (passwordHelp) passwordHelp.textContent = "اگر رمز را خالی بگذارید، رمز قبلی حفظ می‌شود.";
        } else {
            passwordInput.setAttribute("required", "required");
            if (passwordHelp) passwordHelp.textContent = "برای کاربر جدید، وارد کردن رمز عبور الزامی است.";
        }
    }

    async function openAddModal() {
        PoolApi.hideAlert(formAlert);
        form.reset();
        editUserId = 0;
        if (userIdInput) userIdInput.value = "0";
        resetNewUserForm();
        await loadRoles(true);
        modal?.show();
    }

    async function openEditModal(userId) {
        const row = (table?.getData() || []).find((x) => x.id === userId);
        if (!row) return;

        PoolApi.hideAlert(formAlert);
        form.reset();
        editUserId = userId;
        existingUserMode = false;
        existingUserInClub = false;
        if (userIdInput) userIdInput.value = String(userId);
        if (modalTitle) modalTitle.textContent = "ویرایش کاربر";
        await loadRoles(true);

        firstNameInput.value = row.firstName || "";
        lastNameInput.value = row.lastName || "";
        mobileInput.value = row.mobile || "";
        nationalIdInput.value = row.nationalId || "";
        const matchedRole = roleOptions.find((r) =>
            (row.roleId && r.id === row.roleId)
            || ((row.roleName || "").trim() && (r.roleName || "").trim() === (row.roleName || "").trim())
            || ((row.roleFarsiName || "").trim() && (r.farsiName || "").trim() === (row.roleFarsiName || "").trim()));
        roleSelect.value = matchedRole ? String(matchedRole.id) : (row.roleId ? String(row.roleId) : "");
        if (passwordFieldWrap) passwordFieldWrap.classList.remove("d-none");
        profileFields.forEach((el) => { el.disabled = false; });
        setNationalIdHint("", false);
        setFieldRequired(firstNameInput, true);
        setFieldRequired(lastNameInput, true);
        setFieldRequired(nationalIdInput, true);
        setPasswordMode(true);
        if (btnSave) btnSave.disabled = false;
        modal?.show();
    }

    function openSmsModal(userId, name, mobile) {
        smsTargetUserId = userId;
        document.getElementById("userSmsModalTitle").textContent = "ارسال پیامک";
        const targetEl = document.getElementById("userSmsTarget");
        if (targetEl) {
            targetEl.innerHTML = `گیرنده: <strong>${name}</strong>${mobile ? ` — <span dir="ltr">${mobile}</span>` : ""}`;
        }
        document.getElementById("userSmsBody").value = "";
        const alertEl = document.getElementById("userSmsAlert");
        if (alertEl) alertEl.classList.add("d-none");
        userSmsModal?.show();
    }

    if (btnAdd) {
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن کاربر';
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openAddModal();
        });
    }

    document.getElementById("poolTable")?.addEventListener("click", function (e) {
        const editBtn = e.target.closest(".btn-user-edit");
        if (editBtn) {
            const id = parseInt(editBtn.getAttribute("data-id"), 10);
            if (!Number.isNaN(id) && id > 0) openEditModal(id);
            return;
        }

        const smsBtn = e.target.closest(".btn-user-sms");
        if (smsBtn) {
            const id = parseInt(smsBtn.getAttribute("data-id"), 10);
            if (!Number.isNaN(id) && id > 0) {
                openSmsModal(id, smsBtn.getAttribute("data-name") || "کاربر", smsBtn.getAttribute("data-mobile") || "");
            }
        }
    });

    document.getElementById("btnUserSmsSend")?.addEventListener("click", async () => {
        const body = document.getElementById("userSmsBody")?.value.trim() || "";
        const alertEl = document.getElementById("userSmsAlert");
        const btn = document.getElementById("btnUserSmsSend");
        if (!body) {
            if (alertEl) {
                alertEl.textContent = "متن پیامک را وارد کنید";
                alertEl.classList.remove("d-none");
            }
            return;
        }
        btn.disabled = true;
        try {
            const result = await PoolApi.post(urls.sendSms, {
                userIds: [smsTargetUserId],
                messageBody: body
            });
            if (PoolApi.isSuccess(result)) {
                userSmsModal?.hide();
                await PoolDialog.alert({
                    title: "موفق",
                    message: PoolApi.getMessage(result, "پیامک ارسال شد"),
                    variant: "success"
                });
                return;
            }
            if (alertEl) {
                alertEl.textContent = PoolApi.getMessage(result, "خطا در ارسال پیامک");
                alertEl.classList.remove("d-none");
            }
        } catch {
            if (alertEl) {
                alertEl.textContent = "خطا در ارتباط با سرور";
                alertEl.classList.remove("d-none");
            }
        } finally {
            btn.disabled = false;
        }
    });

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);

        if (existingUserInClub) {
            PoolApi.showAlert(formAlert, "این شخص قبلاً در باشگاه شما عضو است.");
            return;
        }

        btnSave.disabled = true;

        const roleId = parseInt(roleSelect.value, 10);
        if (!roleId || Number.isNaN(roleId)) {
            PoolApi.showAlert(formAlert, "لطفاً نقش را از لیست انتخاب کنید");
            btnSave.disabled = false;
            return;
        }

        const payload = {
            firstName: firstNameInput?.value.trim() || "",
            lastName: lastNameInput?.value.trim() || "",
            mobile: mobileInput?.value.trim() || "",
            nationalId: nationalIdInput?.value.trim() || "",
            password: passwordInput?.value || "",
            roleId
        };

        if (editUserId > 0) {
            payload.userId = editUserId;
        }

        try {
            const result = await PoolApi.post(editUserId > 0 ? urls.update : urls.create, payload);
            if (PoolApi.isSuccess(result)) {
                modal?.hide();
                await loadTable();
                return;
            }
            PoolApi.showAlert(formAlert, PoolApi.getMessage(result, "خطا در ذخیره"));
        } catch {
            PoolApi.showAlert(formAlert, "خطا در ارتباط با سرور");
        } finally {
            btnSave.disabled = existingUserInClub;
        }
    });

    loadRoles(true);
    loadTable();
})();

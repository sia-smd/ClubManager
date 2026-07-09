(function () {
    const urls = {
        list: "/User/List",
        roles: "/User/GetRoles",
        create: "/User/CreateUser",
        update: "/User/UpdateUser",
        remove: "/User/DeleteUser",
        checkNationalId: "/User/CheckNationalId"
    };
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const modalTitle = document.getElementById("modalTitle");
    const formAlert = document.getElementById("formAlert");
    const roleSelect = document.getElementById("roleId");
    const userIdInput = document.getElementById("userId");
    const btnAdd = document.getElementById("btnAdd");
    const nationalIdInput = document.getElementById("nationalId");
    const mobileInput = document.getElementById("mobile");
    const nationalIdHint = document.getElementById("nationalIdHint");
    const passwordInput = document.getElementById("password");
    const passwordHelp = document.getElementById("passwordHelp");

    let identifierCheckTimer = null;
    let editUserId = 0;
    let rolesLoaded = false;
    let roleOptions = [];

    function setNationalIdHint(visible) {
        if (!nationalIdHint) return;
        nationalIdHint.classList.toggle("d-none", !visible);
    }

    async function checkIdentifiers() {
        const nationalId = nationalIdInput?.value.trim() || "";
        const mobile = mobileInput?.value.trim() || "";

        if ((!nationalId || nationalId.length < 8) && (!mobile || mobile.length < 10)) {
            setNationalIdHint(false);
            return;
        }

        try {
            const result = await PoolApi.post(urls.checkNationalId, {
                nationalId: nationalId || null,
                mobile: mobile || null,
                excludeUserId: editUserId > 0 ? editUserId : null
            });
            if (PoolApi.isSuccess(result)) {
                const exists = result.data?.exists === true && !editUserId;
                setNationalIdHint(exists);
                if (exists && passwordInput && !editUserId) {
                    passwordInput.removeAttribute("required");
                } else if (passwordInput && !editUserId) {
                    passwordInput.setAttribute("required", "required");
                }
            }
        } catch {
            setNationalIdHint(false);
        }
    }

    function scheduleIdentifierCheck() {
        clearTimeout(identifierCheckTimer);
        identifierCheckTimer = setTimeout(checkIdentifiers, 400);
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

            const roles = (result.data || []).map(normalizeRole).filter((r) => r.id > 0);
            roleOptions = roles;
            roleSelect.innerHTML = '<option value="">انتخاب نقش...</option>' +
                roles.map(r => {
                    const label = r.farsiName || r.roleName || ("نقش " + r.id);
                    return `<option value="${r.id}">${PoolApi.escapeHtml(label)}</option>`;
                }).join("");
            rolesLoaded = roles.length > 0;
        } catch {
            roleSelect.innerHTML = '<option value="">خطا در بارگذاری نقش‌ها</option>';
            rolesLoaded = false;
        }
    }

    const table = PoolTable.createTable({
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
                title: "عملیات",
                align: "center",
                className: "text-center",
                width: "170px",
                render: (row) => `
                    <div class="d-flex gap-2 justify-content-center">
                        <button type="button" class="btn btn-sm btn-outline-primary btn-user-edit" data-id="${row.id}">ویرایش</button>
                        <button type="button" class="btn btn-sm btn-outline-danger btn-user-delete" data-id="${row.id}" data-name="${PoolApi.escapeHtml((row.firstName || "") + " " + (row.lastName || ""))}">حذف</button>
                    </div>`
            }
        ],
        emptyText: "کاربری ثبت نشده است"
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            table.setData(result.data || []);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function setPasswordMode(isEdit) {
        if (!passwordInput) return;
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
        if (modalTitle) modalTitle.textContent = "افزودن کاربر جدید";
        setNationalIdHint(false);
        setPasswordMode(false);
        await loadRoles(true);
        modal?.show();
    }

    async function openEditModal(userId) {
        const row = (table?.getData() || []).find((x) => x.id === userId);
        if (!row) return;

        PoolApi.hideAlert(formAlert);
        form.reset();
        editUserId = userId;
        if (userIdInput) userIdInput.value = String(userId);
        if (modalTitle) modalTitle.textContent = "ویرایش کاربر";
        await loadRoles(true);

        document.getElementById("firstName").value = row.firstName || "";
        document.getElementById("lastName").value = row.lastName || "";
        document.getElementById("mobile").value = row.mobile || "";
        nationalIdInput.value = row.nationalId || "";
        const matchedRole = roleOptions.find((r) =>
            (row.roleId && r.id === row.roleId)
            || ((row.roleName || "").trim() && (r.roleName || "").trim() === (row.roleName || "").trim())
            || ((row.roleFarsiName || "").trim() && (r.farsiName || "").trim() === (row.roleFarsiName || "").trim()));
        roleSelect.value = matchedRole ? String(matchedRole.id) : (row.roleId ? String(row.roleId) : "");
        setNationalIdHint(false);
        setPasswordMode(true);
        modal?.show();
    }

    async function deleteUser(userId) {
        const row = (table?.getData() || []).find((x) => x.id === userId);
        const name = ((row?.firstName || "") + " " + (row?.lastName || "")).trim() || "این کاربر";
        const confirmed = await PoolDialog.confirm({
            title: "حذف کاربر",
            message: `آیا از حذف «${name}» مطمئن هستید؟`,
            confirmText: "بله، حذف شود",
            variant: "danger"
        });
        if (!confirmed) return;

        try {
            const result = await PoolApi.post(urls.remove, { userId });
            if (!PoolApi.isSuccess(result)) {
                await PoolDialog.alert({
                    title: "خطا",
                    message: PoolApi.getMessage(result, "خطا در حذف کاربر"),
                    variant: "danger"
                });
                return;
            }
            await loadTable();
        } catch {
            await PoolDialog.alert({
                title: "خطا",
                message: "خطا در ارتباط با سرور",
                variant: "danger"
            });
        }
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
            if (!Number.isNaN(id) && id > 0) {
                openEditModal(id);
            }
            return;
        }

        const deleteBtn = e.target.closest(".btn-user-delete");
        if (deleteBtn) {
            const id = parseInt(deleteBtn.getAttribute("data-id"), 10);
            if (!Number.isNaN(id) && id > 0) {
                deleteUser(id);
            }
        }
    });

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;

        const roleId = parseInt(roleSelect.value, 10);
        if (!roleId || Number.isNaN(roleId)) {
            PoolApi.showAlert(formAlert, "لطفاً نقش را از لیست انتخاب کنید");
            btn.disabled = false;
            return;
        }

        const payload = {
            firstName: document.getElementById("firstName").value.trim(),
            lastName: document.getElementById("lastName").value.trim(),
            mobile: document.getElementById("mobile").value.trim(),
            nationalId: nationalIdInput.value.trim(),
            password: passwordInput.value,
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
            btn.disabled = false;
        }
    });

    loadRoles(true);
    loadTable();
})();

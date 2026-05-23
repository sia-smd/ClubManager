(function () {
    const urls = {
        list: "/User/List",
        roles: "/User/GetRoles",
        create: "/User/CreateUser",
        checkNationalId: "/User/CheckNationalId"
    };
    const tableBody = document.getElementById("tableBody");
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const roleSelect = document.getElementById("roleId");
    const btnAdd = document.getElementById("btnAdd");
    const nationalIdInput = document.getElementById("nationalId");
    const nationalIdHint = document.getElementById("nationalIdHint");
    const passwordInput = document.getElementById("password");

    let nationalIdCheckTimer = null;

    function setNationalIdHint(visible) {
        if (!nationalIdHint) return;
        nationalIdHint.classList.toggle("d-none", !visible);
    }

    async function checkNationalId() {
        const value = nationalIdInput?.value.trim();
        if (!value || value.length < 8) {
            setNationalIdHint(false);
            return;
        }

        try {
            const result = await PoolApi.post(urls.checkNationalId, { nationalId: value });
            if (PoolApi.isSuccess(result)) {
                const exists = result.data?.exists === true;
                setNationalIdHint(exists);
                if (exists && passwordInput) {
                    passwordInput.removeAttribute("required");
                } else if (passwordInput) {
                    passwordInput.setAttribute("required", "required");
                }
            }
        } catch {
            setNationalIdHint(false);
        }
    }

    if (nationalIdInput) {
        nationalIdInput.addEventListener("input", function () {
            clearTimeout(nationalIdCheckTimer);
            nationalIdCheckTimer = setTimeout(checkNationalId, 400);
        });
        nationalIdInput.addEventListener("blur", checkNationalId);
    }

    async function loadRoles() {
        try {
            const result = await PoolApi.post(urls.roles, {});
            if (!PoolApi.isSuccess(result)) return;

            const roles = result.data || [];
            roleSelect.innerHTML = '<option value="">انتخاب نقش...</option>' +
                roles.map(r => {
                    const label = r.farsiName || r.roleName || ("نقش " + r.id);
                    return `<option value="${r.id}">${PoolApi.escapeHtml(label)}</option>`;
                }).join("");
        } catch {
            roleSelect.innerHTML = '<option value="">خطا در بارگذاری نقش‌ها</option>';
        }
    }

    async function loadTable() {
        tableBody.innerHTML = '<tr><td colspan="7" class="text-center text-muted py-4">در حال بارگذاری...</td></tr>';
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                tableBody.innerHTML = `<tr><td colspan="7" class="text-center text-danger py-4">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</td></tr>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                tableBody.innerHTML = '<tr><td colspan="7" class="text-center text-muted py-4">کاربری ثبت نشده است</td></tr>';
                return;
            }
            tableBody.innerHTML = rows.map((item, i) => `
                <tr>
                    <td>${i + 1}</td>
                    <td>${PoolApi.escapeHtml(item.firstName || "—")}</td>
                    <td>${PoolApi.escapeHtml(item.lastName || "—")}</td>
                    <td>${PoolApi.escapeHtml(item.mobile || "—")}</td>
                    <td>${PoolApi.escapeHtml(item.nationalId || "—")}</td>
                    <td>${PoolApi.escapeHtml(item.roleFarsiName || item.roleName || "—")}</td>
                    <td>${PoolApi.statusBadge(item.isActive)}</td>
                </tr>`).join("");
        } catch {
            tableBody.innerHTML = '<tr><td colspan="7" class="text-center text-danger py-4">خطا در ارتباط با سرور</td></tr>';
        }
    }

    function openAddModal() {
        PoolApi.hideAlert(formAlert);
        form.reset();
        setNationalIdHint(false);
        if (passwordInput) passwordInput.setAttribute("required", "required");
        loadRoles();
        modal?.show();
    }

    if (btnAdd) {
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openAddModal();
        });
    }

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;

        const payload = {
            firstName: document.getElementById("firstName").value.trim(),
            lastName: document.getElementById("lastName").value.trim(),
            mobile: document.getElementById("mobile").value.trim(),
            nationalId: nationalIdInput.value.trim(),
            password: passwordInput.value,
            roleId: parseInt(roleSelect.value, 10)
        };

        try {
            const result = await PoolApi.post(urls.create, payload);
            if (PoolApi.isSuccess(result)) {
                modal?.hide();
                location.reload();
                return;
            }
            PoolApi.showAlert(formAlert, PoolApi.getMessage(result, "خطا در ذخیره"));
        } catch {
            PoolApi.showAlert(formAlert, "خطا در ارتباط با سرور");
        } finally {
            btn.disabled = false;
        }
    });

    loadRoles();
    loadTable();
})();

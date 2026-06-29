(function () {
    const urls = {
        list: "/User/List",
        roles: "/User/GetRoles",
        create: "/User/CreateUser",
        checkNationalId: "/User/CheckNationalId"
    };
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
            PoolTable.col.status("isActive")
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

    loadRoles();
    loadTable();
})();

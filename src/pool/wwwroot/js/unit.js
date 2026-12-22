(function () {
    const urls = {
        list: "/Unit/List",
        create: "/Unit/Create",
        update: "/Unit/Update"
    };

    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const parentSelect = document.getElementById("parentId");
    const btnAdd = document.getElementById("btnAdd");

    let allUnits = [];

    function normalizeUnit(unit) {
        return {
            id: unit.id ?? unit.Id,
            unitName: unit.unitName ?? unit.UnitName,
            parentId: unit.parentId ?? unit.ParentId ?? null,
            parentName: unit.parentName ?? unit.ParentName,
            isActive: unit.isActive ?? unit.IsActive,
            usersCount: unit.usersCount ?? unit.UsersCount ?? 0
        };
    }

    function fillParentOptions(excludeId) {
        const options = allUnits
            .filter((u) => u.id !== excludeId && u.isActive !== false)
            .map((u) => `<option value="${u.id}">${PoolApi.escapeHtml(u.unitName)}</option>`)
            .join("");
        parentSelect.innerHTML = '<option value="">بدون والد</option>' + options;
    }

    let table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("unitName", "نام واحد"),
            PoolTable.col.text("parentName", "واحد والد"),
            PoolTable.col.status("isActive"),
            {
                title: "کاربران فعال",
                align: "center",
                render: (row) => PoolApi.formatMoney(row.usersCount ?? 0)
            },
            PoolTable.col.edit()
        ],
        emptyText: "واحدی ثبت نشده است",
        onEdit: (item) => openModal("edit", item),
        onStatusChange: PoolApi.createStatusToggle({
            getTable: () => table,
            url: urls.update,
            buildPayload: (row, isActive) => {
                const payload = {
                    id: row.id,
                    unitName: row.unitName,
                    isActive
                };
                if (row.parentId) payload.parentId = row.parentId;
                return payload;
            }
        })
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, {});
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            allUnits = (result.data || []).map(normalizeUnit);
            table.setData(allUnits);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        const normalized = item ? normalizeUnit(item) : null;
        const editId = mode === "edit" ? normalized.id : 0;

        recordId.value = editId || "0";
        modalTitle.textContent = mode === "edit" ? "ویرایش واحد" : "افزودن واحد";
        fillParentOptions(editId);
        document.getElementById("unitName").value = normalized?.unitName || "";
        parentSelect.value = normalized?.parentId ? String(normalized.parentId) : "";
        document.getElementById("isActive").checked = normalized?.isActive !== false;
        modal?.show();
    }

    if (btnAdd) {
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن واحد';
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
        const parentRaw = parentSelect.value;
        const payload = {
            unitName: document.getElementById("unitName").value.trim(),
            isActive: document.getElementById("isActive").checked
        };
        if (parentRaw) payload.parentId = parseInt(parentRaw, 10);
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

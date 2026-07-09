(function () {
    const urls = {
        list: "/Bank/List",
        create: "/Bank/Create",
        update: "/Bank/Update",
        remove: "/Bank/Delete"
    };

    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");

    let allBanks = [];

    function normalizeBank(item) {
        return {
            id: item.id ?? item.Id,
            bankName: item.bankName ?? item.BankName ?? "",
            username: item.username ?? item.Username ?? "",
            apiKey: item.apiKey ?? item.ApiKey ?? "",
            securityCode: item.securityCode ?? item.SecurityCode ?? "",
            isActive: item.isActive ?? item.IsActive
        };
    }

    const table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("bankName", "نام بانک"),
            PoolTable.col.text("username", "نام کاربری"),
            PoolTable.col.status("isActive"),
            {
                title: "عملیات",
                align: "center",
                className: "text-center",
                width: "170px",
                render: (row) => `
                    <div class="d-flex gap-2 justify-content-center">
                        <button type="button" class="btn btn-sm btn-outline-primary btn-bank-edit" data-id="${row.id}">ویرایش</button>
                        <button type="button" class="btn btn-sm btn-outline-danger btn-bank-delete" data-id="${row.id}">حذف</button>
                    </div>`
            }
        ],
        emptyText: "بانکی ثبت نشده است"
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            allBanks = (result.data || []).map(normalizeBank);
            table.setData(allBanks);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        const normalized = item ? normalizeBank(item) : null;
        const editId = mode === "edit" ? normalized.id : 0;

        recordId.value = editId || "0";
        modalTitle.textContent = mode === "edit" ? "ویرایش بانک" : "افزودن بانک";
        document.getElementById("bankName").value = normalized?.bankName || "";
        document.getElementById("username").value = normalized?.username || "";
        document.getElementById("apiKey").value = normalized?.apiKey || "";
        document.getElementById("securityCode").value = normalized?.securityCode || "";
        document.getElementById("isActive").checked = normalized?.isActive !== false;
        modal?.show();
    }

    async function deleteBank(id) {
        const row = allBanks.find((x) => x.id === id);
        const name = row?.bankName || "این بانک";
        const confirmed = await PoolDialog.confirm({
            title: "حذف بانک",
            message: `آیا از حذف «${name}» مطمئن هستید؟`,
            confirmText: "بله، حذف شود",
            variant: "danger"
        });
        if (!confirmed) return;

        try {
            const result = await PoolApi.post(urls.remove, { id });
            if (!PoolApi.isSuccess(result)) {
                await PoolDialog.alert({
                    title: "خطا",
                    message: PoolApi.getMessage(result, "خطا در حذف بانک"),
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
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن بانک';
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openModal("add", null);
        });
    }

    document.getElementById("poolTable")?.addEventListener("click", function (e) {
        const editBtn = e.target.closest(".btn-bank-edit");
        if (editBtn) {
            const id = parseInt(editBtn.getAttribute("data-id"), 10);
            const row = allBanks.find((x) => x.id === id);
            if (row) openModal("edit", row);
            return;
        }

        const deleteBtn = e.target.closest(".btn-bank-delete");
        if (deleteBtn) {
            const id = parseInt(deleteBtn.getAttribute("data-id"), 10);
            if (!Number.isNaN(id) && id > 0) deleteBank(id);
        }
    });

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;
        const isEdit = parseInt(recordId.value, 10) > 0;
        const payload = {
            bankName: document.getElementById("bankName").value.trim(),
            username: document.getElementById("username").value.trim() || null,
            apiKey: document.getElementById("apiKey").value.trim() || null,
            securityCode: document.getElementById("securityCode").value.trim() || null,
            isActive: document.getElementById("isActive").checked
        };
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

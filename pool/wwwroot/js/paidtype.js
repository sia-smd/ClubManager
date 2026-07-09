(function () {
    const urls = {
        list: "/PaidType/List",
        create: "/PaidType/Create",
        update: "/PaidType/Update",
        remove: "/PaidType/Delete"
    };

    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const btnAdd = document.getElementById("btnAdd");

    let allPaidTypes = [];

    function normalizePaidType(item) {
        return {
            id: item.id ?? item.Id,
            paidTypeName: item.paidTypeName ?? item.PaidTypeName ?? "",
            isActive: item.isActive ?? item.IsActive
        };
    }

    const table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("paidTypeName", "نام روش پرداخت"),
            PoolTable.col.status("isActive"),
            {
                title: "عملیات",
                align: "center",
                className: "text-center",
                width: "170px",
                render: (row) => `
                    <div class="d-flex gap-2 justify-content-center">
                        <button type="button" class="btn btn-sm btn-outline-primary btn-paidtype-edit" data-id="${row.id}">ویرایش</button>
                        <button type="button" class="btn btn-sm btn-outline-danger btn-paidtype-delete" data-id="${row.id}">حذف</button>
                    </div>`
            }
        ],
        emptyText: "روش پرداختی ثبت نشده است"
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            allPaidTypes = (result.data || []).map(normalizePaidType);
            table.setData(allPaidTypes);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        const normalized = item ? normalizePaidType(item) : null;
        const editId = mode === "edit" ? normalized.id : 0;

        recordId.value = editId || "0";
        modalTitle.textContent = mode === "edit" ? "ویرایش روش پرداخت" : "افزودن روش پرداخت";
        document.getElementById("paidTypeName").value = normalized?.paidTypeName || "";
        document.getElementById("isActive").checked = normalized?.isActive !== false;
        modal?.show();
    }

    async function deletePaidType(id) {
        const row = allPaidTypes.find((x) => x.id === id);
        const name = row?.paidTypeName || "این روش پرداخت";
        const confirmed = await PoolDialog.confirm({
            title: "حذف روش پرداخت",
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
                    message: PoolApi.getMessage(result, "خطا در حذف روش پرداخت"),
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
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن روش پرداخت';
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openModal("add", null);
        });
    }

    document.getElementById("poolTable")?.addEventListener("click", function (e) {
        const editBtn = e.target.closest(".btn-paidtype-edit");
        if (editBtn) {
            const id = parseInt(editBtn.getAttribute("data-id"), 10);
            const row = allPaidTypes.find((x) => x.id === id);
            if (row) openModal("edit", row);
            return;
        }

        const deleteBtn = e.target.closest(".btn-paidtype-delete");
        if (deleteBtn) {
            const id = parseInt(deleteBtn.getAttribute("data-id"), 10);
            if (!Number.isNaN(id) && id > 0) deletePaidType(id);
        }
    });

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;
        const isEdit = parseInt(recordId.value, 10) > 0;
        const payload = {
            paidTypeName: document.getElementById("paidTypeName").value.trim(),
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

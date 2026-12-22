(function () {
    const urls = {
        list: "/PaidType/List",
        create: "/PaidType/Create",
        update: "/PaidType/Update"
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

    let table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("paidTypeName", "نام روش پرداخت"),
            PoolTable.col.status("isActive"),
            PoolTable.col.edit()
        ],
        emptyText: "روش پرداختی ثبت نشده است",
        onEdit: (item) => openModal("edit", item),
        onStatusChange: PoolApi.createStatusToggle({
            getTable: () => table,
            url: urls.update,
            buildPayload: (row, isActive) => ({
                id: row.id,
                paidTypeName: row.paidTypeName,
                isActive
            })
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

    if (btnAdd) {
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن روش پرداخت';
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

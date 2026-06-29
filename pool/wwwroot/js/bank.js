(function () {
    const urls = { list: "/Bank/List", create: "/Bank/Create", update: "/Bank/Update" };
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");

    const table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("bankName", "نام بانک"),
            PoolTable.col.text("username", "نام کاربری"),
            PoolTable.col.status("isActive"),
            PoolTable.col.edit()
        ],
        onEdit: (item) => openModal("edit", item)
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            table.setData(result.data || []);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        recordId.value = mode === "edit" ? item.id : "0";
        modalTitle.textContent = mode === "edit" ? "ویرایش بانک" : "افزودن بانک";
        document.getElementById("bankName").value = item?.bankName || "";
        document.getElementById("username").value = item?.username || "";
        document.getElementById("apiKey").value = item?.apiKey || "";
        document.getElementById("securityCode").value = item?.securityCode || "";
        document.getElementById("isActive").checked = item?.isActive !== false;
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

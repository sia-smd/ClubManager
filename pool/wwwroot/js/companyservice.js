(function () {
    const urls = { list: "/CompanyService/List", create: "/CompanyService/Create", update: "/CompanyService/Update" };
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const btnAdd = document.getElementById("btnAdd");

    const table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("serviceName", "نام پکیج"),
            PoolTable.col.money("price", "قیمت"),
            PoolTable.col.text("session", "جلسه"),
            PoolTable.col.text("durationDays", "مدت (روز)"),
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
        modalTitle.textContent = mode === "edit" ? "ویرایش پکیج" : "افزودن پکیج";
        document.getElementById("serviceName").value = item?.serviceName || "";
        document.getElementById("price").value = item?.price ?? "";
        document.getElementById("session").value = item?.session ?? "";
        document.getElementById("durationDays").value = item?.durationDays ?? "";
        document.getElementById("description").value = item?.description || "";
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
        const sessionVal = document.getElementById("session").value;
        const daysVal = document.getElementById("durationDays").value;
        const payload = {
            serviceName: document.getElementById("serviceName").value.trim(),
            price: parseInt(document.getElementById("price").value, 10) || 0,
            session: sessionVal ? parseInt(sessionVal, 10) : null,
            durationDays: daysVal ? parseInt(daysVal, 10) : null,
            description: document.getElementById("description").value.trim() || null,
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

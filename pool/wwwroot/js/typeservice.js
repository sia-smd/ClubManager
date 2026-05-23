(function () {
    const urls = {
        list: "/TypeService/List",
        create: "/TypeService/Create",
        update: "/TypeService/Update",
        nextId: "/TypeService/GetNextId"
    };
    const tableBody = document.getElementById("tableBody");
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const idInput = document.getElementById("typeServiceId");

    async function loadNextId() {
        try {
            const result = await PoolApi.post(urls.nextId, {});
            if (PoolApi.isSuccess(result) && result.data?.nextId)
                idInput.value = result.data.nextId;
        } catch { /* optional */ }
    }

    async function loadTable() {
        tableBody.innerHTML = '<tr><td colspan="4" class="text-center text-muted py-4">در حال بارگذاری...</td></tr>';
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                tableBody.innerHTML = `<tr><td colspan="4" class="text-center text-danger py-4">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</td></tr>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                tableBody.innerHTML = '<tr><td colspan="4" class="text-center text-muted py-4">رکوردی یافت نشد</td></tr>';
                return;
            }
            tableBody.innerHTML = rows.map((item, i) => `
                <tr>
                    <td>${i + 1}</td>
                    <td>${item.id}</td>
                    <td>${PoolApi.escapeHtml(item.typeServiceName || "—")}</td>
                    <td class="text-center">${PoolApi.editButton(item)}</td>
                </tr>`).join("");
            bindEditButtons();
        } catch {
            tableBody.innerHTML = '<tr><td colspan="4" class="text-center text-danger py-4">خطا در ارتباط با سرور</td></tr>';
        }
    }

    function bindEditButtons() {
        document.querySelectorAll(".btn-edit").forEach((btn) => {
            btn.addEventListener("click", function () {
                openModal("edit", PoolApi.parseEditItem(this));
            });
        });
    }

    function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        recordId.value = mode === "edit" ? item.id : "0";
        modalTitle.textContent = mode === "edit" ? "ویرایش مدل پکیج" : "افزودن مدل پکیج";
        idInput.value = item?.id || idInput.value;
        idInput.readOnly = mode === "edit";
        document.getElementById("typeServiceName").value = item?.typeServiceName || "";
        if (mode === "add") loadNextId();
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
        const name = document.getElementById("typeServiceName").value.trim();
        const id = parseInt(idInput.value, 10);

        try {
            let result;
            if (isEdit) {
                result = await PoolApi.post(urls.update, { id: parseInt(recordId.value, 10), typeServiceName: name });
            } else {
                result = await PoolApi.post(urls.create, { id, typeServiceName: name });
            }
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

    loadTable();
})();

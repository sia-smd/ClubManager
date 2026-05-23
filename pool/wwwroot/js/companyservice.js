(function () {
    const urls = { list: "/CompanyService/List", create: "/CompanyService/Create", update: "/CompanyService/Update" };
    const tableBody = document.getElementById("tableBody");
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const btnAdd = document.getElementById("btnAdd");

    function fmtNum(n) {
        if (n == null || n === "") return "—";
        return Number(n).toLocaleString("fa-IR");
    }

    function openAddModal() {
        openModal("add", null);
    }

    async function loadTable() {
        tableBody.innerHTML = '<tr><td colspan="7" class="text-center text-muted py-4">در حال بارگذاری...</td></tr>';
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                tableBody.innerHTML = `<tr><td colspan="7" class="text-center text-danger py-4">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</td></tr>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                tableBody.innerHTML = '<tr><td colspan="7" class="text-center text-muted py-4">رکوردی یافت نشد</td></tr>';
                return;
            }
            tableBody.innerHTML = rows.map((item, i) => `
                <tr>
                    <td>${i + 1}</td>
                    <td>${PoolApi.escapeHtml(item.serviceName)}</td>
                    <td>${fmtNum(item.price)}</td>
                    <td>${item.session ?? "—"}</td>
                    <td>${item.durationDays ?? "—"}</td>
                    <td>${PoolApi.statusBadge(item.isActive)}</td>
                    <td class="text-center">${PoolApi.editButton(item)}</td>
                </tr>`).join("");
            bindEditButtons();
        } catch {
            tableBody.innerHTML = '<tr><td colspan="7" class="text-center text-danger py-4">خطا در ارتباط با سرور</td></tr>';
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
            openAddModal();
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

(function () {
    const urls = { list: "/PaidType/List", create: "/PaidType/Create", update: "/PaidType/Update" };
    const tableBody = document.getElementById("tableBody");
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? new bootstrap.Modal(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");

    async function loadTable() {
        tableBody.innerHTML = '<tr><td colspan="5" class="text-center text-muted py-4">در حال بارگذاری...</td></tr>';
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                tableBody.innerHTML = `<tr><td colspan="5" class="text-center text-danger py-4">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</td></tr>`;
                return;
            }
            const rows = result.data || [];
            if (!rows.length) {
                tableBody.innerHTML = '<tr><td colspan="5" class="text-center text-muted py-4">رکوردی یافت نشد</td></tr>';
                return;
            }
            tableBody.innerHTML = rows.map((item, i) => `
                <tr>
                    <td>${i + 1}</td>
                    <td>${PoolApi.escapeHtml(item.paidTypeName)}</td>
                    <td>${item.companyId}</td>
                    <td>${PoolApi.statusBadge(item.isActive)}</td>
                    <td class="text-center">${PoolApi.editButton(item)}</td>
                </tr>`).join("");
            bindEditButtons();
        } catch {
            tableBody.innerHTML = '<tr><td colspan="5" class="text-center text-danger py-4">خطا در ارتباط با سرور</td></tr>';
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
        modalTitle.textContent = mode === "edit" ? "ویرایش روش پرداخت" : "افزودن روش پرداخت";
        document.getElementById("paidTypeName").value = item?.paidTypeName || "";
        document.getElementById("companyId").value = item?.companyId || document.getElementById("companyId").value;
        document.getElementById("isActive").checked = item?.isActive !== false;
        modal?.show();
    }

    document.getElementById("btnAdd")?.addEventListener("click", () => openModal("add", null));

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;
        const isEdit = parseInt(recordId.value, 10) > 0;
        const payload = {
            paidTypeName: document.getElementById("paidTypeName").value.trim(),
            companyId: parseInt(document.getElementById("companyId").value, 10),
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

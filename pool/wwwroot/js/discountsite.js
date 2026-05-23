(function () {
    const urls = { list: "/DiscountSite/List", create: "/DiscountSite/Create", update: "/DiscountSite/Update" };
    const tableBody = document.getElementById("tableBody");
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");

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
                    <td>${PoolApi.escapeHtml(item.siteName || "—")}</td>
                    <td>${item.discountPercent != null ? item.discountPercent + "%" : "—"}</td>
                    <td>${PoolApi.formatDate(item.startDate)}</td>
                    <td>${PoolApi.formatDate(item.endDate)}</td>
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
        modalTitle.textContent = mode === "edit" ? "ویرایش سایت تخفیفی" : "افزودن سایت تخفیفی";
        document.getElementById("siteName").value = item?.siteName || "";
        document.getElementById("discountPercent").value = item?.discountPercent ?? "";
        document.getElementById("startDate").value = PoolApi.toDateTimeLocal(item?.startDate);
        document.getElementById("endDate").value = PoolApi.toDateTimeLocal(item?.endDate);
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
            siteName: document.getElementById("siteName").value.trim(),
            discountPercent: document.getElementById("discountPercent").value
                ? parseFloat(document.getElementById("discountPercent").value) : null,
            startDate: PoolApi.fromDateTimeLocal(document.getElementById("startDate").value),
            endDate: PoolApi.fromDateTimeLocal(document.getElementById("endDate").value),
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

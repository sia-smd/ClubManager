(function () {
    const urls = {
        list: "/Role/List",
        create: "/Role/Create",
        update: "/Role/Update",
        remove: "/Role/Delete"
    };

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
            PoolTable.col.text("farsiName", "نام نقش"),
            {
                title: "کاربران فعال",
                align: "center",
                render: (row) => PoolApi.formatMoney(row.usersCount ?? 0)
            },
            PoolTable.col.status("isActive"),
            {
                title: "عملیات",
                align: "center",
                className: "text-center",
                width: "170px",
                render: (row) => `
                    <div class="d-flex gap-2 justify-content-center">
                        <button type="button" class="btn btn-sm btn-outline-primary btn-role-edit" data-id="${row.id}">ویرایش</button>
                        <button type="button" class="btn btn-sm btn-outline-danger btn-role-delete" data-id="${row.id}">حذف</button>
                    </div>`
            }
        ],
        emptyText: "نقشی ثبت نشده است"
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, {});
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
        modalTitle.textContent = mode === "edit" ? "ویرایش نقش" : "افزودن نقش";
        document.getElementById("farsiName").value = item?.farsiName || "";
        modal?.show();
    }

    async function deleteRole(id) {
        const row = (table?.getData() || []).find((x) => x.id === id);
        const name = row?.farsiName || "این نقش";
        const confirmed = await PoolDialog.confirm({
            title: "حذف نقش",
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
                    message: PoolApi.getMessage(result, "خطا در حذف نقش"),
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
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن نقش';
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openModal("add", null);
        });
    }

    document.getElementById("poolTable")?.addEventListener("click", function (e) {
        const editBtn = e.target.closest(".btn-role-edit");
        if (editBtn) {
            const id = parseInt(editBtn.getAttribute("data-id"), 10);
            const row = (table?.getData() || []).find((x) => x.id === id);
            if (row) openModal("edit", row);
            return;
        }

        const deleteBtn = e.target.closest(".btn-role-delete");
        if (deleteBtn) {
            const id = parseInt(deleteBtn.getAttribute("data-id"), 10);
            if (!Number.isNaN(id) && id > 0) deleteRole(id);
        }
    });

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;

        const isEdit = parseInt(recordId.value, 10) > 0;
        const payload = {
            farsiName: document.getElementById("farsiName").value.trim()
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

(function () {
    const urls = {
        list: "/Company/List",
        create: "/Company/Create",
        update: "/Company/Update",
        remove: "/Company/Delete"
    };

    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");

    let allCompanies = [];

    function normalizeCompany(item) {
        return {
            id: item.id ?? item.Id,
            companyName: item.companyName ?? item.CompanyName ?? "",
            phone: item.phone ?? item.Phone ?? "",
            address: item.address ?? item.Address ?? "",
            description: item.description ?? item.Description ?? "",
            isActive: item.isActive ?? item.IsActive,
            chatChannelId: item.chatChannelId ?? item.ChatChannelId ?? ""
        };
    }

    function channelBadge(row) {
        if (!window.poolHasChat) return "—";
        return row.chatChannelId
            ? '<span class="badge bg-success">ساخته شده</span>'
            : '<span class="badge bg-warning text-dark">در انتظار</span>';
    }

    window.poolHasChat = document.getElementById("companyPageRoot")?.dataset.hasChat === "1";

    const tableColumns = [
        PoolTable.col.index(),
        PoolTable.col.text("companyName", "نام باشگاه"),
        PoolTable.col.text("phone", "تلفن"),
        PoolTable.col.status("isActive")
    ];

    if (window.poolHasChat) {
        tableColumns.push({
            title: "کانال چت",
            align: "center",
            render: (row) => channelBadge(row)
        });
    }

    tableColumns.push({
        title: "عملیات",
        align: "center",
        className: "text-center",
        width: "170px",
        render: (row) => `
            <div class="d-flex gap-2 justify-content-center">
                <button type="button" class="btn btn-sm btn-outline-primary btn-company-edit" data-id="${row.id}">ویرایش</button>
                <button type="button" class="btn btn-sm btn-outline-danger btn-company-delete" data-id="${row.id}">حذف</button>
            </div>`
    });

    const table = PoolTable.createTable({
        container: "#poolTable",
        columns: tableColumns,
        emptyText: "باشگاهی ثبت نشده است"
    });

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            allCompanies = (result.data || []).map(normalizeCompany);
            table.setData(allCompanies);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        const isEdit = mode === "edit";
        recordId.value = isEdit ? item.id : "0";
        modalTitle.textContent = isEdit ? "ویرایش باشگاه" : "افزودن باشگاه";
        document.getElementById("companyName").value = item?.companyName || "";
        document.getElementById("phone").value = item?.phone || "";
        document.getElementById("address").value = item?.address || "";
        document.getElementById("description").value = item?.description || "";
        document.getElementById("isActive").checked = item?.isActive !== false;
        modal?.show();
    }

    async function deleteCompany(id) {
        const row = allCompanies.find((x) => x.id === id);
        const name = row?.companyName || "این باشگاه";
        const confirmed = await PoolDialog.confirm({
            title: "غیرفعال کردن باشگاه",
            message: `آیا از غیرفعال کردن «${name}» مطمئن هستید؟`,
            confirmText: "بله، غیرفعال شود",
            variant: "danger"
        });
        if (!confirmed) return;

        try {
            const result = await PoolApi.post(urls.remove, { id });
            if (!PoolApi.isSuccess(result)) {
                await PoolDialog.alert({
                    title: "خطا",
                    message: PoolApi.getMessage(result, "خطا در غیرفعال کردن باشگاه"),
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
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن باشگاه';
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openModal("add", null);
        });
    }

    document.getElementById("poolTable")?.addEventListener("click", function (e) {
        const editBtn = e.target.closest(".btn-company-edit");
        if (editBtn) {
            const id = parseInt(editBtn.getAttribute("data-id"), 10);
            const row = allCompanies.find((x) => x.id === id);
            if (row) openModal("edit", row);
            return;
        }

        const deleteBtn = e.target.closest(".btn-company-delete");
        if (deleteBtn) {
            const id = parseInt(deleteBtn.getAttribute("data-id"), 10);
            if (!Number.isNaN(id) && id > 0) deleteCompany(id);
        }
    });

    form?.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;

        const isEdit = parseInt(recordId.value, 10) > 0;
        const payload = {
            companyName: document.getElementById("companyName").value.trim(),
            phone: document.getElementById("phone").value.trim() || null,
            address: document.getElementById("address").value.trim() || null,
            description: document.getElementById("description").value.trim() || null,
            isActive: document.getElementById("isActive").checked
        };

        if (isEdit) payload.id = parseInt(recordId.value, 10);

        try {
            const result = await PoolApi.post(isEdit ? urls.update : urls.create, payload);
            if (PoolApi.isSuccess(result)) {
                modal?.hide();
                await loadTable();
                if (!isEdit && window.poolHasChat) {
                    await PoolDialog.alert({
                        title: "موفق",
                        message: PoolApi.getMessage(result, "باشگاه ثبت شد. کانال چت در پس‌زمینه ساخته می‌شود."),
                        variant: "success"
                    });
                }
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

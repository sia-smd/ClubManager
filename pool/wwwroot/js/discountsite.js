(function () {
    const urls = { list: "/DiscountSite/List", create: "/DiscountSite/Create", update: "/DiscountSite/Update" };
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");

    let table = PoolTable.createTable({
        container: "#poolTable",
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("siteName", "نام سایت"),
            {
                title: "درصد تخفیف",
                render: (row) => row.discountPercent != null ? `${row.discountPercent}%` : "—"
            },
            PoolTable.col.date("startDate", "شروع"),
            PoolTable.col.date("endDate", "پایان"),
            PoolTable.col.status("isActive"),
            PoolTable.col.edit()
        ],
        onEdit: (item) => openModal("edit", item),
        onStatusChange: PoolApi.createStatusToggle({
            getTable: () => table,
            url: urls.update,
            buildPayload: (row, isActive) => ({
                id: row.id,
                siteName: row.siteName,
                discountPercent: row.discountPercent,
                startDate: row.startDate,
                endDate: row.endDate,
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
            table.setData(result.data || []);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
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

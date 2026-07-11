(function () {
    const urls = { list: "/BuffetItem/List", create: "/BuffetItem/Create", update: "/BuffetItem/Update" };

    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const btnAdd = document.getElementById("btnAdd");
    const expiryDateDisplay = document.getElementById("expiryDateDisplay");
    const expiryDateHidden = document.getElementById("expiryDateHidden");

    if (!form) return;

    let expiryPicker = null;

    let table = PoolTable.createTable({
        container: "#poolTable",
        pageSize: 15,
        columns: [
            PoolTable.col.index(),
            PoolTable.col.text("itemName", "نام ماده"),
            PoolTable.col.text("category", "دسته"),
            {
                title: "موجودی",
                render: (row) => {
                    const qty = row.quantity != null ? Number(row.quantity).toLocaleString("fa-IR") : "—";
                    const unit = row.unit ? ` ${PoolApi.escapeHtml(row.unit)}` : "";
                    return qty + unit;
                }
            },
            PoolTable.col.money("purchasePrice", "قیمت خرید"),
            PoolTable.col.money("sellingPrice", "قیمت فروش"),
            PoolTable.col.text("minStockQuantity", "حداقل موجودی"),
            PoolTable.col.date("expiryDate", "انقضا"),
            PoolTable.col.status("isActive"),
            PoolTable.col.edit()
        ],
        onEdit: (item) => openModal("edit", item),
        onStatusChange: PoolApi.createStatusToggle({
            getTable: () => table,
            url: urls.update,
            buildPayload: (row, isActive) => ({
                id: row.id,
                itemName: row.itemName,
                category: row.category,
                quantity: row.quantity,
                unit: row.unit,
                purchasePrice: row.purchasePrice,
                sellingPrice: row.sellingPrice,
                minStockQuantity: row.minStockQuantity,
                expiryDate: row.expiryDate,
                isActive
            })
        })
    });

    PoolApi.bindMoneyInput(document.getElementById("purchasePrice"));
    PoolApi.bindMoneyInput(document.getElementById("sellingPrice"));

    function initExpiryPicker() {
        if (!expiryDateDisplay || expiryPicker) return;
        if (typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;

        expiryPicker = new mds.MdsPersianDateTimePicker(expiryDateDisplay, {
            targetTextSelector: "#expiryDateDisplay",
            targetDateSelector: "#expiryDateHidden",
            textFormat: "yyyy/MM/dd",
            dateFormat: "yyyy/MM/dd",
            persianNumber: true
        });
    }

    function setExpiryDate(value) {
        if (!expiryDateDisplay || !expiryDateHidden) return;

        if (!value) {
            expiryDateDisplay.value = "";
            expiryDateHidden.value = "";
            if (expiryPicker) expiryPicker.clearDate();
            return;
        }

        const iso = String(value).slice(0, 10);
        const d = new Date(iso + "T12:00:00");
        if (isNaN(d.getTime())) return;

        if (expiryPicker) {
            expiryPicker.setDate(d);
        } else {
            expiryDateHidden.value = iso;
        }
    }

    async function loadTable() {
        if (!table) return;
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
        modalTitle.textContent = mode === "edit" ? "ویرایش ماده بوفه" : "افزودن ماده بوفه";
        document.getElementById("itemName").value = item?.itemName || "";
        document.getElementById("category").value = item?.category || "";
        document.getElementById("quantity").value = item?.quantity ?? 0;
        document.getElementById("unit").value = item?.unit || "";
        document.getElementById("minStockQuantity").value = item?.minStockQuantity ?? "";
        document.getElementById("purchasePrice").value = item?.purchasePrice ? PoolApi.formatMoney(item.purchasePrice, { forInput: true }) : "";
        document.getElementById("sellingPrice").value = item?.sellingPrice ? PoolApi.formatMoney(item.sellingPrice, { forInput: true }) : "";
        document.getElementById("isActive").checked = item?.isActive !== false;
        initExpiryPicker();
        setExpiryDate(mode === "edit" ? item?.expiryDate : null);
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
        const minStockVal = document.getElementById("minStockQuantity").value;
        const expiryVal = expiryDateHidden?.value || expiryDateDisplay?.value;
        const payload = {
            itemName: document.getElementById("itemName").value.trim(),
            category: document.getElementById("category").value.trim() || null,
            quantity: parseInt(document.getElementById("quantity").value, 10) || 0,
            unit: document.getElementById("unit").value.trim() || null,
            purchasePrice: PoolApi.parseMoney(document.getElementById("purchasePrice").value),
            sellingPrice: PoolApi.parseMoney(document.getElementById("sellingPrice").value),
            minStockQuantity: minStockVal ? parseInt(minStockVal, 10) : null,
            expiryDate: expiryVal || null,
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

    initExpiryPicker();
    loadTable();
})();

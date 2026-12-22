(function () {
    const urls = { list: "/DiscountSite/List", create: "/DiscountSite/Create", update: "/DiscountSite/Update" };
    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const startDisplay = document.getElementById("startDateDisplay");
    const endDisplay = document.getElementById("endDateDisplay");
    const startHidden = document.getElementById("startDate");
    const endHidden = document.getElementById("endDate");

    let startPicker = null;
    let endPicker = null;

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

    function initPickers() {
        if (typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
        if (!startPicker && startDisplay && startHidden) {
            startPicker = new mds.MdsPersianDateTimePicker(startDisplay, {
                targetTextSelector: "#startDateDisplay",
                targetDateSelector: "#startDate",
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
        }
        if (!endPicker && endDisplay && endHidden) {
            endPicker = new mds.MdsPersianDateTimePicker(endDisplay, {
                targetTextSelector: "#endDateDisplay",
                targetDateSelector: "#endDate",
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
        }
    }

    function setPickerDate(picker, displayEl, hiddenEl, value) {
        if (!value) {
            if (displayEl) displayEl.value = "";
            if (hiddenEl) hiddenEl.value = "";
            if (picker?.clearDate) picker.clearDate();
            return;
        }
        const d = PoolApi.parseToDate(value);
        if (!d) return;
        if (picker?.setDate) picker.setDate(d);
        else if (hiddenEl) hiddenEl.value = PoolApi.formatDate(d).replace(/[۰-۹]/g, (ch) => "۰۱۲۳۴۵۶۷۸۹".indexOf(ch));
    }

    function resolveDateIso(hiddenEl, displayEl) {
        const raw = (hiddenEl?.value || displayEl?.value || "").trim();
        if (!raw) return null;
        const d = PoolApi.parseToDate(raw);
        return d ? d.toISOString() : null;
    }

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
        initPickers();
        recordId.value = mode === "edit" ? item.id : "0";
        modalTitle.textContent = mode === "edit" ? "ویرایش سایت تخفیفی" : "افزودن سایت تخفیفی";
        document.getElementById("siteName").value = item?.siteName || "";
        document.getElementById("discountPercent").value = item?.discountPercent ?? "";
        setPickerDate(startPicker, startDisplay, startHidden, item?.startDate);
        setPickerDate(endPicker, endDisplay, endHidden, item?.endDate);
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
            startDate: resolveDateIso(startHidden, startDisplay),
            endDate: resolveDateIso(endHidden, endDisplay),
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

    initPickers();
    loadTable();
})();

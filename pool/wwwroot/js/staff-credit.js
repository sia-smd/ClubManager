(function () {
    const urls = { options: "/Credit/GetFormOptions", create: "/Credit/Create" };

    const form = document.getElementById("creditForm");
    const formAlert = document.getElementById("creditFormAlert");
    const paidDateDisplay = document.getElementById("paidDateDisplay");
    const paidDateHidden = document.getElementById("paidDate");
    const typeSelect = document.getElementById("typeId");
    const paidTypeSelect = document.getElementById("paidTypeId");
    const companyServiceSelect = document.getElementById("companyServiceId");
    const bankSelect = document.getElementById("bankId");
    const discountSiteSelect = document.getElementById("discountSiteId");
    const salePriceInput = document.getElementById("salePrice");
    const originalPriceHint = document.getElementById("originalPriceHint");

    let companyServicesMap = {};

    function setSalePriceValue(amount) {
        salePriceInput.value = amount > 0 ? PoolApi.formatMoney(amount) : "";
    }

    function fillSelect(select, items, valueKey, labelKey, includeEmptyFirst) {
        const opts = [];
        if (includeEmptyFirst) {
            opts.push('<option value="0">— بدون تخفیف —</option>');
        }
        (items || []).forEach((item) => {
            const val = item[valueKey];
            const label = item[labelKey];
            opts.push(`<option value="${val}">${PoolApi.escapeHtml(label)}</option>`);
        });
        select.innerHTML = opts.join("");
        if (select.options.length > 0) {
            select.selectedIndex = 0;
        }
    }

    function initDatePicker() {
        if (!paidDateDisplay || typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
        const today = new Date();
        new mds.MdsPersianDateTimePicker(paidDateDisplay, {
            targetTextSelector: "#paidDateDisplay",
            targetDateSelector: "#paidDate",
            selectedDate: today,
            textFormat: "yyyy/MM/dd",
            dateFormat: "yyyy/MM/dd",
            persianNumber: true
        });
    }

    function onCompanyServiceChange() {
        const id = parseInt(companyServiceSelect.value, 10);
        const svc = companyServicesMap[id];
        if (svc) {
            setSalePriceValue(svc.price);
            originalPriceHint.textContent = `قیمت اصلی پکیج: ${PoolApi.formatMoney(svc.price)} ریال`;
        } else {
            setSalePriceValue(0);
            originalPriceHint.textContent = "";
        }
    }

    salePriceInput.addEventListener("input", function () {
        const pos = salePriceInput.selectionStart;
        const raw = PoolApi.parseMoney(salePriceInput.value);
        const formatted = raw > 0 ? PoolApi.formatMoney(raw) : "";
        salePriceInput.value = formatted;
        if (formatted && pos != null) {
            salePriceInput.setSelectionRange(formatted.length, formatted.length);
        }
    });

    salePriceInput.addEventListener("blur", function () {
        const raw = PoolApi.parseMoney(salePriceInput.value);
        salePriceInput.value = raw > 0 ? PoolApi.formatMoney(raw) : "";
    });

    async function loadOptions() {
        try {
            const result = await PoolApi.post(urls.options, {});
            if (!PoolApi.isSuccess(result)) {
                PoolApi.showAlert(formAlert, PoolApi.getMessage(result, "خطا در بارگذاری فرم"));
                formAlert.classList.remove("alert-success");
                formAlert.classList.add("alert-danger");
                formAlert.classList.remove("d-none");
                return;
            }
            const data = result.data || {};
            fillSelect(typeSelect, data.typeServices, "id", "name", false);
            fillSelect(paidTypeSelect, data.paidTypes, "id", "name", false);
            fillSelect(bankSelect, data.banks, "id", "name", false);
            fillSelect(discountSiteSelect, data.discountSites, "id", "name", true);

            companyServicesMap = {};
            const svcOpts = (data.companyServices || []).map((s) => {
                companyServicesMap[s.id] = s;
                const extra = s.session ? `${s.session} جلسه` : s.durationDays ? `${s.durationDays} روز` : "";
                const label = extra ? `${s.serviceName} (${extra})` : s.serviceName;
                return `<option value="${s.id}">${PoolApi.escapeHtml(label)}</option>`;
            });
            companyServiceSelect.innerHTML = svcOpts.join("");
            if (companyServiceSelect.options.length > 0) {
                companyServiceSelect.selectedIndex = 0;
            }

            onCompanyServiceChange();
        } catch {
            PoolApi.showAlert(formAlert, "خطا در ارتباط با سرور");
            formAlert.classList.remove("d-none");
        }
    }

    companyServiceSelect.addEventListener("change", onCompanyServiceChange);

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnCreditSave");
        btn.disabled = true;

        const discountVal = parseInt(discountSiteSelect.value, 10);
        const payload = {
            paidDate: paidDateHidden.value || paidDateDisplay.value,
            typeId: parseInt(typeSelect.value, 10),
            paidTypeId: parseInt(paidTypeSelect.value, 10),
            companyServiceId: parseInt(companyServiceSelect.value, 10),
            bankId: parseInt(bankSelect.value, 10),
            discountSiteId: discountVal > 0 ? discountVal : null,
            transactionNumber: document.getElementById("transactionNumber").value.trim() || null,
            quantity: parseInt(document.getElementById("quantity").value, 10) || 1,
            salePricePerUnit: PoolApi.parseMoney(salePriceInput.value)
        };

        try {
            const result = await PoolApi.post(urls.create, payload);
            if (PoolApi.isSuccess(result)) {
                formAlert.textContent = PoolApi.getMessage(result, "تراکنش ثبت شد");
                formAlert.classList.remove("d-none", "alert-danger");
                formAlert.classList.add("alert-success");
                document.getElementById("transactionNumber").value = "";
                document.getElementById("quantity").value = "1";
                onCompanyServiceChange();
                return;
            }
            PoolApi.showAlert(formAlert, PoolApi.getMessage(result, "خطا در ثبت"));
        } catch {
            PoolApi.showAlert(formAlert, "خطا در ارتباط با سرور");
        } finally {
            btn.disabled = false;
        }
    });

    initDatePicker();
    loadOptions();
})();

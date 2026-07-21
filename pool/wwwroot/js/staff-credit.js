(function () {
    const urls = {
        options: "/Credit/GetFormOptions",
        create: "/Credit/Create",
        lookup: "/Credit/LookupCustomer"
    };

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
    const paidAmountInput = document.getElementById("paidAmount");
    const paidAmountHint = document.getElementById("paidAmountHint");

    const customerMobile = document.getElementById("customerMobile");
    const customerFirstName = document.getElementById("customerFirstName");
    const customerLastName = document.getElementById("customerLastName");
    const customerUserId = document.getElementById("customerUserId");
    const customerInfo = document.getElementById("customerInfo");
    const sessionsCountWrap = document.getElementById("sessionsCountWrap");
    const sessionsCountInput = document.getElementById("sessionsCount");
    const sessionsCountHint = document.getElementById("sessionsCountHint");
    const enrollmentStartWrap = document.getElementById("enrollmentStartWrap");
    const enrollmentStartDisplay = document.getElementById("enrollmentStartDisplay");
    const enrollmentStartHidden = document.getElementById("enrollmentStartDate");

    let companyServicesMap = {};
    let customerFound = false;
    let lookupTimer;

    function setSalePriceValue(amount) {
        salePriceInput.value = amount > 0 ? PoolApi.formatMoney(amount, { forInput: true }) : "";
        setPaidAmountValue(amount);
        updatePaidAmountHint();
    }

    function setPaidAmountValue(amount) {
        if (!paidAmountInput) return;
        paidAmountInput.value = amount > 0 ? PoolApi.formatMoney(amount, { forInput: true }) : "";
    }

    function updatePaidAmountHint() {
        if (!paidAmountHint) return;
        const period = PoolApi.parseMoney(salePriceInput.value);
        const paid = PoolApi.parseMoney(paidAmountInput?.value);
        if (period > 0 && paid >= 0 && paid < period) {
            const debt = period - paid;
            paidAmountHint.textContent = `بدهکار می‌شود: ${PoolApi.formatMoney(debt)} ریال`;
            paidAmountHint.classList.add("text-danger");
        } else if (period > 0 && paid > period) {
            paidAmountHint.textContent = `بیشتر از مبلغ دوره پرداخت می‌شود`;
            paidAmountHint.classList.remove("text-danger");
        } else {
            paidAmountHint.textContent = period > 0 ? "در صورت پرداخت کمتر از قیمت دوره، شاگرد بدهکار می‌شود" : "";
            paidAmountHint.classList.remove("text-danger");
        }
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

    function resetCustomerState() {
        customerFound = false;
        customerUserId.value = "";
        customerFirstName.value = "";
        customerLastName.value = "";
        customerInfo.classList.add("d-none");
        customerFirstName.readOnly = false;
        customerLastName.readOnly = false;
        customerFirstName.removeAttribute("required");
        customerLastName.removeAttribute("required");
    }

    function showCustomerFound(data) {
        customerFound = true;
        customerUserId.value = data.userId;
        customerFirstName.value = data.firstName || "";
        customerLastName.value = data.lastName || "";
        customerFirstName.readOnly = true;
        customerLastName.readOnly = true;
        customerInfo.textContent = `مشتری یافت شد: ${data.firstName || ""} ${data.lastName || ""}`.trim();
        customerInfo.classList.remove("d-none", "alert-warning");
        customerInfo.classList.add("alert-info");
    }

    function showCustomerNew() {
        customerFound = false;
        customerUserId.value = "";
        customerFirstName.readOnly = false;
        customerLastName.readOnly = false;
        customerFirstName.setAttribute("required", "required");
        customerLastName.setAttribute("required", "required");
        customerInfo.textContent = "مشتری جدید — نام و نام خانوادگی الزامی است";
        customerInfo.classList.remove("d-none", "alert-info");
        customerInfo.classList.add("alert-warning");
    }

    async function lookupCustomer() {
        resetCustomerState();
        const mobile = customerMobile.value.trim();
        if (mobile.length < 10) return;

        try {
            const result = await PoolApi.post(urls.lookup, { mobile });
            if (!PoolApi.isSuccess(result)) return;
            if (result.data?.found) {
                showCustomerFound(result.data);
            } else {
                showCustomerNew();
            }
        } catch { /* ignore */ }
    }

    customerMobile?.addEventListener("input", function () {
        clearTimeout(lookupTimer);
        resetCustomerState();
        lookupTimer = setTimeout(lookupCustomer, 400);
    });

    function initDatePickers() {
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
        if (enrollmentStartDisplay) {
            new mds.MdsPersianDateTimePicker(enrollmentStartDisplay, {
                targetTextSelector: "#enrollmentStartDisplay",
                targetDateSelector: "#enrollmentStartDate",
                selectedDate: today,
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
        }
    }

    function onCompanyServiceChange() {
        const id = parseInt(companyServiceSelect.value, 10);
        const svc = companyServicesMap[id];
        if (svc) {
            setSalePriceValue(svc.price);
            originalPriceHint.textContent = `قیمت اصلی پکیج: ${PoolApi.formatMoney(svc.price)} ریال`;
            const maxSessions = svc.session || 0;
            const durationDays = svc.durationDays || 0;
            if (maxSessions > 0) {
                sessionsCountWrap.style.display = "";
                enrollmentStartWrap.style.display = "";
                sessionsCountInput.max = maxSessions;
                sessionsCountInput.value = maxSessions;
                sessionsCountHint.textContent = `حداکثر ${maxSessions} جلسه`;
            } else if (durationDays > 0) {
                sessionsCountWrap.style.display = "none";
                enrollmentStartWrap.style.display = "";
                sessionsCountInput.value = "";
            } else {
                sessionsCountWrap.style.display = "none";
                enrollmentStartWrap.style.display = "none";
                sessionsCountInput.value = "";
            }
        } else {
            setSalePriceValue(0);
            originalPriceHint.textContent = "";
            sessionsCountWrap.style.display = "none";
            enrollmentStartWrap.style.display = "none";
        }
    }

    PoolApi.bindMoneyInput(salePriceInput);
    PoolApi.bindMoneyInput(paidAmountInput);
    salePriceInput?.addEventListener("input", updatePaidAmountHint);
    paidAmountInput?.addEventListener("input", updatePaidAmountHint);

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

        const mobile = customerMobile.value.trim();
        if (mobile.length < 10) {
            PoolApi.showAlert(formAlert, "شماره موبایل معتبر وارد کنید");
            return;
        }
        if (!customerFound && (!customerFirstName.value.trim() || !customerLastName.value.trim())) {
            PoolApi.showAlert(formAlert, "برای مشتری جدید نام و نام خانوادگی الزامی است");
            return;
        }

        const btn = document.getElementById("btnCreditSave");
        btn.disabled = true;

        const discountVal = parseInt(discountSiteSelect.value, 10);
        const svc = companyServicesMap[parseInt(companyServiceSelect.value, 10)];
        const payload = {
            paidDate: paidDateHidden.value || paidDateDisplay.value,
            typeId: parseInt(typeSelect.value, 10),
            paidTypeId: parseInt(paidTypeSelect.value, 10),
            companyServiceId: parseInt(companyServiceSelect.value, 10),
            bankId: parseInt(bankSelect.value, 10),
            discountSiteId: discountVal > 0 ? discountVal : null,
            transactionNumber: document.getElementById("transactionNumber").value.trim() || null,
            quantity: parseInt(document.getElementById("quantity").value, 10) || 1,
            salePricePerUnit: PoolApi.parseMoney(salePriceInput.value),
            paidAmount: PoolApi.parseMoney(paidAmountInput?.value),
            customerMobile: mobile,
            customerFirstName: customerFirstName.value.trim(),
            customerLastName: customerLastName.value.trim(),
            customerUserId: customerUserId.value ? parseInt(customerUserId.value, 10) : null
        };

        if (svc?.session > 0) {
            payload.sessionsCount = parseInt(sessionsCountInput.value, 10) || svc.session;
            payload.enrollmentStartDate = enrollmentStartHidden.value || enrollmentStartDisplay.value
                || paidDateHidden.value || paidDateDisplay.value;
        } else if (svc?.durationDays > 0) {
            payload.enrollmentStartDate = enrollmentStartHidden.value || enrollmentStartDisplay.value
                || paidDateHidden.value || paidDateDisplay.value;
        }

        try {
            const result = await PoolApi.post(urls.create, payload);
            if (PoolApi.isSuccess(result)) {
                formAlert.textContent = PoolApi.getMessage(result, "تراکنش ثبت شد");
                formAlert.classList.remove("d-none", "alert-danger");
                formAlert.classList.add("alert-success");
                document.getElementById("transactionNumber").value = "";
                document.getElementById("quantity").value = "1";
                customerMobile.value = "";
                customerFirstName.value = "";
                customerLastName.value = "";
                resetCustomerState();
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

    initDatePickers();
    loadOptions();
})();

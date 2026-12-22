(function () {
    const urls = { list: "/Sms/HistoryList" };
    const PAGE_SIZE = 20;

    const els = {
        alert: document.getElementById("smsHistoryAlert"),
        balance: document.getElementById("smsHistoryBalance"),
        phone: document.getElementById("smsHistPhone"),
        query: document.getElementById("smsHistQuery"),
        fromDisplay: document.getElementById("smsHistFromDisplay"),
        toDisplay: document.getElementById("smsHistToDisplay"),
        from: document.getElementById("smsHistFrom"),
        to: document.getElementById("smsHistTo"),
        sender: document.getElementById("smsHistSender"),
        body: document.getElementById("smsHistBody"),
        count: document.getElementById("smsHistCount"),
        pager: document.getElementById("smsHistPager")
    };

    let page = 1;
    let total = 0;
    let sendersLoaded = false;

    function showAlert(msg, ok) {
        if (!els.alert) return;
        els.alert.className = `alert mb-3 ${ok ? "alert-success" : "alert-danger"}`;
        els.alert.textContent = PoolApi.sanitizeUserMessage(msg);
        els.alert.classList.remove("d-none");
    }

    function hideAlert() {
        els.alert?.classList.add("d-none");
    }

    function initDatePickers() {
        if (typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
        if (els.fromDisplay && els.from) {
            new mds.MdsPersianDateTimePicker(els.fromDisplay, {
                targetTextSelector: "#smsHistFromDisplay",
                targetDateSelector: "#smsHistFrom",
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
        }
        if (els.toDisplay && els.to) {
            new mds.MdsPersianDateTimePicker(els.toDisplay, {
                targetTextSelector: "#smsHistToDisplay",
                targetDateSelector: "#smsHistTo",
                textFormat: "yyyy/MM/dd",
                dateFormat: "yyyy/MM/dd",
                persianNumber: true
            });
        }
    }

    function filterPayload() {
        const sentBy = parseInt(els.sender?.value || "0", 10);
        return {
            phone: (els.phone?.value || "").trim(),
            query: (els.query?.value || "").trim(),
            fromDate: (els.from?.value || els.fromDisplay?.value || "").trim(),
            toDate: (els.to?.value || els.toDisplay?.value || "").trim(),
            sentByUserId: sentBy > 0 ? sentBy : null,
            page,
            pageSize: PAGE_SIZE
        };
    }

    function fillSenders(list) {
        if (!els.sender || sendersLoaded) return;
        const current = els.sender.value;
        const opts = ['<option value="">همه</option>']
            .concat((list || []).map((s) =>
                `<option value="${s.id}">${PoolApi.escapeHtml(s.name || "")}</option>`
            ));
        els.sender.innerHTML = opts.join("");
        if (current) els.sender.value = current;
        sendersLoaded = true;
    }

    function renderPager() {
        if (!els.pager) return;
        const pages = Math.max(1, Math.ceil((total || 0) / PAGE_SIZE));
        if (!total) {
            els.pager.innerHTML = "";
            return;
        }
        els.pager.innerHTML = `
            <div class="sms-history-pager-inner">
                <button type="button" class="btn btn-outline-secondary btn-sm" data-dir="-1" ${page <= 1 ? "disabled" : ""}>قبلی</button>
                <span>صفحه ${page.toLocaleString("fa-IR")} از ${pages.toLocaleString("fa-IR")}</span>
                <button type="button" class="btn btn-outline-secondary btn-sm" data-dir="1" ${page >= pages ? "disabled" : ""}>بعدی</button>
            </div>`;
        els.pager.querySelectorAll("button[data-dir]").forEach((btn) => {
            btn.addEventListener("click", () => {
                const dir = Number(btn.getAttribute("data-dir"));
                page = Math.min(pages, Math.max(1, page + dir));
                load();
            });
        });
    }

    function renderRows(items) {
        if (!els.body) return;
        if (!items.length) {
            els.body.innerHTML = `<tr><td colspan="6" class="text-center text-muted py-4">پیامکی با این فیلتر پیدا نشد.</td></tr>`;
            return;
        }
        const start = (page - 1) * PAGE_SIZE;
        els.body.innerHTML = items.map((row, i) => {
            const body = row.messageBody || "—";
            const short = body.length > 120 ? body.slice(0, 120) + "…" : body;
            return `<tr>
                <td>${(start + i + 1).toLocaleString("fa-IR")}</td>
                <td class="text-nowrap">${PoolApi.escapeHtml(row.sentAt || "—")}</td>
                <td class="text-nowrap" dir="ltr">${PoolApi.escapeHtml(row.recipientMobile || "—")}</td>
                <td title="${PoolApi.escapeHtml(body)}">${PoolApi.escapeHtml(short)}</td>
                <td>${Number(row.smsUnits || 0).toLocaleString("fa-IR")}</td>
                <td>${PoolApi.escapeHtml(row.sentByName || "—")}</td>
            </tr>`;
        }).join("");
    }

    async function load() {
        hideAlert();
        if (els.body) {
            els.body.innerHTML = `<tr><td colspan="6" class="text-center text-muted py-4">
                <span class="spinner-border spinner-border-sm me-1"></span> در حال بارگذاری...
            </td></tr>`;
        }

        try {
            const result = await PoolApi.post(urls.list, filterPayload(), {
                loading: "در حال بارگذاری پیامک‌ها..."
            });
            if (!PoolApi.isSuccess(result)) {
                showAlert(PoolApi.getMessage(result), false);
                els.body.innerHTML = `<tr><td colspan="6" class="text-center text-danger py-4">خطا در بارگذاری</td></tr>`;
                return;
            }

            const data = result.data || {};
            total = Number(data.total || 0);
            page = Number(data.page || page);
            if (els.balance) {
                els.balance.textContent = Number(data.smsBalance || 0).toLocaleString("fa-IR");
            }
            if (els.count) {
                els.count.textContent = total
                    ? `${total.toLocaleString("fa-IR")} پیامک`
                    : "پیامکی ثبت نشده";
            }
            fillSenders(data.senders || []);
            renderRows(data.items || []);
            renderPager();
        } catch {
            showAlert("خطا در ارتباط با سرور", false);
            if (els.body) {
                els.body.innerHTML = `<tr><td colspan="6" class="text-center text-danger py-4">خطا در ارتباط با سرور</td></tr>`;
            }
        }
    }

    function clearFilters() {
        if (els.phone) els.phone.value = "";
        if (els.query) els.query.value = "";
        if (els.from) els.from.value = "";
        if (els.to) els.to.value = "";
        if (els.fromDisplay) els.fromDisplay.value = "";
        if (els.toDisplay) els.toDisplay.value = "";
        if (els.sender) els.sender.value = "";
        page = 1;
        load();
    }

    document.getElementById("smsHistApply")?.addEventListener("click", () => {
        page = 1;
        load();
    });
    document.getElementById("smsHistClear")?.addEventListener("click", clearFilters);

    [els.phone, els.query].forEach((el) => {
        el?.addEventListener("keydown", (e) => {
            if (e.key === "Enter") {
                e.preventDefault();
                page = 1;
                load();
            }
        });
    });

    els.sender?.addEventListener("change", () => {
        page = 1;
        load();
    });

    initDatePickers();
    load();
})();

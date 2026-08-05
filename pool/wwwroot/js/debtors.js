(function () {
    const urls = {
        list: "/Debtor/List",
        sendSms: "/Debtor/SendSms"
    };

    const canSendSms = document.querySelector(".debtors-page")?.getAttribute("data-can-send-sms") === "1";
    const pageSize = 15;
    /** @type {Array<{userId:number, fullName:string, mobile:string, totalDebt:number, packagesSummary:string}>} */
    let debtors = [];
    /** @type {Set<number>} */
    const selected = new Set();
    let clubName = "";
    let smsBalance = 0;
    let mobilePage = 1;

    const money = (v) => (window.PoolApi?.formatMoney
        ? PoolApi.formatMoney(v || 0, { showZero: true })
        : Number(v || 0).toLocaleString("fa-IR"));

    function showAlert(message, ok) {
        const el = document.getElementById("debtorsAlert");
        if (!el) return;
        el.textContent = message;
        el.className = "alert mb-3 " + (ok ? "alert-success" : "alert-danger");
        el.classList.remove("d-none");
        el.scrollIntoView({ behavior: "smooth", block: "nearest" });
    }

    function hideAlert() {
        document.getElementById("debtorsAlert")?.classList.add("d-none");
    }

    function buildDefaultMessage(d) {
        const name = (d.fullName || "").trim() || "عضو گرامی";
        const packages = (d.packagesSummary || "").trim() || "دوره ثبت‌نامی";
        const club = (clubName || "").trim() || "باشگاه";
        return `سلام ${name}، شما مبلغ ${money(d.totalDebt)} ریال بدهی بابت «${packages}» در ${club} دارید. لطفاً نسبت به تسویه اقدام فرمایید.`;
    }

    function updateSelectedCount() {
        const el = document.getElementById("debtorsSelectedCount");
        if (el) el.textContent = `${selected.size.toLocaleString("fa-IR")} نفر انتخاب شده`;
        const btn = document.getElementById("btnDebtorsSendSms");
        if (btn) btn.disabled = !(canSendSms && selected.size > 0 && smsBalance > 0);
        const all = document.getElementById("debtorsSelectAll");
        if (all) {
            all.checked = debtors.length > 0 && selected.size === debtors.length;
            all.indeterminate = selected.size > 0 && selected.size < debtors.length;
        }
        updateDefaultPreview();
        table?.refresh();
        renderMobileList();
    }

    function updateDefaultPreview() {
        const box = document.getElementById("debtorsDefaultPreview");
        if (!box) return;
        const firstSelected = debtors.find((d) => selected.has(d.userId));
        const sample = firstSelected || debtors[0];
        if (!sample) {
            box.textContent = "سلام علی رضایی، شما مبلغ ۱٬۵۰۰٬۰۰۰ ریال بدهی بابت «تکواندو» در باشگاه دارید. لطفاً نسبت به تسویه اقدام فرمایید.";
            return;
        }
        box.textContent = buildDefaultMessage(sample);
    }

    function setModeUi(mode) {
        document.querySelectorAll(".debtors-mode-card").forEach((card) => {
            const input = card.querySelector('input[name="debtorsSmsMode"]');
            card.classList.toggle("is-active", !!input?.checked);
        });
        document.getElementById("debtorsDefaultBox")?.classList.toggle("d-none", mode !== "default");
        document.getElementById("debtorsCustomBox")?.classList.toggle("d-none", mode !== "custom");
    }

    function mobileTotalPages() {
        return Math.max(1, Math.ceil(debtors.length / pageSize));
    }

    function renderMobileList() {
        const host = document.getElementById("debtorsMobileList");
        const pager = document.getElementById("debtorsMobilePager");
        if (!host) return;

        if (!debtors.length) {
            host.innerHTML = `<div class="debtors-m-empty">بدهکاری ثبت نشده است</div>`;
            pager?.classList.add("d-none");
            return;
        }

        const tp = mobileTotalPages();
        if (mobilePage > tp) mobilePage = tp;
        const start = (mobilePage - 1) * pageSize;
        const rows = debtors.slice(start, start + pageSize);

        host.innerHTML = rows.map((d, i) => {
            const checked = selected.has(d.userId) ? "checked" : "";
            const active = selected.has(d.userId) ? " is-checked" : "";
            return `
            <label class="debtors-m-item${active}">
                <input class="form-check-input debtors-row-check" type="checkbox"
                       data-user-id="${d.userId}" ${checked} />
                <div class="debtors-m-body">
                    <div class="debtors-m-top">
                        <div class="debtors-m-name">${PoolApi.escapeHtml(d.fullName)}</div>
                        <div class="debtors-m-debt">${money(d.totalDebt)} ریال</div>
                    </div>
                    <div class="debtors-m-phone" dir="ltr">${PoolApi.escapeHtml(d.mobile || "—")}</div>
                    <div class="debtors-m-packages">${PoolApi.escapeHtml(d.packagesSummary || "—")}</div>
                    <div class="debtors-m-index">#${start + i + 1}</div>
                </div>
            </label>`;
        }).join("");

        if (!pager) return;
        if (debtors.length <= pageSize) {
            pager.classList.add("d-none");
            return;
        }

        pager.classList.remove("d-none");
        const end = Math.min(start + pageSize, debtors.length);
        pager.innerHTML = `
            <span class="debtors-m-pager-info">نمایش ${money(start + 1)} تا ${money(end)} از ${money(debtors.length)}</span>
            <div class="debtors-m-pager-btns">
                <button type="button" class="btn btn-sm btn-outline-secondary" id="debtorsMobPrev" ${mobilePage <= 1 ? "disabled" : ""}>
                    <i class="bi bi-chevron-right"></i> قبلی
                </button>
                <span class="debtors-m-pager-num">صفحه ${money(mobilePage)} از ${money(tp)}</span>
                <button type="button" class="btn btn-sm btn-outline-secondary" id="debtorsMobNext" ${mobilePage >= tp ? "disabled" : ""}>
                    بعدی <i class="bi bi-chevron-left"></i>
                </button>
            </div>`;
    }

    const table = PoolTable.createTable({
        container: "#debtorsTable",
        pageSize,
        idKey: "userId",
        emptyText: "بدهکاری ثبت نشده است",
        columns: [
            {
                title: "",
                width: "44px",
                className: "text-center",
                align: "center",
                render: (row) => {
                    const checked = selected.has(row.userId) ? "checked" : "";
                    return `<input class="form-check-input debtors-row-check" type="checkbox"
                        data-user-id="${row.userId}" ${checked} aria-label="انتخاب" />`;
                }
            },
            PoolTable.col.index(),
            PoolTable.col.text("fullName", "نام"),
            {
                title: "موبایل",
                cellClass: "text-nowrap",
                render: (row) => `<span dir="ltr" class="debtors-desk-phone">${PoolApi.escapeHtml(row.mobile || "—")}</span>`
            },
            {
                title: "پکیج‌ها",
                render: (row) => PoolApi.escapeHtml(row.packagesSummary || "—")
            },
            {
                title: "بدهی",
                cellClass: "text-danger fw-bold text-nowrap",
                render: (row) => `${money(row.totalDebt)} ریال`
            }
        ],
        rowClass: (row) => selected.has(row.userId) ? "debtors-row-selected" : ""
    });

    async function load() {
        hideAlert();
        table.setLoading();
        const mobileHost = document.getElementById("debtorsMobileList");
        if (mobileHost) mobileHost.innerHTML = `<div class="debtors-m-empty">در حال بارگذاری...</div>`;
        try {
            const result = await PoolApi.post(urls.list, {});
            document.getElementById("debtorsLoading")?.classList.add("d-none");
            document.getElementById("debtorsContent")?.classList.remove("d-none");

            if (!PoolApi.isSuccess(result)) {
                debtors = [];
                table.setError(PoolApi.getMessage(result));
                if (mobileHost) mobileHost.innerHTML = `<div class="debtors-m-empty text-danger">${PoolApi.escapeHtml(PoolApi.getMessage(result))}</div>`;
                showAlert(PoolApi.getMessage(result, "خطا در بارگذاری"), false);
                return;
            }

            const data = result.data || {};
            clubName = data.clubName || data.ClubName || "";
            smsBalance = Number(data.smsBalance ?? data.SmsBalance ?? 0) || 0;
            debtors = (data.debtors || data.Debtors || []).map((d) => ({
                userId: Number(d.userId ?? d.UserId),
                fullName: d.fullName ?? d.FullName ?? "بدون نام",
                mobile: d.mobile ?? d.Mobile ?? "",
                totalDebt: Number(d.totalDebt ?? d.TotalDebt ?? 0),
                packagesSummary: d.packagesSummary ?? d.PackagesSummary ?? ""
            })).filter((d) => d.userId > 0);

            selected.clear();
            mobilePage = 1;
            const balEl = document.getElementById("debtorsSmsBalance");
            if (balEl) balEl.textContent = `اعتبار پیامک: ${smsBalance.toLocaleString("fa-IR")}`;

            const countEl = document.getElementById("debtorsCountText");
            if (countEl) {
                countEl.textContent = debtors.length
                    ? `${debtors.length.toLocaleString("fa-IR")} بدهکار`
                    : "بدون بدهکار";
            }

            const serverPreview = data.defaultPreview || data.DefaultPreview;
            if (serverPreview && document.getElementById("debtorsDefaultPreview") && !debtors.length) {
                document.getElementById("debtorsDefaultPreview").textContent = serverPreview;
            }

            table.setData(debtors);
            updateSelectedCount();
            setModeUi(document.querySelector('input[name="debtorsSmsMode"]:checked')?.value || "default");
        } catch {
            document.getElementById("debtorsLoading")?.classList.add("d-none");
            document.getElementById("debtorsContent")?.classList.remove("d-none");
            debtors = [];
            table.setError("خطا در ارتباط با سرور");
            if (mobileHost) mobileHost.innerHTML = `<div class="debtors-m-empty text-danger">خطا در ارتباط با سرور</div>`;
            showAlert("خطا در ارتباط با سرور", false);
        }
    }

    async function sendSms() {
        const mode = document.querySelector('input[name="debtorsSmsMode"]:checked')?.value || "default";
        const userIds = [...selected];
        if (!userIds.length) {
            showAlert("حداقل یک بدهکار انتخاب کنید", false);
            return;
        }

        const payload = {
            userIds,
            mode,
            customMessage: document.getElementById("debtorsCustomMessage")?.value || ""
        };

        if (mode === "custom" && !payload.customMessage.trim()) {
            showAlert("متن پیامک را وارد کنید", false);
            return;
        }

        hideAlert();
        const btn = document.getElementById("btnDebtorsSendSms");
        if (btn) btn.disabled = true;
        try {
            const result = await PoolApi.post(urls.sendSms, payload);
            showAlert(PoolApi.getMessage(result, "نتیجه ارسال"), PoolApi.isSuccess(result));
            if (PoolApi.isSuccess(result)) {
                selected.clear();
                await load();
            }
        } catch {
            showAlert("خطا در ارتباط با سرور", false);
        } finally {
            updateSelectedCount();
        }
    }

    document.getElementById("debtorsTable")?.addEventListener("change", (e) => {
        const input = e.target.closest(".debtors-row-check");
        if (!input) return;
        const id = parseInt(input.getAttribute("data-user-id"), 10);
        if (!id) return;
        if (input.checked) selected.add(id);
        else selected.delete(id);
        updateSelectedCount();
    });

    document.getElementById("debtorsMobileList")?.addEventListener("change", (e) => {
        const input = e.target.closest(".debtors-row-check");
        if (!input) return;
        const id = parseInt(input.getAttribute("data-user-id"), 10);
        if (!id) return;
        if (input.checked) selected.add(id);
        else selected.delete(id);
        updateSelectedCount();
    });

    document.getElementById("debtorsMobilePager")?.addEventListener("click", (e) => {
        if (e.target.closest("#debtorsMobPrev")) {
            if (mobilePage > 1) {
                mobilePage -= 1;
                renderMobileList();
            }
        }
        if (e.target.closest("#debtorsMobNext")) {
            if (mobilePage < mobileTotalPages()) {
                mobilePage += 1;
                renderMobileList();
            }
        }
    });

    document.getElementById("debtorsSelectAll")?.addEventListener("change", (e) => {
        selected.clear();
        if (e.target.checked) {
            debtors.forEach((d) => selected.add(d.userId));
        }
        updateSelectedCount();
    });

    document.querySelectorAll('input[name="debtorsSmsMode"]').forEach((input) => {
        input.addEventListener("change", () => setModeUi(input.value));
    });

    document.getElementById("btnDebtorsSendSms")?.addEventListener("click", sendSms);

    load();
})();

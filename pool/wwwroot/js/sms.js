(function () {
    const urls = {
        status: "/Subscription/Status",
        smsRecipients: "/Subscription/SmsRecipients",
        sendSms: "/Subscription/SendSms"
    };

    let smsRecipients = [];
    let smsSelected = new Set();
    let smsBalance = 0;

    const esc = (t) => (window.PoolApi?.escapeHtml ? PoolApi.escapeHtml(t) : String(t ?? ""));

    function showAlert(message, ok) {
        const el = document.getElementById("smsAlert");
        if (!el) return;
        el.textContent = message;
        el.className = "alert mb-3 " + (ok ? "alert-success" : "alert-danger");
        el.classList.remove("d-none");
        el.scrollIntoView({ behavior: "smooth", block: "nearest" });
    }

    function hideAlert() {
        document.getElementById("smsAlert")?.classList.add("d-none");
    }

    function updateSelectedCount() {
        const el = document.getElementById("smsSelectedCount");
        if (el) el.textContent = `${smsSelected.size.toLocaleString("fa-IR")} نفر انتخاب شده`;
    }

    function renderRecipients(filter = "") {
        const host = document.getElementById("smsRecipientGrid");
        if (!host) return;

        const q = filter.trim().toLowerCase();
        const rows = smsRecipients.filter((r) => {
            if (!q) return true;
            const hay = `${r.fullName || ""} ${r.mobile || ""} ${r.roleName || ""}`.toLowerCase();
            return hay.includes(q);
        });

        if (!rows.length) {
            host.innerHTML = `<div class="col-12 sms-grid-empty">کاربری با شماره موبایل یافت نشد</div>`;
            return;
        }

        host.innerHTML = rows.map((r) => {
            const checked = smsSelected.has(r.userId) ? " checked" : "";
            return `<div class="col-12 col-md-6 col-lg-4 sms-user-card">
                <label>
                    <input type="checkbox" class="form-check-input mt-1 sms-recipient-check" data-user-id="${r.userId}"${checked}>
                    <span class="sms-user-card-body">
                        <strong>${esc(r.fullName || "—")}</strong>
                        <small>${esc(r.roleName || "")}</small>
                        <small dir="ltr">${esc(r.mobile || "")}</small>
                    </span>
                </label>
            </div>`;
        }).join("");

        updateSelectedCount();
    }

    async function loadRecipients() {
        const result = await PoolApi.post(urls.smsRecipients, {});
        if (!PoolApi.isSuccess(result)) return;
        smsRecipients = (result.data || []).map((r) => ({
            userId: r.userId ?? r.UserId,
            fullName: r.fullName ?? r.FullName,
            mobile: r.mobile ?? r.Mobile,
            roleName: r.roleName ?? r.RoleName
        }));
        smsSelected.clear();
        renderRecipients(document.getElementById("smsUserSearch")?.value || "");
    }

    function setReady(hasCredit) {
        document.getElementById("smsLoading")?.classList.add("d-none");
        document.getElementById("smsContent")?.classList.remove("d-none");
        document.getElementById("smsNoCredit")?.classList.toggle("d-none", hasCredit);
        document.getElementById("smsMain")?.classList.toggle("d-none", !hasCredit);
        document.getElementById("btnSendSms")?.toggleAttribute("disabled", !hasCredit);
    }

    async function load() {
        try {
            const result = await PoolApi.post(urls.status, {});
            if (!PoolApi.isSuccess(result)) {
                setReady(false);
                showAlert(PoolApi.getMessage(result, "خطا در بارگذاری"), false);
                return;
            }
            const data = result.data ?? result.Data ?? {};
            smsBalance = Number(data.smsBalance ?? data.SmsBalance ?? 0) || 0;
            const balanceEl = document.getElementById("smsBalanceText");
            if (balanceEl) {
                balanceEl.textContent = `${smsBalance.toLocaleString("fa-IR")} پیامک`;
            }
            const hasCredit = smsBalance > 0;
            setReady(hasCredit);
            if (hasCredit) await loadRecipients();
        } catch {
            setReady(false);
            showAlert("خطا در ارتباط با سرور", false);
        }
    }

    async function sendSms(userIds, messageBody) {
        hideAlert();
        const btn = document.getElementById("btnSendSms");
        if (btn) btn.disabled = true;
        try {
            const result = await PoolApi.post(urls.sendSms, {
                userIds,
                messageBody
            });
            showAlert(PoolApi.getMessage(result, "نتیجه ارسال"), PoolApi.isSuccess(result));
            if (PoolApi.isSuccess(result)) {
                document.getElementById("smsBody").value = "";
                smsSelected.clear();
                await load();
            }
        } finally {
            if (btn && smsBalance > 0) btn.disabled = false;
        }
    }

    document.getElementById("btnSendSms")?.addEventListener("click", async () => {
        const body = document.getElementById("smsBody")?.value.trim() || "";
        const userIds = [...smsSelected];
        if (!body) {
            showAlert("متن پیامک را وارد کنید", false);
            return;
        }
        if (!userIds.length) {
            showAlert("حداقل یک گیرنده انتخاب کنید", false);
            return;
        }
        await sendSms(userIds, body);
    });

    document.getElementById("smsUserSearch")?.addEventListener("input", (e) => {
        renderRecipients(e.target.value);
    });

    document.getElementById("smsRecipientGrid")?.addEventListener("change", (e) => {
        const cb = e.target.closest(".sms-recipient-check");
        if (!cb) return;
        const id = parseInt(cb.dataset.userId, 10);
        if (cb.checked) smsSelected.add(id);
        else smsSelected.delete(id);
        updateSelectedCount();
    });

    document.getElementById("btnSmsSelectAll")?.addEventListener("click", () => {
        smsRecipients.forEach((r) => smsSelected.add(r.userId));
        renderRecipients(document.getElementById("smsUserSearch")?.value || "");
    });

    document.getElementById("btnSmsClearAll")?.addEventListener("click", () => {
        smsSelected.clear();
        renderRecipients(document.getElementById("smsUserSearch")?.value || "");
    });

    window.PoolSms = {
        openForUser(user) {
            if (!user) return;
            const id = user.userId ?? user.id ?? user.Id;
            if (!id) return;
            smsSelected.clear();
            smsSelected.add(id);
            renderRecipients("");
            document.getElementById("smsBody")?.focus();
            document.querySelector(".sms-compose")?.scrollIntoView({ behavior: "smooth" });
        },
        async sendToUser(userId, messageBody) {
            if (!messageBody?.trim()) {
                return { ok: false, message: "متن پیامک را وارد کنید" };
            }
            const result = await PoolApi.post(urls.sendSms, {
                userIds: [userId],
                messageBody: messageBody.trim()
            });
            return {
                ok: PoolApi.isSuccess(result),
                message: PoolApi.getMessage(result, "نتیجه ارسال")
            };
        }
    };

    load();
})();

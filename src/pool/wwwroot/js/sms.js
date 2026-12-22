(function () {
    const urls = {
        status: "/Subscription/Status",
        smsSearch: "/Subscription/SmsSearch",
        sendSms: "/Subscription/SendSms",
        smsClasses: "/Subscription/SmsClasses",
        smsClassRecipients: "/Subscription/SmsClassRecipients",
        notifyChannels: "/Subscription/NotifyChannels"
    };

    /** @type {Map<number, {userId:number, fullName:string, mobile:string, roleName:string}>} */
    const selected = new Map();
    /** @type {Array<{id:string, name:string, username:string|null, platform:number}>} */
    let botChannels = [];
    let hasBotSubscription = false;
    let searchHits = [];
    let searchTimer = null;
    let searchSeq = 0;
    let smsBalance = 0;
    let activeIndex = -1;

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

    function bindChannelCardToggle(root) {
        root?.querySelectorAll(".sms-channel-card").forEach((card) => {
            const input = card.querySelector('input[type="checkbox"]');
            if (!input) return;
            const sync = () => card.classList.toggle("is-active", input.checked);
            input.addEventListener("change", sync);
            sync();
        });
    }

    function renderBotChannels() {
        const host = document.getElementById("smsBotChannels");
        if (!host) return;
        if (!hasBotSubscription) {
            host.innerHTML = `
            <label class="sms-channel-card bale" style="opacity:.65;cursor:default">
                <input type="checkbox" disabled />
                <span class="sms-channel-icon"><i class="bi bi-robot"></i></span>
                <span class="sms-channel-text">
                    <strong>ربات</strong>
                    <small>اشتراک ربات فعال نیست — از بخش اشتراک خریداری کنید</small>
                </span>
            </label>`;
            return;
        }
        if (!botChannels.length) {
            host.innerHTML = `
            <label class="sms-channel-card bot" style="opacity:.65;cursor:default">
                <input type="checkbox" disabled />
                <span class="sms-channel-icon"><i class="bi bi-robot"></i></span>
                <span class="sms-channel-text">
                    <strong>ربات</strong>
                    <small>توکن ثبت نشده — <a href="/Subscription/BotToken">ثبت توکن ربات</a></small>
                </span>
            </label>`;
            return;
        }
        host.innerHTML = botChannels.map((b) => {
            const info = NotifyUi.botTitle(b);
            return `
            <label class="sms-channel-card ${info.meta.cardClass}">
                <input type="checkbox" class="channel-bot" data-bot-id="${esc(b.id)}" data-platform="${b.platform}" />
                <span class="sms-channel-icon"><i class="bi ${info.meta.icon}"></i></span>
                <span class="sms-channel-text">
                    <strong>${esc(info.title)}</strong>
                    <small>${esc(info.sub)}</small>
                </span>
            </label>`;
        }).join("");
        bindChannelCardToggle(host);
    }

    function getSelectedChannels() {
        const channelSms = !!document.getElementById("channelSms")?.checked;
        const selectedBots = [...document.querySelectorAll(".channel-bot:checked")].map((el) => {
            const id = el.getAttribute("data-bot-id");
            const bot = botChannels.find((b) => b.id === id);
            return bot || { id, platform: Number(el.getAttribute("data-platform") || 0) };
        }).filter((b) => b.id);
        return {
            channelSms,
            channelBale: selectedBots.length > 0,
            botIds: selectedBots.map((b) => b.id),
            bots: selectedBots
        };
    }

    function selectedChannelRows(channels) {
        const rows = [];
        if (channels.channelSms) {
            rows.push({ key: "sms", title: "پیامک (SMS)", message: "از اعتبار پیامک باشگاه" });
        }
        (channels.bots || []).forEach((b) => {
            const info = NotifyUi.botTitle(b);
            rows.push({
                key: info.meta.key,
                title: info.meta.label,
                message: info.sub
            });
        });
        return rows;
    }

    async function loadChannels() {
        try {
            const result = await PoolApi.post(urls.notifyChannels, {});
            if (PoolApi.isSuccess(result)) {
                const data = result.data || {};
                hasBotSubscription = !!(data.hasBot ?? data.HasBot);
                botChannels = hasBotSubscription
                    ? (data.bots || data.Bots || []).map((b) => ({
                        id: String(b.id ?? b.Id ?? ""),
                        name: b.name ?? b.Name ?? "ربات",
                        username: b.username ?? b.Username ?? null,
                        platform: Number(b.platform ?? b.Platform ?? 0)
                    })).filter((b) => b.id)
                    : [];
            }
        } catch {
            botChannels = [];
            hasBotSubscription = false;
        }
        renderBotChannels();
        bindChannelCardToggle(document.getElementById("smsChannelGrid"));
    }

    function normalizeUser(r) {
        return {
            userId: Number(r.userId ?? r.UserId),
            fullName: r.fullName ?? r.FullName ?? "—",
            mobile: r.mobile ?? r.Mobile ?? "",
            roleName: r.roleName ?? r.RoleName ?? ""
        };
    }

    function updateSelectedCount() {
        const el = document.getElementById("smsSelectedCount");
        if (el) el.textContent = `${selected.size.toLocaleString("fa-IR")} نفر`;
    }

    function renderSelected() {
        const box = document.getElementById("smsSelectedBox");
        if (!box) return;

        if (!selected.size) {
            box.innerHTML = `<div class="sms-selected-empty" id="smsSelectedEmpty">هنوز گیرنده‌ای انتخاب نشده است</div>`;
            updateSelectedCount();
            return;
        }

        box.innerHTML = [...selected.values()].map((u) => `
            <div class="sms-chip" data-user-id="${u.userId}">
                <span class="sms-chip-text">
                    <strong>${esc(u.fullName)}</strong>
                    <small>${esc(u.mobile || "—")}</small>
                </span>
                <button type="button" class="sms-chip-remove" data-remove-id="${u.userId}" aria-label="حذف">
                    <i class="bi bi-x-lg"></i>
                </button>
            </div>`).join("");

        updateSelectedCount();
    }

    function hideSearchResults() {
        const host = document.getElementById("smsSearchResults");
        if (!host) return;
        host.classList.add("d-none");
        host.innerHTML = "";
        searchHits = [];
        activeIndex = -1;
    }

    function renderSearchResults(rows, query) {
        const host = document.getElementById("smsSearchResults");
        if (!host) return;

        if (!query || query.trim().length < 2) {
            hideSearchResults();
            return;
        }

        if (!rows.length) {
            host.innerHTML = `<div class="sms-search-empty">نتیجه‌ای پیدا نشد</div>`;
            host.classList.remove("d-none");
            activeIndex = -1;
            return;
        }

        searchHits = rows;
        activeIndex = -1;
        host.innerHTML = rows.map((r, i) => {
            const already = selected.has(r.userId);
            return `<button type="button"
                        class="sms-search-item${already ? " is-active" : ""}"
                        role="option"
                        data-index="${i}"
                        data-user-id="${r.userId}">
                    <span class="sms-search-item-main">
                        <strong>${esc(r.fullName)}</strong>
                        <small dir="ltr">${esc(r.mobile || "—")}</small>
                    </span>
                    <span class="sms-search-item-meta">${already ? "انتخاب شده" : esc(r.roleName || "")}</span>
                </button>`;
        }).join("");
        host.classList.remove("d-none");
    }

    function setActiveResult(index) {
        const host = document.getElementById("smsSearchResults");
        if (!host || !searchHits.length) return;
        activeIndex = Math.max(0, Math.min(index, searchHits.length - 1));
        host.querySelectorAll(".sms-search-item").forEach((el, i) => {
            el.classList.toggle("is-active", i === activeIndex);
        });
        host.querySelector(`.sms-search-item[data-index="${activeIndex}"]`)
            ?.scrollIntoView({ block: "nearest" });
    }

    function addRecipient(user) {
        if (!user?.userId) return;
        selected.set(user.userId, user);
        renderSelected();
        renderSearchResults(searchHits, document.getElementById("smsUserSearch")?.value || "");
        const input = document.getElementById("smsUserSearch");
        if (input) {
            input.value = "";
            input.focus();
        }
        hideSearchResults();
    }

    function removeRecipient(userId) {
        selected.delete(userId);
        renderSelected();
    }

    async function searchUsers(query) {
        const q = (query || "").trim();
        if (q.length < 2) {
            hideSearchResults();
            return;
        }

        const seq = ++searchSeq;
        const host = document.getElementById("smsSearchResults");
        if (host) {
            host.innerHTML = `<div class="sms-search-hint">در حال جستجو...</div>`;
            host.classList.remove("d-none");
        }

        try {
            const result = await PoolApi.post(urls.smsSearch, { query: q, limit: 12 });
            if (seq !== searchSeq) return;
            if (!PoolApi.isSuccess(result)) {
                host.innerHTML = `<div class="sms-search-empty">${esc(PoolApi.getMessage(result, "خطا در جستجو"))}</div>`;
                return;
            }
            const rows = (result.data || []).map(normalizeUser).filter((u) => u.userId > 0);
            renderSearchResults(rows, q);
        } catch {
            if (seq !== searchSeq) return;
            if (host) host.innerHTML = `<div class="sms-search-empty">خطا در ارتباط با سرور</div>`;
        }
    }

    function scheduleSearch(value) {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(() => searchUsers(value), 280);
    }

    function setReady(canSend) {
        document.getElementById("smsLoading")?.classList.add("d-none");
        document.getElementById("smsContent")?.classList.remove("d-none");
        document.getElementById("smsNoCredit")?.classList.toggle("d-none", canSend);
        document.getElementById("smsMain")?.classList.toggle("d-none", !canSend);
        document.getElementById("btnSendSms")?.toggleAttribute("disabled", !canSend);
    }

    async function load() {
        try {
            await loadChannels();
            const result = await PoolApi.post(urls.status, {});
            if (!PoolApi.isSuccess(result)) {
                setReady(botChannels.length > 0);
                showAlert(PoolApi.getMessage(result, "خطا در بارگذاری"), false);
                return;
            }
            const data = result.data ?? result.Data ?? {};
            smsBalance = Number(data.smsBalance ?? data.SmsBalance ?? 0) || 0;
            const balanceEl = document.getElementById("smsBalanceText");
            if (balanceEl) {
                balanceEl.textContent = `${smsBalance.toLocaleString("fa-IR")} پیامک`;
            }
            const canSend = smsBalance > 0 || botChannels.length > 0;
            setReady(canSend);
            renderSelected();
            if (canSend) {
                await loadSmsClasses();
            }
            // اگر فقط بله داریم و پیامک نداریم، پیامک را untick نکن؛ کاربر خودش انتخاب کند
            if (smsBalance <= 0) {
                const smsCb = document.getElementById("channelSms");
                if (smsCb) {
                    smsCb.checked = false;
                    smsCb.closest(".sms-channel-card")?.classList.remove("is-active");
                }
            }
        } catch {
            setReady(botChannels.length > 0);
            showAlert("خطا در ارتباط با سرور", false);
        }
    }

    async function loadSmsClasses() {
        const select = document.getElementById("smsClassSelect");
        const btn = document.getElementById("btnSmsAddClass");
        if (!select) return;
        try {
            const result = await PoolApi.post(urls.smsClasses, {});
            if (!PoolApi.isSuccess(result)) {
                select.innerHTML = `<option value="">خطا در بارگذاری کلاس‌ها</option>`;
                if (btn) btn.disabled = true;
                return;
            }
            const rows = result.data || [];
            select.innerHTML = `<option value="">انتخاب کلاس...</option>` + rows.map((c) => {
                const id = c.companyServiceId ?? c.CompanyServiceId;
                const name = esc(c.serviceName ?? c.ServiceName ?? "بدون نام");
                const count = Number(c.activeStudentCount ?? c.ActiveStudentCount ?? 0);
                const label = `${name} (${count.toLocaleString("fa-IR")} شاگرد)`;
                return `<option value="${id}">${label}</option>`;
            }).join("");
            if (btn) btn.disabled = !select.value;
        } catch {
            select.innerHTML = `<option value="">خطا در بارگذاری کلاس‌ها</option>`;
            if (btn) btn.disabled = true;
        }
    }

    async function addClassRecipients() {
        const select = document.getElementById("smsClassSelect");
        const btn = document.getElementById("btnSmsAddClass");
        const hint = document.getElementById("smsClassHint");
        const id = parseInt(select?.value || "0", 10);
        const classLabel = select?.selectedOptions?.[0]?.textContent || "کلاس";
        if (!id) {
            showAlert("ابتدا یک کلاس انتخاب کنید", false);
            return;
        }
        hideAlert();
        if (btn) btn.disabled = true;
        try {
            const result = await PoolApi.post(urls.smsClassRecipients, { companyServiceId: id });
            if (!PoolApi.isSuccess(result)) {
                showAlert(PoolApi.getMessage(result, "خطا در دریافت شاگردان"), false);
                return;
            }
            const rows = (result.data || []).map(normalizeUser).filter((u) => u.userId > 0);
            selected.clear();
            rows.forEach((u) => selected.set(u.userId, u));
            renderSelected();

            if (!rows.length) {
                showAlert("برای این کلاس شاگرد فعالی با موبایل یافت نشد", false);
            } else {
                showAlert(
                    `${rows.length.toLocaleString("fa-IR")} شاگرد کلاس «${classLabel}» به گیرندگان اضافه شد`,
                    true
                );
            }

            // ریست تا همان کلاس دوباره قابل انتخاب باشد
            if (select) select.value = "";
            if (hint) {
                hint.textContent = "با انتخاب کلاس، لیست گیرندگان پاک و شاگردان همان کلاس جایگزین می‌شوند.";
            }
        } catch {
            showAlert("خطا در ارتباط با سرور", false);
        } finally {
            if (btn) btn.disabled = true;
        }
    }

    async function sendSms(userIds, messageBody) {
        hideAlert();
        const channels = getSelectedChannels();
        if (!channels.channelSms && !channels.channelBale) {
            showAlert("حداقل یکی از کانال‌های پیامک، تلگرام یا بله را انتخاب کنید", false);
            return;
        }

        const confirmed = await NotifyUi.confirmSend({
            summary: `پیام برای ${userIds.length.toLocaleString("fa-IR")} نفر از این کانال‌ها ارسال شود:`,
            channels: selectedChannelRows(channels)
        });
        if (!confirmed) return;

        const btn = document.getElementById("btnSendSms");
        if (btn) btn.disabled = true;
        try {
            const result = await PoolApi.post(urls.sendSms, {
                userIds,
                messageBody,
                channelSms: channels.channelSms,
                channelBale: channels.channelBale,
                botIds: channels.botIds
            });
            const data = result.data || result.Data || {};
            NotifyUi.showResult({
                success: PoolApi.isSuccess(result),
                message: PoolApi.getMessage(result, "نتیجه ارسال"),
                channels: data.channels || data.Channels || []
            });
            if (PoolApi.isSuccess(result)) {
                document.getElementById("smsBody").value = "";
                selected.clear();
                renderSelected();
                hideSearchResults();
                await load();
            }
        } finally {
            if (btn && smsBalance > 0) btn.disabled = false;
        }
    }

    document.getElementById("btnSendSms")?.addEventListener("click", async () => {
        const body = document.getElementById("smsBody")?.value.trim() || "";
        const userIds = [...selected.keys()];
        if (!body) {
            showAlert("متن پیام را وارد کنید", false);
            return;
        }
        if (!userIds.length) {
            showAlert("حداقل یک گیرنده انتخاب کنید", false);
            return;
        }
        const channels = getSelectedChannels();
        if (!channels.channelSms && !channels.channelBale) {
            showAlert("حداقل یکی از کانال‌های پیامک، تلگرام یا بله را انتخاب کنید", false);
            return;
        }
        if (channels.channelSms && smsBalance <= 0) {
            showAlert("اعتبار پیامک ندارید. پیامک را بردارید یا فقط ربات را بزنید.", false);
            return;
        }
        await sendSms(userIds, body);
    });

    const searchInput = document.getElementById("smsUserSearch");
    searchInput?.addEventListener("input", (e) => {
        scheduleSearch(e.target.value);
    });
    searchInput?.addEventListener("keydown", (e) => {
        if (e.key === "ArrowDown") {
            e.preventDefault();
            setActiveResult(activeIndex < 0 ? 0 : activeIndex + 1);
        } else if (e.key === "ArrowUp") {
            e.preventDefault();
            setActiveResult(activeIndex < 0 ? 0 : activeIndex - 1);
        } else if (e.key === "Enter") {
            if (activeIndex >= 0 && searchHits[activeIndex]) {
                e.preventDefault();
                addRecipient(searchHits[activeIndex]);
            }
        } else if (e.key === "Escape") {
            hideSearchResults();
        }
    });

    document.getElementById("smsSearchResults")?.addEventListener("mousedown", (e) => {
        const item = e.target.closest(".sms-search-item");
        if (!item) return;
        e.preventDefault();
        const id = parseInt(item.dataset.userId, 10);
        const user = searchHits.find((x) => x.userId === id);
        if (user) addRecipient(user);
    });

    document.getElementById("smsSelectedBox")?.addEventListener("click", (e) => {
        const btn = e.target.closest("[data-remove-id]");
        if (!btn) return;
        const id = parseInt(btn.getAttribute("data-remove-id"), 10);
        if (id > 0) removeRecipient(id);
    });

    document.getElementById("btnSmsClearAll")?.addEventListener("click", () => {
        selected.clear();
        renderSelected();
    });

    document.getElementById("smsClassSelect")?.addEventListener("change", async (e) => {
        const btn = document.getElementById("btnSmsAddClass");
        if (btn) btn.disabled = !e.target.value;
        const hint = document.getElementById("smsClassHint");
        if (!e.target.value) {
            if (hint) {
                hint.textContent = "با انتخاب کلاس، لیست گیرندگان پاک و شاگردان همان کلاس جایگزین می‌شوند.";
            }
            return;
        }
        if (hint) hint.textContent = "در حال بارگذاری شاگردان کلاس...";
        await addClassRecipients();
    });

    document.getElementById("btnSmsAddClass")?.addEventListener("click", addClassRecipients);

    document.addEventListener("click", (e) => {
        if (e.target.closest(".sms-search-wrap")) return;
        hideSearchResults();
    });

    window.PoolSms = {
        openForUser(user) {
            if (!user) return;
            const normalized = normalizeUser({
                userId: user.userId ?? user.id ?? user.Id,
                fullName: user.fullName || `${user.firstName || ""} ${user.lastName || ""}`.trim(),
                mobile: user.mobile,
                roleName: user.roleName || user.roleFarsiName
            });
            if (!normalized.userId) return;
            selected.clear();
            selected.set(normalized.userId, normalized);
            renderSelected();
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

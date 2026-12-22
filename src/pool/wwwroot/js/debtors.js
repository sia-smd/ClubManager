(function () {
    const urls = {
        list: "/Debtor/List",
        sendSms: "/Debtor/SendSms",
        notifyChannels: "/Subscription/NotifyChannels"
    };

    const canSendSms = document.querySelector(".debtors-page")?.getAttribute("data-can-send-sms") === "1";
    const pageSize = 15;
    /** @type {Array<{userId:number, fullName:string, mobile:string, totalDebt:number, packagesSummary:string, packages:any[]}>} */
    let debtors = [];
    /** @type {Array<{id:string, name:string, username:string|null}>} */
    let botChannels = [];
    let hasBotSubscription = false;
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
        const club = (clubName || "").trim() || "باشگاه";
        const packages = Array.isArray(d.packages) ? d.packages.filter((p) => Number(p.debtAmount) > 0) : [];
        if (!packages.length) {
            return `سلام ${name}، در حال حاضر بدهی ثبت‌شده‌ای برای شما در ${club} وجود ندارد.`;
        }
        const lines = [`سلام ${name}، بدهی‌های شما در ${club}:`];
        packages
            .slice()
            .sort((a, b) => Number(b.debtAmount) - Number(a.debtAmount))
            .forEach((p) => {
                const pkg = (p.serviceName || "").trim() || "پکیج";
                lines.push(`• ${pkg}: ${money(p.debtAmount)} ریال`);
            });
        if (packages.length > 1) {
            lines.push(`جمع کل: ${money(d.totalDebt)} ریال`);
        }
        lines.push("لطفاً نسبت به تسویه اقدام فرمایید.");
        return lines.join("\n");
    }

    function renderPackages(d) {
        const packages = Array.isArray(d.packages) ? d.packages.filter((p) => Number(p.debtAmount) > 0) : [];
        if (!packages.length) {
            return `<span class="text-muted">—</span>`;
        }
        return `<ul class="debtors-pkg-list">${packages
            .map((p) => {
                const pkg = PoolApi.escapeHtml((p.serviceName || "").trim() || "پکیج");
                return `<li><span class="debtors-pkg-name">${pkg}</span><span class="debtors-pkg-amt">${money(p.debtAmount)} ریال</span></li>`;
            })
            .join("")}</ul>`;
    }

    function updateSelectedCount() {
        const el = document.getElementById("debtorsSelectedCount");
        if (el) el.textContent = `${selected.size.toLocaleString("fa-IR")} نفر انتخاب شده`;
        const btn = document.getElementById("btnDebtorsSendSms");
        const channels = getDebtorsChannels();
        const canBale = channels.channelBale;
        const canSms = channels.channelSms && smsBalance > 0;
        if (btn) btn.disabled = !(canSendSms && selected.size > 0 && (canSms || canBale));
        const all = document.getElementById("debtorsSelectAll");
        if (all) {
            all.checked = debtors.length > 0 && selected.size === debtors.length;
            all.indeterminate = selected.size > 0 && selected.size < debtors.length;
        }
        updateDefaultPreview();
        table?.refresh();
        renderMobileList();
    }

    function getDebtorsChannels() {
        const channelSms = !!document.getElementById("debtorsChannelSms")?.checked;
        const selectedBots = [...document.querySelectorAll("#debtorsBotChannels .channel-bot:checked")].map((el) => {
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

    function bindChannelCards(root) {
        root?.querySelectorAll(".sms-channel-card").forEach((card) => {
            const input = card.querySelector('input[type="checkbox"]');
            if (!input) return;
            const sync = () => {
                card.classList.toggle("is-active", input.checked);
                updateSelectedCount();
            };
            input.addEventListener("change", sync);
            sync();
        });
    }

    function mapBotChannels(raw) {
        if (!hasBotSubscription) return [];
        return (raw || []).map((b) => ({
            id: String(b.id ?? b.Id ?? ""),
            name: b.name ?? b.Name ?? "ربات",
            username: b.username ?? b.Username ?? null,
            platform: Number(b.platform ?? b.Platform ?? 0)
        })).filter((b) => b.id && b.id !== "00000000-0000-0000-0000-000000000000");
    }

    async function refreshBotChannelsFromNotifyApi() {
        try {
            const result = await PoolApi.post(urls.notifyChannels, {});
            if (!PoolApi.isSuccess(result)) return;
            const data = result.data || {};
            hasBotSubscription = !!(data.hasBot ?? data.HasBot);
            botChannels = mapBotChannels(data.bots || data.Bots || []);
        } catch {
            /* ignore — list endpoint already tried */
        }
    }

    function renderDebtorsBotChannels() {
        const host = document.getElementById("debtorsBotChannels");
        if (!host) return;
        if (!hasBotSubscription) {
            host.innerHTML = `
            <label class="sms-channel-card bale" style="opacity:.65;cursor:default">
                <input type="checkbox" disabled />
                <span class="sms-channel-icon"><i class="bi bi-robot"></i></span>
                <span class="sms-channel-text">
                    <strong>ربات</strong>
                    <small>اشتراک ربات فعال نیست</small>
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
                <input type="checkbox" class="channel-bot" data-bot-id="${PoolApi.escapeHtml(b.id)}" data-platform="${b.platform}" />
                <span class="sms-channel-icon"><i class="bi ${info.meta.icon}"></i></span>
                <span class="sms-channel-text">
                    <strong>${PoolApi.escapeHtml(info.title)}</strong>
                    <small>${PoolApi.escapeHtml(info.sub)}</small>
                </span>
            </label>`;
        }).join("");
        bindChannelCards(document.getElementById("debtorsChannelGrid"));
    }

    function updateDefaultPreview() {
        const box = document.getElementById("debtorsDefaultPreview");
        if (!box) return;
        const firstSelected = debtors.find((d) => selected.has(d.userId));
        const sample = firstSelected || debtors[0];
        if (!sample) {
            box.textContent = "سلام علی رضایی، بدهی‌های شما در باشگاه:\n• تکواندو: ۱٬۵۰۰٬۰۰۰ ریال\nلطفاً نسبت به تسویه اقدام فرمایید.";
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
                    <div class="debtors-m-packages">${renderPackages(d)}</div>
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
                title: "بدهی هر کلاس",
                render: (row) => renderPackages(row)
            },
            {
                title: "جمع بدهی",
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
            hasBotSubscription = !!(data.hasBot ?? data.HasBot);
            botChannels = mapBotChannels(data.bots || data.Bots || []);
            if (hasBotSubscription && canSendSms && botChannels.length === 0) {
                await refreshBotChannelsFromNotifyApi();
            }
            renderDebtorsBotChannels();
            debtors = (data.debtors || data.Debtors || []).map((d) => ({
                userId: Number(d.userId ?? d.UserId),
                fullName: d.fullName ?? d.FullName ?? "بدون نام",
                mobile: d.mobile ?? d.Mobile ?? "",
                totalDebt: Number(d.totalDebt ?? d.TotalDebt ?? 0),
                packagesSummary: d.packagesSummary ?? d.PackagesSummary ?? "",
                packages: (d.packages || d.Packages || []).map((p) => ({
                    userCompanyServiceId: Number(p.userCompanyServiceId ?? p.UserCompanyServiceId ?? 0),
                    serviceName: p.serviceName ?? p.ServiceName ?? "پکیج",
                    debtAmount: Number(p.debtAmount ?? p.DebtAmount ?? 0)
                })).filter((p) => p.debtAmount > 0)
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

        const channels = getDebtorsChannels();
        if (!channels.channelSms && !channels.channelBale) {
            showAlert("حداقل یکی از کانال‌های پیامک، تلگرام یا بله را انتخاب کنید", false);
            return;
        }
        if (channels.channelSms && smsBalance <= 0) {
            showAlert("اعتبار پیامک ندارید. پیامک را بردارید یا فقط ربات را بزنید.", false);
            return;
        }

        const payload = {
            userIds,
            mode,
            customMessage: document.getElementById("debtorsCustomMessage")?.value || "",
            channelSms: channels.channelSms,
            channelBale: channels.channelBale,
            botIds: channels.botIds
        };

        if (mode === "custom" && !payload.customMessage.trim()) {
            showAlert("متن پیام را وارد کنید", false);
            return;
        }

        const confirmed = await NotifyUi.confirmSend({
            summary: `پیام برای ${userIds.length.toLocaleString("fa-IR")} بدهکار از این کانال‌ها ارسال شود:`,
            channels: selectedChannelRows(channels)
        });
        if (!confirmed) return;

        hideAlert();
        const btn = document.getElementById("btnDebtorsSendSms");
        if (btn) btn.disabled = true;
        try {
            const result = await PoolApi.post(urls.sendSms, payload);
            const data = result.data || result.Data || {};
            NotifyUi.showResult({
                success: PoolApi.isSuccess(result),
                message: PoolApi.getMessage(result, "نتیجه ارسال"),
                channels: data.channels || data.Channels || []
            });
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

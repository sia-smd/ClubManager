(function () {
    const urls = {
        status: "/Subscription/Status",
        purchaseItem: "/Subscription/PurchaseItem",
        purchasePackage: "/Subscription/PurchasePackage"
    };

    const money = (v) => (window.PoolApi?.formatMoney ? PoolApi.formatMoney(v) : Number(v || 0).toLocaleString("fa-IR"));
    const esc = (t) => (window.PoolApi?.escapeHtml ? PoolApi.escapeHtml(t) : String(t ?? ""));

    function getData(result) {
        return result?.data ?? result?.Data ?? {};
    }

    function showAlert(message, ok) {
        const el = document.getElementById("subscriptionAlert");
        if (!el) return;
        el.textContent = message;
        el.className = "alert sub-toast-alert " + (ok ? "alert-success" : "alert-warning");
        el.classList.remove("d-none");
        el.scrollIntoView({ behavior: "smooth", block: "nearest" });
    }

    function showBotTokenCta(show) {
        const el = document.getElementById("botTokenCta");
        if (!el) return;
        el.classList.toggle("d-none", !show);
    }

    function itemTypeIcon(type) {
        const t = Number(type);
        if (t === 2) return { cls: "type-sms", icon: "bi-chat-left-text" };
        if (t === 3) return { cls: "type-chat", icon: "bi-chat-dots" };
        if (t === 4) return { cls: "type-bot", icon: "bi-robot" };
        return { cls: "type-daily", icon: "bi-calendar-check" };
    }

    function renderCatalogItem(item) {
        const meta = itemTypeIcon(item.itemType);
        const features = [];
        if (item.membershipCredit > 0)
            features.push(`اعتبار ${money(item.membershipCredit)} تومان`);
        if (item.smsQuantity > 0)
            features.push(`${money(item.smsQuantity)} پیامک`);
        if (item.enablesChat || item.itemType === 3)
            features.push("فعال‌سازی چت");
        if (item.enablesBot || item.itemType === 4)
            features.push("فعال‌سازی ربات");

        return `
            <article class="sub-plan-card">
                <div class="sub-plan-icon ${meta.cls}"><i class="bi ${meta.icon}"></i></div>
                <div class="sub-plan-name">${esc(item.name)}</div>
                <div class="sub-plan-type">${esc(item.itemTypeName)}</div>
                ${item.description ? `<p class="sub-plan-desc">${esc(item.description)}</p>` : '<div class="sub-plan-desc"></div>'}
                ${features.length ? `<ul class="sub-plan-features">${features.map(f => `<li><i class="bi bi-check-circle-fill"></i>${esc(f)}</li>`).join("")}</ul>` : ""}
                <div class="sub-plan-price">${money(item.price)} <small>تومان</small></div>
                <button type="button" class="btn btn-primary btn-buy" data-buy-item="${item.id}">
                    <i class="bi bi-cart-plus me-1"></i> خرید
                </button>
            </article>`;
    }

    function renderPackage(pkg) {
        const isPlatinum = /پلاتین|platinum/i.test(pkg.name || "");
        const isBronze = /برنز|bronze/i.test(pkg.name || "");
        const cardClass = isPlatinum ? "featured featured-platinum" : (isBronze ? "featured" : "");
        const badge = isPlatinum
            ? '<span class="sub-plan-badge platinum">پلاتینیوم</span>'
            : (isBronze ? '<span class="sub-plan-badge">پیشنهادی</span>' : "");

        const features = (pkg.items || []).map(i =>
            `<li><i class="bi bi-check-circle-fill"></i>${esc(i.catalogItemName)}${i.quantity > 1 ? ` × ${i.quantity}` : ""}</li>`
        ).join("");

        return `
            <article class="sub-plan-card ${cardClass}">
                ${badge}
                <div class="sub-plan-icon type-combo"><i class="bi bi-gem"></i></div>
                <div class="sub-plan-name">${esc(pkg.name)}</div>
                <div class="sub-plan-type">بسته ترکیبی</div>
                ${pkg.description ? `<p class="sub-plan-desc">${esc(pkg.description)}</p>` : ""}
                <ul class="sub-plan-features">${features}</ul>
                <div class="sub-plan-price">${money(pkg.price)} <small>تومان</small></div>
                <button type="button" class="btn ${isPlatinum ? "btn-dark" : "btn-success"} btn-buy" data-buy-package="${pkg.id}">
                    <i class="bi bi-bag-check me-1"></i> خرید بسته
                </button>
            </article>`;
    }

    function renderEmpty(message) {
        return `<div class="sub-empty col-12"><i class="bi bi-inbox"></i>${esc(message)}</div>`;
    }

    function setText(id, text) {
        const el = document.getElementById(id);
        if (el) el.textContent = text;
    }

    function getSmsBalance(data) {
        return Number(data?.smsBalance ?? data?.SmsBalance ?? 0) || 0;
    }

    function renderSummary(data) {
        const active = !!data.membershipActive;
        const smsBalance = getSmsBalance(data);
        const hasBot = !!(data.hasBot ?? data.HasBot);

        setText("heroCompanyName", data.companyName || "اشتراک باشگاه");
        setText("heroBalance", money(data.membershipBalance) + " تومان");
        setText("heroDailyRate", money(data.dailyDeductionRate) + " تومان");
        setText("statBalance", money(data.membershipBalance));
        setText("statSms", money(smsBalance));
        setText("statChat", data.hasChat ? "فعال" : "غیرفعال");
        setText("statBot", hasBot ? "فعال" : "غیرفعال");
        setText("statStatus", active ? "فعال" : "منقضی");
        showBotTokenCta(hasBot);

        const heroBadge = document.getElementById("heroStatusBadge");
        const heroStatusText = document.getElementById("heroStatusText");
        if (heroBadge) {
            heroBadge.classList.toggle("is-active", active);
            heroBadge.classList.toggle("is-expired", !active);
        }
        if (heroStatusText) heroStatusText.textContent = active ? "عضویت فعال" : "عضویت منقضی";

        const statStatus = document.getElementById("statStatus");
        if (statStatus) statStatus.className = "sub-stat-value " + (active ? "text-success" : "text-danger");

        document.querySelector(".sub-stat-icon.sms")?.closest(".sub-stat")?.classList.toggle("sub-stat-clickable", smsBalance > 0);

        const catalogEl = document.getElementById("catalogItems");
        if (catalogEl) {
            const items = data.catalogItems || [];
            catalogEl.innerHTML = items.length
                ? items.map(renderCatalogItem).join("")
                : renderEmpty("هنوز اشتراک تکی تعریف نشده است");
        }

        const packageEl = document.getElementById("packageItems");
        if (packageEl) {
            const pkgs = data.packages || [];
            packageEl.innerHTML = pkgs.length
                ? pkgs.map(renderPackage).join("")
                : renderEmpty("هنوز بسته ترکیبی تعریف نشده است");
        }

        const dedBody = document.getElementById("deductionTableBody");
        if (dedBody) {
            const rows = data.deductions || [];
            dedBody.innerHTML = rows.length
                ? rows.map(d => `<tr><td>${esc(d.deductionDate)}</td><td>${money(d.amount)}</td><td>${money(d.balanceAfter)}</td></tr>`).join("")
                : `<tr><td colspan="3"><div class="sub-empty py-4"><i class="bi bi-calendar-x"></i>هنوز کسر روزانه‌ای ثبت نشده</div></td></tr>`;
        }

        const smsBody = document.getElementById("smsTableBody");
        if (smsBody) {
            const rows = data.smsLogs || [];
            smsBody.innerHTML = rows.length
                ? rows.map(s => `<tr>
                    <td>${esc(s.sentAt)}</td>
                    <td dir="ltr">${esc(s.recipientMobile || "—")}</td>
                    <td>${esc(s.messageBody || "—")}</td>
                    <td>${s.smsUnits}</td>
                    <td>${esc(s.sentByName || "—")}</td>
                </tr>`).join("")
                : `<tr><td colspan="5"><div class="sub-empty py-4"><i class="bi bi-chat-square"></i>پیامکی ارسال نشده</div></td></tr>`;
        }

        const chatBody = document.getElementById("chatTableBody");
        if (chatBody) {
            const rows = data.chatPurchases || [];
            chatBody.innerHTML = rows.length
                ? rows.map(c => `<tr>
                    <td>${esc(c.purchasedAt)}</td>
                    <td class="fw-semibold">${money(c.amount)}</td>
                    <td>${esc(c.description)}</td>
                    <td><span class="badge bg-light text-dark border">${esc(c.purchaseType)}</span></td>
                </tr>`).join("")
                : `<tr><td colspan="4"><div class="sub-empty py-4"><i class="bi bi-chat-dots"></i>خرید چتی ثبت نشده</div></td></tr>`;
        }

        document.getElementById("pageLoading")?.classList.add("d-none");
        document.getElementById("pageContent")?.classList.remove("d-none");
    }

    function applyPurchaseStatus(status, fullReloadNeeded) {
        if (!status) return;
        const hasBot = !!(status.hasBot ?? status.HasBot);
        if (status.membershipBalance != null) setText("statBalance", money(status.membershipBalance));
        if (status.smsBalance != null) setText("statSms", money(status.smsBalance));
        if (status.hasChat != null) setText("statChat", status.hasChat ? "فعال" : "غیرفعال");
        setText("statBot", hasBot ? "فعال" : "غیرفعال");
        showBotTokenCta(hasBot);
        if (fullReloadNeeded) {
            // منوی سایدبار سرورساید است؛ یک رفرش نرم فقط اگر لازم شد
            // عمداً انجام نمی‌دهیم تا صفحه خراب نشود
        }
    }

    function initTabs() {
        document.querySelector(".sub-stat-icon.sms")?.closest(".sub-stat")?.addEventListener("click", () => {
            window.location.href = "/Sms/Index";
        });

        document.querySelectorAll("[data-plan-tab]").forEach(btn => {
            btn.addEventListener("click", () => {
                document.querySelectorAll("[data-plan-tab]").forEach(b => b.classList.remove("active"));
                btn.classList.add("active");
                const isSingle = btn.dataset.planTab === "single";
                document.getElementById("catalogItems")?.classList.toggle("d-none", !isSingle);
                document.getElementById("packageItems")?.classList.toggle("d-none", isSingle);
            });
        });

        document.querySelectorAll("[data-history-tab]").forEach(btn => {
            btn.addEventListener("click", () => {
                document.querySelectorAll("[data-history-tab]").forEach(b => b.classList.remove("active"));
                btn.classList.add("active");
                const tab = btn.dataset.historyTab;
                document.getElementById("historyDeductions")?.classList.toggle("d-none", tab !== "deductions");
                document.getElementById("historySms")?.classList.toggle("d-none", tab !== "sms");
                document.getElementById("historyChat")?.classList.toggle("d-none", tab !== "chat");
            });
        });
    }

    async function load() {
        const showPage = () => {
            document.getElementById("pageLoading")?.classList.add("d-none");
            document.getElementById("pageContent")?.classList.remove("d-none");
        };
        try {
            if (!window.PoolApi) {
                showPage();
                showAlert("فایل اسکریپت بارگذاری نشد. Ctrl+F5 بزنید.", false);
                return;
            }
            const result = await PoolApi.post(urls.status, {}, { timeoutMs: 20000 });
            if (!PoolApi.isSuccess(result)) {
                showPage();
                showAlert(PoolApi.getMessage(result, "خطا در بارگذاری"), false);
                return;
            }
            renderSummary(getData(result));
        } catch {
            showPage();
            showAlert("خطا در ارتباط با سرور", false);
        }
    }

    document.addEventListener("click", async (e) => {
        const buyBtn = e.target.closest("[data-buy-item], [data-buy-package]");
        if (!buyBtn) return;

        e.preventDefault();
        e.stopPropagation();
        buyBtn.disabled = true;
        const itemId = buyBtn.getAttribute("data-buy-item");
        const packageId = buyBtn.getAttribute("data-buy-package");

        try {
            let result;
            if (itemId) {
                result = await PoolApi.post(urls.purchaseItem, { catalogItemId: parseInt(itemId, 10) }, {
                    loading: "در حال ثبت خرید..."
                });
            } else if (packageId) {
                result = await PoolApi.post(urls.purchasePackage, { packageId: parseInt(packageId, 10) }, {
                    loading: "در حال ثبت خرید..."
                });
            }

            if (!result) {
                showAlert("پاسخی از سرور دریافت نشد", false);
                return;
            }

            const ok = PoolApi.isSuccess(result);
            const msg = PoolApi.getMessage(result, ok ? "خرید با موفقیت انجام شد" : "خطا");
            showAlert(msg, ok);

            if (!ok) return;

            const data = getData(result);
            const status = data.status ?? data.Status ?? {};
            applyPurchaseStatus(status, false);

            // بدون هیچ ریدایرکت/رفرش — فقط وضعیت را دوباره از سرور بخوان
            try { await load(); } catch { /* ignore */ }

            const hasBotNow = !!(status.hasBot ?? status.HasBot);
            if (hasBotNow) {
                showBotTokenCta(true);
                document.getElementById("botTokenCta")?.scrollIntoView({ behavior: "smooth", block: "nearest" });
            }
        } catch (err) {
            // خرید ممکن است ثبت شده باشد — وضعیت را بخوان، صفحه را ترک نکن
            showAlert("ارتباط قطع شد؛ در حال خواندن وضعیت اشتراک...", false);
            try { await load(); } catch { /* ignore */ }
        } finally {
            buyBtn.disabled = false;
        }
    });

    initTabs();
    load();
})();

window.PoolLoader = (function () {
    let depth = 0;
    let el = null;
    let textEl = null;

    function ensure() {
        if (el) return;
        el = document.createElement("div");
        el.id = "poolGlobalLoader";
        el.className = "pool-loader";
        el.setAttribute("aria-hidden", "true");
        el.innerHTML = `
            <div class="pool-loader-card" role="status" aria-live="polite">
                <div class="pool-loader-spinner" aria-hidden="true">
                    <span></span><span></span><span></span>
                </div>
                <div class="pool-loader-text" id="poolGlobalLoaderText">لطفاً صبر کنید...</div>
                <div class="pool-loader-hint">در حال انجام عملیات</div>
            </div>`;
        document.body.appendChild(el);
        textEl = el.querySelector("#poolGlobalLoaderText");
    }

    function show(message) {
        ensure();
        depth++;
        if (message && textEl) textEl.textContent = message;
        else if (textEl && depth === 1) textEl.textContent = "لطفاً صبر کنید...";
        el.classList.add("is-visible");
        el.setAttribute("aria-hidden", "false");
        document.body.classList.add("pool-loading");
    }

    function hide() {
        if (depth > 0) depth--;
        if (depth > 0) return;
        depth = 0;
        if (!el) return;
        el.classList.remove("is-visible");
        el.setAttribute("aria-hidden", "true");
        document.body.classList.remove("pool-loading");
    }

    function wrap(promiseOrFn, message) {
        show(message);
        const p = typeof promiseOrFn === "function" ? promiseOrFn() : promiseOrFn;
        return Promise.resolve(p).finally(hide);
    }

    return { show, hide, wrap };
})();

window.PoolApi = (function () {
    function resolveLoading(options) {
        if (!options || options.loading == null || options.loading === false) return null;
        if (options.loading === true) return "لطفاً صبر کنید...";
        return String(options.loading);
    }

    async function post(url, data, options) {
        const loadingMsg = resolveLoading(options);
        if (loadingMsg) window.PoolLoader?.show(loadingMsg);
        const timeoutMs = (options && options.timeoutMs) || 30000;
        const ctrl = typeof AbortController !== "undefined" ? new AbortController() : null;
        const timer = ctrl ? setTimeout(() => ctrl.abort(), timeoutMs) : null;
        try {
            const res = await fetch(url, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "Accept": "application/json"
                },
                body: JSON.stringify({ type: "success", data: data ?? {} }),
                signal: ctrl ? ctrl.signal : undefined
            });
            const text = await res.text();
            if (!text) {
                return { type: "error", typeInt: 1, message: "پاسخ خالی از سرور دریافت شد." };
            }
            try {
                return JSON.parse(text);
            } catch {
                return {
                    type: "error",
                    typeInt: 1,
                    message: res.ok
                        ? "پاسخ سرور قابل خواندن نبود."
                        : "خطایی در سرور رخ داد. اگر خرید ثبت شده، صفحه را بروزرسانی کنید."
                };
            }
        } catch (err) {
            const aborted = err && (err.name === "AbortError" || /abort/i.test(String(err)));
            return {
                type: "error",
                typeInt: 1,
                message: aborted ? "زمان پاسخ سرور تمام شد. دوباره تلاش کنید." : "خطا در ارتباط با سرور"
            };
        } finally {
            if (timer) clearTimeout(timer);
            if (loadingMsg) window.PoolLoader?.hide();
        }
    }

    async function postForm(url, formData, options) {
        const loadingMsg = resolveLoading(options);
        if (loadingMsg) window.PoolLoader?.show(loadingMsg);
        try {
            const res = await fetch(url, {
                method: "POST",
                headers: {
                    "Accept": "application/json"
                },
                body: formData
            });
            return await res.json();
        } finally {
            if (loadingMsg) window.PoolLoader?.hide();
        }
    }

    function isSuccess(result) {
        if (!result) return false;
        if (result.type === "success" || result.Type === "success") return true;
        const t = result.typeInt ?? result.TypeInt;
        return t === 2 || t === "success";
    }

    function getMessage(result, fallback) {
        const raw = (result && result.message) || fallback || "خطایی رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید.";
        return sanitizeUserMessage(raw);
    }

    function sanitizeUserMessage(message) {
        const msg = String(message || "").trim();
        if (!msg) {
            return "خطایی رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید.";
        }
        const lower = msg.toLowerCase();
        const technical =
            lower.includes("localhost") ||
            lower.includes("127.0.0.1") ||
            lower.includes("connection") ||
            lower.includes("refused") ||
            lower.includes("timeout") ||
            lower.includes("socket") ||
            lower.includes("exception") ||
            lower.includes("stack") ||
            lower.includes("hresult") ||
            lower.includes("sql") ||
            lower.includes("socialbots") ||
            lower.includes("appsettings") ||
            lower.includes("system.") ||
            msg.includes("://") ||
            /at\s+[\w.<>]+/.test(msg);
        // پیام‌های کسب‌وکاری فارسی را سانسور نکن
        const hasPersian = /[\u0600-\u06FF]/.test(msg);
        const looksBusinessFa =
            hasPersian &&
            !lower.includes("exception") &&
            !lower.includes("stack") &&
            !lower.includes("sqlclient") &&
            !lower.includes("hresult");
        if (looksBusinessFa) {
            return msg;
        }

        if (technical) {
            if (lower.includes("socialbots") || lower.includes("ربات")) {
                return "خطایی در ارتباط با ربات رخ داده است. لطفاً با پشتیبانی تماس بگیرید.";
            }
            return "خطایی رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید.";
        }
        return msg;
    }

    function showAlert(el, message) {
        if (!el) return;
        el.textContent = message;
        el.classList.remove("d-none", "alert-success");
        el.classList.add("alert-danger");
    }

    function hideAlert(el) {
        if (!el) return;
        el.classList.add("d-none");
    }

    function statusBadge(isActive) {
        return isActive
            ? '<span class="badge bg-success">فعال</span>'
            : '<span class="badge bg-secondary">غیرفعال</span>';
    }

    function statusRadios(rowId, isActive, interactive = true) {
        const id = String(rowId ?? "");
        const active = isActive !== false;
        const disabled = interactive ? "" : " disabled";
        const checked = active ? " checked" : "";
        return `<label class="pool-status-switch" data-row-id="${escapeHtml(id)}" dir="ltr" title="${active ? "فعال" : "غیرفعال"}">
            <input type="checkbox" class="pool-status-switch-input"${checked}${disabled} aria-label="وضعیت">
            <span class="pool-status-switch-track" aria-hidden="true"></span>
        </label>`;
    }

    function createStatusToggle({ table, getTable, url, buildPayload, onReload }) {
        return async (row, isActive) => {
            const tbl = table || getTable?.();
            if (!tbl) return;

            const result = await post(url, buildPayload(row, isActive));
            if (!isSuccess(result)) {
                tbl.refresh();
                await (window.PoolDialog?.alert({
                    title: "خطا",
                    message: getMessage(result, "تغییر وضعیت ناموفق بود"),
                    variant: "danger"
                }) ?? Promise.resolve());
                return;
            }

            const id = row.id ?? row.Id;
            const items = tbl.getData();
            const item = items.find((r) => (r.id ?? r.Id) === id);
            if (item) {
                item.isActive = isActive;
                item.IsActive = isActive;
            }
            if (onReload) await onReload();
            else tbl.refresh();
        };
    }

    function getRowId(row, idKey = "id") {
        if (!row) return null;
        if (row[idKey] != null) return row[idKey];
        const pascal = idKey.charAt(0).toUpperCase() + idKey.slice(1);
        return row[pascal];
    }

    function setRowActive(table, row, isActive) {
        const id = getRowId(row);
        const items = table.getData();
        const item = items.find((r) => getRowId(r) === id);
        if (item) {
            item.isActive = isActive;
            item.IsActive = isActive;
        }
        table.refresh();
    }

    async function toggleActive(config, row, isActive) {
        const { table, url, buildPayload } = config;
        const result = await post(url, buildPayload(row, isActive));
        if (!isSuccess(result)) {
            table.refresh();
            await PoolDialog.alert({
                title: "خطا",
                message: getMessage(result, "خطا در تغییر وضعیت"),
                variant: "danger"
            });
            return false;
        }
        setRowActive(table, row, isActive);
        return true;
    }

    function formatDate(value) {
        if (!value) return "—";
        const d = parseToDate(value);
        if (!d) return "—";
        try {
            return d.toLocaleDateString("fa-IR", {
                calendar: "persian",
                year: "numeric",
                month: "2-digit",
                day: "2-digit"
            });
        } catch {
            return d.toLocaleDateString("fa-IR");
        }
    }

    function formatDateTime(value) {
        if (!value) return "—";
        const d = parseToDate(value);
        if (!d) return "—";
        try {
            return d.toLocaleString("fa-IR", {
                calendar: "persian",
                year: "numeric",
                month: "2-digit",
                day: "2-digit",
                hour: "2-digit",
                minute: "2-digit",
                second: "2-digit"
            });
        } catch {
            return d.toLocaleString("fa-IR");
        }
    }

    /** الگوریتم استاندارد تبدیل شمسی → میلادی */
    function jalaliToGregorian(jy, jm, jd) {
        jy = parseInt(jy, 10) - 979;
        jm = parseInt(jm, 10) - 1;
        jd = parseInt(jd, 10) - 1;
        let jDayNo = 365 * jy + Math.floor(jy / 33) * 8 + Math.floor(((jy % 33) + 3) / 4);
        for (let i = 0; i < jm; ++i)
            jDayNo += i < 6 ? 31 : 30;
        jDayNo += jd;
        let gDayNo = jDayNo + 79;
        let gy = 1600 + 400 * Math.floor(gDayNo / 146097);
        gDayNo = gDayNo % 146097;
        let leap = true;
        if (gDayNo >= 36525) {
            gDayNo--;
            gy += 100 * Math.floor(gDayNo / 36524);
            gDayNo = gDayNo % 36524;
            if (gDayNo >= 365) gDayNo++;
            else leap = false;
        }
        gy += 4 * Math.floor(gDayNo / 1461);
        gDayNo %= 1461;
        if (gDayNo >= 366) {
            leap = false;
            gDayNo--;
            gy += Math.floor(gDayNo / 365);
            gDayNo = gDayNo % 365;
        }
        const salA = [0, 31, leap ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
        let gm = 0;
        for (; gm < 13 && gDayNo >= salA[gm]; gm++)
            gDayNo -= salA[gm];
        return { gy, gm, gd: gDayNo + 1 };
    }

    /** تبدیل رشته شمسی یا میلادی به Date محلی */
    function parseToDate(value) {
        if (value instanceof Date) return isNaN(value.getTime()) ? null : value;
        if (value == null || value === "") return null;

        const raw = normalizeDigits(String(value)).trim();

        // ISO میلادی استاندارد
        if (/^\d{4}-\d{2}-\d{2}/.test(raw)) {
            const year = parseInt(raw.slice(0, 4), 10);
            if (year >= 1500) {
                const d = new Date(raw);
                if (!isNaN(d.getTime())) return d;
            }
        }

        const m = raw.match(/^(\d{4})[\/\-](\d{1,2})[\/\-](\d{1,2})(?:[ T](\d{1,2}):(\d{1,2})(?::(\d{1,2}))?)?/);
        if (!m) {
            const fallback = new Date(raw);
            return isNaN(fallback.getTime()) ? null : fallback;
        }

        const year = parseInt(m[1], 10);
        const month = parseInt(m[2], 10);
        const day = parseInt(m[3], 10);
        const hour = m[4] != null ? parseInt(m[4], 10) : 12;
        const minute = m[5] != null ? parseInt(m[5], 10) : 0;
        const second = m[6] != null ? parseInt(m[6], 10) : 0;

        if (year < 1500) {
            const g = jalaliToGregorian(year, month, day);
            return new Date(g.gy, g.gm - 1, g.gd, hour, minute, second);
        }

        return new Date(year, month - 1, day, hour, minute, second);
    }

    function toDateTimeLocal(value) {
        const d = parseToDate(value);
        if (!d) return "";
        const pad = (n) => String(n).padStart(2, "0");
        return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
    }

    function fromDateTimeLocal(value) {
        if (!value) return null;
        const d = parseToDate(value);
        return d ? d.toISOString() : null;
    }

    /** مقدار انتخاب‌شده از datepicker شمسی را برای API به ISO تبدیل می‌کند */
    function toApiDateIso(value, endOfDay) {
        const d = parseToDate(value);
        if (!d) return "";
        if (endOfDay) d.setHours(23, 59, 59, 999);
        else d.setHours(0, 0, 0, 0);
        return d.toISOString();
    }

    function escapeHtml(text) {
        if (text == null) return "";
        const div = document.createElement("div");
        div.textContent = String(text);
        return div.innerHTML;
    }

    function actionIconButton(icon, title, className, attrsHtml) {
        const cls = ["btn", "btn-sm", "pool-table-action", className || "btn-outline-secondary"].filter(Boolean).join(" ");
        const safeTitle = escapeHtml(title || "");
        return `<button type="button" class="${cls}" ${attrsHtml || ""} title="${safeTitle}" aria-label="${safeTitle}">
            <i class="bi ${icon}" aria-hidden="true"></i></button>`;
    }

    function editButton(item) {
        const encoded = encodeURIComponent(JSON.stringify(item));
        return actionIconButton("bi-pencil-square", "ویرایش", "btn-outline-primary btn-edit", `data-item="${encoded}"`);
    }

    function parseEditItem(btn) {
        return JSON.parse(decodeURIComponent(btn.getAttribute("data-item")));
    }

    function normalizeDigits(str) {
        const persian = "۰۱۲۳۴۵۶۷۸۹";
        const arabic = "٠١٢٣٤٥٦٧٨٩";
        return String(str).replace(/[۰-۹٠-٩]/g, (ch) => {
            let i = persian.indexOf(ch);
            if (i >= 0) return String(i);
            i = arabic.indexOf(ch);
            return i >= 0 ? String(i) : ch;
        });
    }

    function parseMoney(value) {
        if (value == null || value === "") return 0;
        const digits = normalizeDigits(value).replace(/[^\d]/g, "");
        return parseInt(digits, 10) || 0;
    }

    function formatMoney(value, options) {
        const opts = typeof options === "string" ? { empty: options } : (options || {});
        const empty = opts.empty ?? "—";
        const forInput = !!opts.forInput;

        if (value == null || value === "") {
            return forInput ? "" : empty;
        }

        const n = typeof value === "number" ? value : parseMoney(value);
        if (Number.isNaN(n)) return forInput ? "" : empty;
        if (n === 0 && forInput) return "";
        if (n === 0 && !opts.showZero) return empty;

        return Math.trunc(n).toLocaleString("fa-IR");
    }

    function bindMoneyInput(input) {
        if (!input) return;
        input.addEventListener("input", function () {
            const digits = normalizeDigits(input.value).replace(/[^\d]/g, "");
            if (!digits) {
                input.value = "";
                return;
            }
            const formatted = parseInt(digits, 10).toLocaleString("fa-IR");
            input.value = formatted;
            input.setSelectionRange(formatted.length, formatted.length);
        });
        input.addEventListener("blur", function () {
            const raw = parseMoney(input.value);
            input.value = raw > 0 ? formatMoney(raw, { forInput: true }) : "";
        });
    }

    return {
        post,
        postForm,
        isSuccess,
        getMessage,
        sanitizeUserMessage,
        showAlert,
        hideAlert,
        statusBadge,
        statusRadios,
        createStatusToggle,
        formatDate,
        formatDateTime,
        parseToDate,
        toApiDateIso,
        toDateTimeLocal,
        fromDateTimeLocal,
        escapeHtml,
        editButton,
        actionIconButton,
        parseEditItem,
        normalizeDigits,
        parseMoney,
        formatMoney,
        bindMoneyInput
    };
})();

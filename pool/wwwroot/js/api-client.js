window.PoolApi = (function () {
    async function post(url, data) {
        const res = await fetch(url, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "Accept": "application/json"
            },
            body: JSON.stringify({ type: "success", data: data ?? {} })
        });
        return await res.json();
    }

    async function postForm(url, formData) {
        const res = await fetch(url, {
            method: "POST",
            headers: {
                "Accept": "application/json"
            },
            body: formData
        });
        return await res.json();
    }

    function isSuccess(result) {
        return result && result.type === "success";
    }

    function getMessage(result, fallback) {
        return (result && result.message) || fallback || "خطای نامشخص";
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
        const d = new Date(value);
        if (isNaN(d.getTime())) return "—";
        return d.toLocaleDateString("fa-IR");
    }

    function toDateTimeLocal(value) {
        if (!value) return "";
        const d = new Date(value);
        if (isNaN(d.getTime())) return "";
        const pad = (n) => String(n).padStart(2, "0");
        return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
    }

    function fromDateTimeLocal(value) {
        if (!value) return null;
        return new Date(value).toISOString();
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
        showAlert,
        hideAlert,
        statusBadge,
        statusRadios,
        createStatusToggle,
        formatDate,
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

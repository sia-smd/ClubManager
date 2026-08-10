window.PoolTable = (function () {
    const defaultPageSize = 15;

    function resolveEl(container) {
        if (!container) return null;
        if (typeof container === "string") return document.querySelector(container);
        if (container instanceof Element) return container;
        return null;
    }

    function getCellValue(row, key) {
        if (!key) return "";
        let v = row;
        for (const part of key.split(".")) {
            if (v == null) return "";
            v = v[part];
        }
        return v;
    }

    function dash(text) {
        return text != null && text !== "" ? PoolApi.escapeHtml(text) : "—";
    }

    function fmtNum(n) {
        return PoolApi.formatMoney(n);
    }

    function getRowId(row, idKey) {
        const key = idKey || "id";
        const pascal = key.charAt(0).toUpperCase() + key.slice(1);
        return row[key] ?? row[pascal] ?? row.id ?? row.Id;
    }

    function renderCell(col, row, ctx, tableOptions) {
        if (col.render) return col.render(row, ctx);

        switch (col.type) {
            case "index":
                if (col.badge) {
                    return `<span class="income-row-badge">${ctx.globalIndex}</span>`;
                }
                return String(ctx.globalIndex);
            case "status": {
                const rowId = getRowId(row, tableOptions.idKey);
                const active = getCellValue(row, col.key) !== false;
                return PoolApi.statusRadios(rowId, active, !!tableOptions.onStatusChange);
            }
            case "money":
                return fmtNum(getCellValue(row, col.key));
            case "date":
                return PoolApi.formatDate(getCellValue(row, col.key));
            case "edit":
                return PoolApi.editButton(row);
            case "text":
            default:
                return dash(getCellValue(row, col.key));
        }
    }

    function buildHeader(columns) {
        return columns.map((col) => {
            const cls = [col.className, col.align ? `text-${col.align}` : ""].filter(Boolean).join(" ");
            const style = col.width ? ` style="width:${col.width}"` : "";
            return `<th class="${cls}"${style}>${col.title || ""}</th>`;
        }).join("");
    }

    function createTable(options) {
        const el = resolveEl(options.container);
        if (!el) return null;

        let data = options.data || [];
        let page = 1;
        let pageSize = options.pageSize ?? defaultPageSize;
        let state = "idle";
        let errorMessage = "";
        let loadingText = options.loadingText || "در حال بارگذاری...";
        const emptyText = options.emptyText || "رکوردی یافت نشد";
        const columns = options.columns || [];
        const tableClass = options.tableClass || "table table-hover admin-table mb-0 pool-table";
        const wrapClass = options.wrapClass || "";
        const showPager = options.paging !== false;
        const onEdit = options.onEdit;
        const onStatusChange = options.onStatusChange;
        const idKey = options.idKey || "id";
        let statusBusy = false;

        const tableOptions = { onStatusChange, idKey };

        const root = document.createElement("div");
        root.className = `pool-table-root ${wrapClass}`.trim();
        root.innerHTML = `
            <div class="pool-table-wrap">
                <table class="${tableClass}">
                    <thead><tr>${buildHeader(columns)}</tr></thead>
                    <tbody></tbody>
                </table>
            </div>
            <div class="pool-table-pager d-none"></div>`;
        el.innerHTML = "";
        el.appendChild(root);

        const tbody = root.querySelector("tbody");
        const pager = root.querySelector(".pool-table-pager");

        if (onEdit) {
            root.addEventListener("click", (e) => {
                const btn = e.target.closest(".btn-edit");
                if (!btn || !root.contains(btn)) return;
                try {
                    onEdit(PoolApi.parseEditItem(btn), e);
                } catch {
                    /* ignore malformed payload */
                }
            });
        }

        if (onStatusChange) {
            root.addEventListener("change", async (e) => {
                const input = e.target.closest(".pool-status-switch-input");
                if (!input || !root.contains(input) || statusBusy) return;

                const wrap = input.closest(".pool-status-switch");
                const rowId = parseInt(wrap?.dataset.rowId, 10);
                if (!rowId) return;

                const row = data.find((r) => Number(getRowId(r, idKey)) === rowId);
                if (!row) return;

                const isActive = input.checked;
                const wasActive = getCellValue(row, "isActive") !== false;
                if (wasActive === isActive) return;

                statusBusy = true;
                try {
                    await onStatusChange(row, isActive);
                } catch {
                    renderBody();
                } finally {
                    statusBusy = false;
                }
            });
        }

        function totalPages() {
            return Math.max(1, Math.ceil(data.length / pageSize));
        }

        function bindPagerEvents() {
            pager.querySelector(".pool-table-page-prev")?.addEventListener("click", () => {
                if (page > 1) {
                    page--;
                    renderBody();
                }
            });
            pager.querySelector(".pool-table-page-next")?.addEventListener("click", () => {
                if (page < totalPages()) {
                    page++;
                    renderBody();
                }
            });
        }

        function renderPager() {
            if (!showPager || state === "loading" || state === "error") {
                pager.classList.add("d-none");
                return;
            }

            const total = data.length;
            if (total <= pageSize) {
                pager.classList.add("d-none");
                return;
            }

            pager.classList.remove("d-none");
            const tp = totalPages();
            const start = (page - 1) * pageSize + 1;
            const end = Math.min(page * pageSize, total);

            pager.innerHTML = `
                <div class="pool-table-pager-inner">
                    <span class="pool-table-pager-info">نمایش ${fmtNum(start)} تا ${fmtNum(end)} از ${fmtNum(total)}</span>
                    <div class="pool-table-pager-btns">
                        <button type="button" class="btn btn-sm btn-outline-secondary pool-table-page-prev" ${page <= 1 ? "disabled" : ""}>
                            <i class="bi bi-chevron-right"></i> قبلی
                        </button>
                        <span class="pool-table-page-num">صفحه ${fmtNum(page)} از ${fmtNum(tp)}</span>
                        <button type="button" class="btn btn-sm btn-outline-secondary pool-table-page-next" ${page >= tp ? "disabled" : ""}>
                            بعدی <i class="bi bi-chevron-left"></i>
                        </button>
                    </div>
                </div>`;
            bindPagerEvents();
        }

        function renderBody() {
            const colCount = columns.length || 1;

            if (state === "loading") {
                tbody.innerHTML = `<tr><td colspan="${colCount}" class="text-center text-muted py-4">${loadingText}</td></tr>`;
                pager.classList.add("d-none");
                return;
            }

            if (state === "error") {
                tbody.innerHTML = `<tr><td colspan="${colCount}" class="text-center text-danger py-4">${PoolApi.escapeHtml(errorMessage)}</td></tr>`;
                pager.classList.add("d-none");
                return;
            }

            if (!data.length) {
                tbody.innerHTML = `<tr><td colspan="${colCount}" class="text-center text-muted py-4">${emptyText}</td></tr>`;
                pager.classList.add("d-none");
                return;
            }

            const tp = totalPages();
            if (page > tp) page = tp;

            const startIdx = (page - 1) * pageSize;
            const pageRows = data.slice(startIdx, startIdx + pageSize);

            tbody.innerHTML = pageRows.map((row, i) => {
                const globalIndex = startIdx + i + 1;
                const ctx = { index: i, globalIndex, page, pageSize, data };
                let rowCls = "";
                let rowStyle = "";

                if (options.rowClass) {
                    rowCls = options.rowClass(row, ctx) || "";
                }
                if (options.rowAttrs) {
                    const attrs = options.rowAttrs(row, ctx);
                    if (attrs?.class) rowCls = `${rowCls} ${attrs.class}`.trim();
                    if (attrs?.style) rowStyle = ` style="${attrs.style}"`;
                }

                const cells = columns.map((col) => {
                    const cellCls = [
                        col.cellClass,
                        col.align ? `text-${col.align}` : "",
                        col.type === "edit" ? "pool-td-actions" : "",
                        col.type === "index" ? "pool-td-index" : "",
                        col.type === "status" ? "pool-td-status" : ""
                    ].filter(Boolean).join(" ");
                    const label = col.mobileLabel ?? col.title ?? "";
                    const labelAttr = label
                        ? ` data-label="${PoolApi.escapeHtml(label)}"`
                        : "";
                    return `<td class="${cellCls}"${labelAttr}>${renderCell(col, row, ctx, tableOptions)}</td>`;
                }).join("");

                return `<tr class="${rowCls.trim()}"${rowStyle}>${cells}</tr>`;
            }).join("");

            renderPager();
        }

        renderBody();

        return {
            setData(newData) {
                data = newData || [];
                page = 1;
                state = "idle";
                renderBody();
            },
            setLoading(msg) {
                state = "loading";
                if (msg) loadingText = msg;
                renderBody();
            },
            setError(msg) {
                state = "error";
                errorMessage = msg || "خطا";
                renderBody();
            },
            refresh() {
                renderBody();
            },
            getData() {
                return data;
            },
            destroy() {
                el.innerHTML = "";
            }
        };
    }

    const col = {
        index: (title = "#", opts = {}) => ({ type: "index", title, width: opts.width || "50px", badge: !!opts.badge }),
        text: (key, title, opts = {}) => ({ type: "text", key, title, ...opts }),
        status: (key, title = "وضعیت", opts = {}) => ({
            type: "status",
            key,
            title,
            className: opts.className || "text-center",
            align: opts.align || "center",
            width: opts.width || "150px"
        }),
        money: (key, title, opts = {}) => ({ type: "money", key, title, cellClass: opts.cellClass || "" }),
        date: (key, title) => ({ type: "date", key, title }),
        edit: (title = "") => ({ type: "edit", title, className: "text-center", align: "center", width: "56px" })
    };

    return { createTable, col };
})();

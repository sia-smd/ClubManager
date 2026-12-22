window.PoolDialog = (function () {
    const modalEl = document.getElementById("poolDialogModal");
    const titleEl = document.getElementById("poolDialogTitle");
    const messageEl = document.getElementById("poolDialogMessage");
    const iconEl = document.getElementById("poolDialogIcon");
    const footerEl = document.getElementById("poolDialogFooter");

    let modal = null;
    let pendingResolve = null;
    let pendingMode = null;

    function escapeHtml(text) {
        if (text == null) return "";
        const div = document.createElement("div");
        div.textContent = String(text);
        return div.innerHTML;
    }

    function getModal() {
        if (!modalEl) return null;
        if (!modal) modal = bootstrap.Modal.getOrCreateInstance(modalEl);
        return modal;
    }

    function normalizeOptions(options, defaults) {
        if (typeof options === "string") {
            return { ...defaults, message: options };
        }
        return { ...defaults, ...options };
    }

    function setIcon(variant) {
        if (!iconEl) return;
        const map = {
            danger: { cls: "text-danger", icon: "bi-exclamation-triangle-fill" },
            warning: { cls: "text-warning", icon: "bi-exclamation-circle-fill" },
            success: { cls: "text-success", icon: "bi-check-circle-fill" },
            info: { cls: "text-primary", icon: "bi-info-circle-fill" }
        };
        const cfg = map[variant] || map.info;
        iconEl.className = `pool-dialog-icon ${cfg.cls}`;
        iconEl.innerHTML = `<i class="bi ${cfg.icon}"></i>`;
    }

    function finish(result) {
        if (!pendingResolve) return;
        const resolve = pendingResolve;
        pendingResolve = null;
        pendingMode = null;
        resolve(result);
    }

    if (modalEl) {
        modalEl.addEventListener("hidden.bs.modal", () => {
            if (pendingMode === "confirm") finish(false);
            else if (pendingMode === "alert") finish();
        });
    }

    function confirm(options) {
        return new Promise((resolve) => {
            const m = getModal();
            if (!m || !titleEl || !messageEl || !footerEl) {
                resolve(false);
                return;
            }

            const opts = normalizeOptions(options, {
                title: "تأیید",
                message: "",
                confirmText: "تأیید",
                cancelText: "انصراف",
                variant: "danger"
            });

            pendingResolve = resolve;
            pendingMode = "confirm";

            titleEl.textContent = opts.title;
            messageEl.textContent = opts.message;
            setIcon(opts.variant);

            footerEl.innerHTML = `
                <button type="button" class="btn btn-outline-secondary" data-pool-dialog-action="cancel">${escapeHtml(opts.cancelText)}</button>
                <button type="button" class="btn btn-${opts.variant}" data-pool-dialog-action="confirm">${escapeHtml(opts.confirmText)}</button>`;

            footerEl.querySelector('[data-pool-dialog-action="cancel"]')?.addEventListener("click", () => {
                finish(false);
                m.hide();
            });
            footerEl.querySelector('[data-pool-dialog-action="confirm"]')?.addEventListener("click", () => {
                finish(true);
                m.hide();
            });

            m.show();
        });
    }

    function alert(options) {
        return new Promise((resolve) => {
            const m = getModal();
            if (!m || !titleEl || !messageEl || !footerEl) {
                resolve();
                return;
            }

            const opts = normalizeOptions(options, {
                title: "پیام",
                message: "",
                okText: "متوجه شدم",
                variant: "info"
            });

            pendingResolve = resolve;
            pendingMode = "alert";

            titleEl.textContent = opts.title;
            messageEl.textContent = opts.message;
            setIcon(opts.variant);

            footerEl.innerHTML = `
                <button type="button" class="btn btn-primary" data-pool-dialog-action="ok">${escapeHtml(opts.okText)}</button>`;

            footerEl.querySelector('[data-pool-dialog-action="ok"]')?.addEventListener("click", () => {
                finish();
                m.hide();
            });

            m.show();
        });
    }

    return { confirm, alert };
})();

window.PoolFileUpload = (function () {
    "use strict";

    const enhanced = new WeakSet();

    function formatSize(bytes) {
        if (!bytes && bytes !== 0) return "";
        if (bytes < 1024) return `${bytes} بایت`;
        if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} کیلوبایت`;
        return `${(bytes / (1024 * 1024)).toFixed(1)} مگابایت`;
    }

    function clearPreview(ui) {
        const preview = ui.querySelector(".pool-file-preview");
        const meta = ui.querySelector(".pool-file-meta");
        const empty = ui.querySelector(".pool-file-empty");
        const img = ui.querySelector(".pool-file-preview-img");
        if (img?.dataset.objectUrl) {
            URL.revokeObjectURL(img.dataset.objectUrl);
            delete img.dataset.objectUrl;
        }
        if (img) img.removeAttribute("src");
        preview?.classList.add("d-none");
        meta?.classList.add("d-none");
        empty?.classList.remove("d-none");
        ui.classList.remove("has-file");
    }

    function showFile(ui, file) {
        const preview = ui.querySelector(".pool-file-preview");
        const meta = ui.querySelector(".pool-file-meta");
        const empty = ui.querySelector(".pool-file-empty");
        const img = ui.querySelector(".pool-file-preview-img");
        const nameEl = ui.querySelector(".pool-file-name");
        const sizeEl = ui.querySelector(".pool-file-size");

        empty?.classList.add("d-none");
        meta?.classList.remove("d-none");
        if (nameEl) nameEl.textContent = file.name;
        if (sizeEl) sizeEl.textContent = formatSize(file.size);

        if (file.type.startsWith("image/") && img) {
            if (img.dataset.objectUrl) URL.revokeObjectURL(img.dataset.objectUrl);
            const url = URL.createObjectURL(file);
            img.dataset.objectUrl = url;
            img.src = url;
            preview?.classList.remove("d-none");
        } else {
            preview?.classList.add("d-none");
        }

        ui.classList.add("has-file");
    }

    function enhance(input) {
        if (!input || input.type !== "file" || enhanced.has(input)) return;
        if (input.closest(".pool-file-upload")) {
            enhanced.add(input);
            return;
        }

        enhanced.add(input);

        const title = input.dataset.poolFileTitle || "انتخاب فایل";
        const hint = input.dataset.poolFileHint || "برای انتخاب اینجا بزنید";
        const requiredMark = input.required ? ' <span class="text-danger">*</span>' : "";

        const wrap = document.createElement("div");
        wrap.className = "pool-file-upload";
        if (input.classList.contains("is-invalid")) wrap.classList.add("is-invalid");

        wrap.innerHTML = `
            <div class="pool-file-dropzone" tabindex="0" role="button" aria-label="${title}">
                <input type="file" class="pool-file-native" />
                <div class="pool-file-empty">
                    <div class="pool-file-icon"><i class="bi bi-cloud-arrow-up" aria-hidden="true"></i></div>
                    <div class="pool-file-title">${title}${requiredMark}</div>
                    <div class="pool-file-hint">${hint}</div>
                </div>
                <div class="pool-file-preview d-none">
                    <img class="pool-file-preview-img" alt="پیش‌نمایش فایل" />
                </div>
                <div class="pool-file-meta d-none">
                    <div class="pool-file-meta-text">
                        <div class="pool-file-name"></div>
                        <div class="pool-file-size"></div>
                    </div>
                    <button type="button" class="btn btn-sm btn-outline-danger pool-file-clear" title="حذف فایل">
                        <i class="bi bi-trash" aria-hidden="true"></i>
                        حذف
                    </button>
                </div>
            </div>`;

        const native = wrap.querySelector(".pool-file-native");
        native.accept = input.accept || "";
        native.multiple = input.multiple;
        native.required = input.required;
        if (input.id) native.id = input.id;
        if (input.name) native.name = input.name;
        Array.from(input.attributes).forEach((attr) => {
            if (attr.name.startsWith("data-")) native.setAttribute(attr.name, attr.value);
        });

        const label = input.id
            ? document.querySelector(`label[for="${CSS.escape(input.id)}"]`)
            : null;

        input.replaceWith(wrap);
        if (label) label.classList.add("d-none");

        const dropzone = wrap.querySelector(".pool-file-dropzone");
        const clearBtn = wrap.querySelector(".pool-file-clear");

        function openPicker() {
            native.click();
        }

        dropzone.addEventListener("click", (e) => {
            if (e.target.closest(".pool-file-clear")) return;
            openPicker();
        });

        dropzone.addEventListener("keydown", (e) => {
            if (e.key === "Enter" || e.key === " ") {
                e.preventDefault();
                openPicker();
            }
        });

        ["dragenter", "dragover"].forEach((evt) => {
            dropzone.addEventListener(evt, (e) => {
                e.preventDefault();
                e.stopPropagation();
                wrap.classList.add("is-dragging");
            });
        });

        ["dragleave", "drop"].forEach((evt) => {
            dropzone.addEventListener(evt, (e) => {
                e.preventDefault();
                e.stopPropagation();
                wrap.classList.remove("is-dragging");
            });
        });

        dropzone.addEventListener("drop", (e) => {
            const files = e.dataTransfer?.files;
            if (!files?.length) return;
            const dt = new DataTransfer();
            if (native.multiple) {
                Array.from(files).forEach((f) => dt.items.add(f));
            } else {
                dt.items.add(files[0]);
            }
            native.files = dt.files;
            native.dispatchEvent(new Event("change", { bubbles: true }));
        });

        native.addEventListener("change", () => {
            const file = native.files?.[0];
            if (file) showFile(wrap, file);
            else clearPreview(wrap);
        });

        clearBtn.addEventListener("click", (e) => {
            e.preventDefault();
            e.stopPropagation();
            native.value = "";
            clearPreview(wrap);
            native.dispatchEvent(new Event("change", { bubbles: true }));
        });

        // Keep API compatible: code that queries #id still gets the real input
        Object.defineProperty(wrap, "files", {
            get() { return native.files; }
        });
    }

    function enhanceAll(root) {
        const scope = root || document;
        scope.querySelectorAll('input[type="file"]').forEach(enhance);
    }

    function reset(inputOrId) {
        const el = typeof inputOrId === "string"
            ? document.getElementById(inputOrId)
            : inputOrId;
        if (!el) return;
        const native = el.classList?.contains("pool-file-native")
            ? el
            : el.closest?.(".pool-file-upload")?.querySelector(".pool-file-native") || el;
        const ui = native.closest(".pool-file-upload");
        native.value = "";
        if (ui) clearPreview(ui);
    }

    function getInput(id) {
        return document.getElementById(id);
    }

    document.addEventListener("DOMContentLoaded", () => enhanceAll(document));

    return { enhance, enhanceAll, reset, getInput };
})();

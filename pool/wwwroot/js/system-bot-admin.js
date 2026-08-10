(function () {
  const form = document.getElementById("sysbotForm");
  if (!form) return;

  const urls = {
    list: "/SystemBot/List",
    save: "/SystemBot/Save",
    setEnabled: "/SystemBot/SetEnabled",
  };

  const els = {
    alert: document.getElementById("sysbotAlert"),
    list: document.getElementById("sysbotList"),
    id: document.getElementById("sysbotId"),
    enabled: document.getElementById("sysbotEnabled"),
    platform: document.getElementById("sysbotPlatform"),
    name: document.getElementById("sysbotName"),
    username: document.getElementById("sysbotUsername"),
    token: document.getElementById("sysbotToken"),
    tokenHint: document.getElementById("sysbotTokenHint"),
    save: document.getElementById("sysbotSave"),
    cancelEdit: document.getElementById("sysbotCancelEdit"),
    formTitle: document.getElementById("sysbotFormTitle"),
  };

  let items = [];

  function showAlert(message, ok) {
    if (!els.alert) return;
    els.alert.textContent = message;
    els.alert.className = "alert mb-3 " + (ok ? "alert-success" : "alert-warning");
    els.alert.classList.remove("d-none");
  }

  function esc(t) {
    return window.PoolApi?.escapeHtml ? PoolApi.escapeHtml(t) : String(t ?? "");
  }

  function platformLabel(p) {
    return Number(p) === 1 ? "تلگرام" : "بله";
  }

  function resetForm() {
    if (els.id) els.id.value = "";
    if (els.enabled) els.enabled.checked = true;
    if (els.platform) els.platform.value = "2";
    if (els.name) els.name.value = "ربات سامانه";
    if (els.username) els.username.value = "";
    if (els.token) {
      els.token.value = "";
      els.token.placeholder = "مثلاً 399765541:GXa85_...";
    }
    if (els.tokenHint) {
      els.tokenHint.textContent = "توکن کامل شامل عدد قبل از دو نقطه را وارد کنید.";
    }
    if (els.formTitle) els.formTitle.textContent = "افزودن توکن جدید";
    els.cancelEdit?.classList.add("d-none");
  }

  function fillEdit(item) {
    if (!item) return;
    if (els.id) els.id.value = String(item.id || "");
    if (els.enabled) els.enabled.checked = !!item.isEnabled;
    if (els.platform) els.platform.value = String(item.platform || 2);
    if (els.name) els.name.value = item.name || "ربات سامانه";
    if (els.username) els.username.value = item.username || "";
    if (els.token) {
      els.token.value = "";
      els.token.placeholder = item.hasToken ? "برای تغییر، توکن جدید وارد کنید" : "توکن کامل را وارد کنید";
    }
    if (els.tokenHint) {
      els.tokenHint.textContent = item.hasToken
        ? `توکن فعلی: ${item.tokenMasked || "****"} — اگر خالی بگذارید همان می‌ماند.`
        : "توکن کامل شامل عدد قبل از دو نقطه را وارد کنید.";
    }
    if (els.formTitle) els.formTitle.textContent = "ویرایش توکن";
    els.cancelEdit?.classList.remove("d-none");
    form.scrollIntoView({ behavior: "smooth", block: "start" });
  }

  function renderList() {
    if (!els.list) return;
    if (!items.length) {
      els.list.innerHTML = `<div class="text-muted small py-2">هنوز توکنی ثبت نشده. از فرم پایین یکی اضافه کنید.</div>`;
      return;
    }

    els.list.innerHTML = items.map((b) => {
      const uname = b.username ? `@${esc(String(b.username).replace(/^@/, ""))}` : "—";
      const enabled = !!b.isEnabled && !!b.hasToken;
      return `<article class="sysbot-item border rounded p-3 mb-2 ${enabled ? "" : "opacity-75"}" data-id="${b.id}">
        <div class="d-flex flex-wrap justify-content-between gap-2 align-items-start">
          <div>
            <div class="fw-semibold">${esc(b.name || "ربات سامانه")}</div>
            <div class="small text-muted">${platformLabel(b.platform)} · ${uname} · ${esc(b.tokenMasked || "بدون توکن")}</div>
          </div>
          <div class="d-flex flex-wrap align-items-center gap-2">
            <div class="form-check form-switch mb-0">
              <input class="form-check-input sysbot-toggle" type="checkbox" role="switch"
                     data-id="${b.id}" ${enabled ? "checked" : ""} ${b.id ? "" : "disabled"}
                     title="نمایش به باشگاه‌ها" />
              <label class="form-check-label small">${enabled ? "فعال" : "غیرفعال"}</label>
            </div>
            <button type="button" class="btn btn-sm btn-outline-primary sysbot-edit" data-id="${b.id}" ${b.id ? "" : "disabled"}>
              ویرایش
            </button>
          </div>
        </div>
      </article>`;
    }).join("");
  }

  async function load() {
    try {
      const result = await PoolApi.post(urls.list, {});
      if (!PoolApi.isSuccess(result)) {
        showAlert(PoolApi.getMessage(result, "خطا در دریافت لیست"), false);
        return;
      }
      items = result.data ?? result.Data ?? [];
      renderList();
    } catch {
      showAlert("خطا در ارتباط با سرور", false);
    }
  }

  els.list?.addEventListener("click", (e) => {
    const editBtn = e.target.closest(".sysbot-edit");
    if (!editBtn) return;
    const id = parseInt(editBtn.dataset.id || "0", 10);
    const item = items.find((x) => Number(x.id) === id);
    fillEdit(item);
  });

  els.list?.addEventListener("change", async (e) => {
    const toggle = e.target.closest(".sysbot-toggle");
    if (!toggle) return;
    const id = parseInt(toggle.dataset.id || "0", 10);
    if (!id) return;
    const want = !!toggle.checked;
    toggle.disabled = true;
    try {
      const result = await PoolApi.post(urls.setEnabled, {
        id,
        isEnabled: want
      }, { loading: want ? "فعال‌سازی..." : "غیرفعال‌سازی..." });
      const ok = PoolApi.isSuccess(result);
      showAlert(PoolApi.getMessage(result, ok ? "وضعیت به‌روز شد" : "خطا"), ok);
      if (ok) {
        const updated = result.data ?? result.Data;
        const idx = items.findIndex((x) => Number(x.id) === id);
        if (idx >= 0 && updated) items[idx] = updated;
        else await load();
        renderList();
      } else {
        toggle.checked = !want;
      }
    } catch {
      toggle.checked = !want;
      showAlert("خطا در ارتباط با سرور", false);
    } finally {
      toggle.disabled = false;
    }
  });

  els.cancelEdit?.addEventListener("click", resetForm);

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    els.save.disabled = true;
    try {
      const idVal = parseInt(els.id?.value || "0", 10);
      const result = await PoolApi.post(urls.save, {
        id: idVal > 0 ? idVal : null,
        isEnabled: !!els.enabled.checked,
        platform: parseInt(els.platform.value || "2", 10),
        name: (els.name.value || "").trim(),
        username: (els.username.value || "").trim() || null,
        token: (els.token.value || "").trim() || null,
      }, { loading: "در حال ذخیره..." });

      const ok = PoolApi.isSuccess(result);
      showAlert(PoolApi.getMessage(result, ok ? "ذخیره شد" : "خطا"), ok);
      if (ok) {
        resetForm();
        await load();
      }
    } finally {
      els.save.disabled = false;
    }
  });

  load();
})();

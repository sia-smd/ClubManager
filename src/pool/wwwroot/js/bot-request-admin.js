(function () {
  const page = document.querySelector(".botreq-page");
  if (!page) return;

  const urls = {
    list: "/BotRequest/List",
    fulfill: "/BotRequest/Fulfill",
    reject: "/BotRequest/Reject",
  };

  const els = {
    alert: document.getElementById("botreqAlert"),
    list: document.getElementById("botreqList"),
    pendingOnly: document.getElementById("botreqPendingOnly"),
    refresh: document.getElementById("botreqRefresh"),
    modalEl: document.getElementById("botreqFulfillModal"),
    companyId: document.getElementById("fulfillCompanyId"),
    companyLabel: document.getElementById("fulfillCompanyLabel"),
    platform: document.getElementById("fulfillPlatform"),
    name: document.getElementById("fulfillName"),
    username: document.getElementById("fulfillUsername"),
    token: document.getElementById("fulfillToken"),
    note: document.getElementById("fulfillNote"),
    save: document.getElementById("btnFulfillSave"),
  };

  const modal = els.modalEl ? bootstrap.Modal.getOrCreateInstance(els.modalEl) : null;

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

  function render(items) {
    const list = Array.isArray(items) ? items : [];
    if (!list.length) {
      els.list.innerHTML = `<div class="admin-card p-4 text-muted text-center">درخواستی یافت نشد.</div>`;
      return;
    }

    els.list.innerHTML = list.map((r) => {
      const pending = Number(r.status) === 2;
      return `<article class="botreq-card">
        <div class="d-flex flex-wrap justify-content-between gap-2 mb-2">
          <div>
            <div class="fw-semibold">${esc(r.companyName || ("باشگاه #" + r.companyId))}</div>
            <div class="small text-muted">${platformLabel(r.platform)} · ${esc(r.statusName)}</div>
          </div>
          <span class="badge ${pending ? "bg-warning text-dark" : Number(r.status) === 1 ? "bg-success" : "bg-secondary"}">${esc(r.statusName)}</span>
        </div>
        <div class="small mb-2">${esc(r.requestNote || "بدون توضیح")}</div>
        <div class="small text-muted mb-2">درخواست: ${esc(r.requestedAt ? PoolApi.formatDateTime?.(r.requestedAt) || r.requestedAt : "—")}</div>
        ${r.adminNote ? `<div class="small text-warning mb-2">یادداشت: ${esc(r.adminNote)}</div>` : ""}
        ${pending ? `<div class="botreq-actions">
          <button type="button" class="btn btn-sm btn-primary btn-fulfill" data-id="${r.companyId}" data-name="${esc(r.companyName || "")}" data-platform="${r.platform}">فعال‌سازی با توکن</button>
          <button type="button" class="btn btn-sm btn-outline-danger btn-reject" data-id="${r.companyId}">رد درخواست</button>
        </div>` : ""}
      </article>`;
    }).join("");

    els.list.querySelectorAll(".btn-fulfill").forEach((btn) => {
      btn.addEventListener("click", () => {
        els.companyId.value = btn.dataset.id;
        els.companyLabel.textContent = btn.dataset.name || ("باشگاه #" + btn.dataset.id);
        els.platform.value = btn.dataset.platform || "2";
        els.name.value = "";
        els.username.value = "";
        els.token.value = "";
        els.note.value = "";
        modal?.show();
      });
    });

    els.list.querySelectorAll(".btn-reject").forEach((btn) => {
      btn.addEventListener("click", async () => {
        const note = window.prompt("دلیل رد (اختیاری):", "") ?? "";
        const result = await PoolApi.post(urls.reject, {
          companyId: parseInt(btn.dataset.id, 10),
          adminNote: note.trim() || null,
        }, { loading: "در حال رد..." });
        const ok = PoolApi.isSuccess(result);
        showAlert(PoolApi.getMessage(result, ok ? "رد شد" : "خطا"), ok);
        if (ok) load();
      });
    });
  }

  async function load() {
    els.list.innerHTML = `<div class="text-muted small">در حال بارگذاری...</div>`;
    try {
      const result = await PoolApi.post(urls.list, {
        pendingOnly: !!els.pendingOnly?.checked,
      });
      if (!PoolApi.isSuccess(result)) {
        showAlert(PoolApi.getMessage(result, "خطا"), false);
        els.list.innerHTML = "";
        return;
      }
      render(result.data ?? result.Data ?? []);
    } catch {
      showAlert("خطا در ارتباط با سرور", false);
    }
  }

  els.save?.addEventListener("click", async () => {
    els.save.disabled = true;
    try {
      const result = await PoolApi.post(urls.fulfill, {
        companyId: parseInt(els.companyId.value, 10),
        name: (els.name.value || "").trim(),
        platform: parseInt(els.platform.value || "2", 10),
        token: (els.token.value || "").trim(),
        username: (els.username.value || "").trim() || null,
        adminNote: (els.note.value || "").trim() || null,
      }, { loading: "در حال فعال‌سازی..." });
      const ok = PoolApi.isSuccess(result);
      showAlert(PoolApi.getMessage(result, ok ? "فعال شد" : "خطا"), ok);
      if (ok) {
        modal?.hide();
        load();
      }
    } finally {
      els.save.disabled = false;
    }
  });

  els.refresh?.addEventListener("click", load);
  els.pendingOnly?.addEventListener("change", load);
  load();
})();

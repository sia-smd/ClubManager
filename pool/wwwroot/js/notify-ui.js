(function (global) {
  function esc(s) {
    return global.PoolApi?.escapeHtml
      ? PoolApi.escapeHtml(s)
      : String(s ?? "")
          .replace(/&/g, "&amp;")
          .replace(/</g, "&lt;")
          .replace(/>/g, "&gt;")
          .replace(/"/g, "&quot;");
  }

  function platformMeta(platform) {
    const p = Number(platform || 0);
    if (p === 1) {
      return { key: "telegram", label: "تلگرام", icon: "bi-telegram", cardClass: "telegram" };
    }
    if (p === 2) {
      return { key: "bale", label: "بله", icon: "bi-chat-left-dots", cardClass: "bale" };
    }
    return { key: "bot", label: "ربات", icon: "bi-robot", cardClass: "bot" };
  }

  function botTitle(bot) {
    const meta = platformMeta(bot.platform);
    const name = String(bot.name || "").trim();
    const broken = !name || /^[?\s]+$/.test(name);
    const uname = bot.username ? `@${String(bot.username).replace(/^@/, "")}` : "";
    if (!broken) return { title: name, sub: `${meta.label}${uname ? " · " + uname : ""}`, meta };
    return { title: meta.label, sub: uname || "ارسال از ربات", meta };
  }

  function ensureModals() {
    if (document.getElementById("notifyConfirmModal")) return;
    const wrap = document.createElement("div");
    wrap.innerHTML = `
<div class="modal fade" id="notifyConfirmModal" tabindex="-1" aria-labelledby="notifyConfirmTitle" aria-hidden="true">
  <div class="modal-dialog modal-dialog-centered">
    <div class="modal-content">
      <div class="modal-header">
        <h5 class="modal-title" id="notifyConfirmTitle">تأیید ارسال</h5>
        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="بستن"></button>
      </div>
      <div class="modal-body">
        <p class="mb-2" id="notifyConfirmSummary"></p>
        <ul class="list-unstyled mb-0 notify-channel-list" id="notifyConfirmChannels"></ul>
      </div>
      <div class="modal-footer">
        <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">انصراف</button>
        <button type="button" class="btn btn-primary" id="notifyConfirmOk">
          <i class="bi bi-send me-1"></i> تأیید و ارسال
        </button>
      </div>
    </div>
  </div>
</div>
<div class="modal fade" id="notifyResultModal" tabindex="-1" aria-labelledby="notifyResultTitle" aria-hidden="true">
  <div class="modal-dialog modal-dialog-centered">
    <div class="modal-content">
      <div class="modal-header">
        <h5 class="modal-title" id="notifyResultTitle">نتیجه ارسال</h5>
        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="بستن"></button>
      </div>
      <div class="modal-body">
        <div id="notifyResultAlert" class="alert mb-3" role="alert"></div>
        <ul class="list-unstyled mb-0 notify-channel-list" id="notifyResultChannels"></ul>
      </div>
      <div class="modal-footer">
        <button type="button" class="btn btn-primary" data-bs-dismiss="modal">باشه</button>
      </div>
    </div>
  </div>
</div>`;
    document.body.appendChild(wrap);
  }

  function channelIcon(key) {
    if (key === "sms") return "bi-phone";
    if (key === "telegram") return "bi-telegram";
    if (key === "bale") return "bi-chat-left-dots";
    return "bi-robot";
  }

  function renderChannelRows(host, rows) {
    if (!host) return;
    if (!rows?.length) {
      host.innerHTML = `<li class="text-muted">جزئیاتی نیست.</li>`;
      return;
    }
    host.innerHTML = rows
      .map((r) => {
        const icon = channelIcon(r.key);
        const counts = [];
        if (r.sent != null) counts.push(`ارسال‌شده: ${(r.sent || 0).toLocaleString("fa-IR")}`);
        if (r.skipped) counts.push(`احرازنشده: ${r.skipped.toLocaleString("fa-IR")}`);
        if (r.failed) counts.push(`ناموفق: ${r.failed.toLocaleString("fa-IR")}`);
        return `<li class="notify-channel-row">
          <span class="notify-channel-ico"><i class="bi ${icon}"></i></span>
          <span class="notify-channel-body">
            <strong>${esc(r.title || r.key)}</strong>
            <small>${esc(r.message || counts.join(" · ") || "—")}</small>
          </span>
        </li>`;
      })
      .join("");
  }

  function confirmSend({ summary, channels }) {
    ensureModals();
    return new Promise((resolve) => {
      const modalEl = document.getElementById("notifyConfirmModal");
      const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
      const summaryEl = document.getElementById("notifyConfirmSummary");
      const listEl = document.getElementById("notifyConfirmChannels");
      const okBtn = document.getElementById("notifyConfirmOk");
      if (summaryEl) summaryEl.textContent = summary || "ارسال انجام شود؟";
      renderChannelRows(
        listEl,
        (channels || []).map((c) => ({
          key: c.key,
          title: c.title,
          message: c.message || "انتخاب شده",
        }))
      );

      let settled = false;
      const finish = (ok) => {
        if (settled) return;
        settled = true;
        okBtn?.removeEventListener("click", onOk);
        modalEl.removeEventListener("hidden.bs.modal", onHide);
        resolve(ok);
      };
      const onOk = () => {
        modal.hide();
        finish(true);
      };
      const onHide = () => finish(false);
      okBtn?.addEventListener("click", onOk);
      modalEl.addEventListener("hidden.bs.modal", onHide, { once: true });
      modal.show();
    });
  }

  function showResult(result) {
    ensureModals();
    const modalEl = document.getElementById("notifyResultModal");
    const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    const alertEl = document.getElementById("notifyResultAlert");
    const listEl = document.getElementById("notifyResultChannels");
    const ok = !!(result?.success ?? result?.Success);
    const rawMessage = result?.message || result?.Message || (ok ? "ارسال انجام شد" : "ارسال ناموفق بود");
    const message = global.PoolApi?.sanitizeUserMessage
      ? PoolApi.sanitizeUserMessage(rawMessage)
      : rawMessage;
    const channels = result?.channels || result?.Channels || [];

    if (alertEl) {
      alertEl.className = `alert mb-3 ${ok ? "alert-success" : "alert-danger"}`;
      alertEl.textContent = message;
    }

    renderChannelRows(
      listEl,
      (Array.isArray(channels) ? channels : []).map((c) => ({
        key: c.key || c.Key || "bot",
        title: c.title || c.Title || "",
        message: global.PoolApi?.sanitizeUserMessage
          ? PoolApi.sanitizeUserMessage(c.message || c.Message || "")
          : (c.message || c.Message || ""),
        sent: c.sent ?? c.Sent,
        skipped: c.skipped ?? c.Skipped,
        failed: c.failed ?? c.Failed,
      }))
    );

    modal.show();
  }

  global.NotifyUi = {
    platformMeta,
    botTitle,
    confirmSend,
    showResult,
  };
})(window);

(function () {
  const page = document.querySelector(".botsetup-page");
  if (!page) return;
  if (page.dataset.configured !== "1") return;

  const urls = {
    status: "/Subscription/BotTokenStatus",
    list: "/Subscription/BotTokenList",
    register: "/Subscription/BotTokenRegister",
    useSystem: "/Subscription/BotTokenUseSystem",
    requestCustom: "/Subscription/BotTokenRequestCustom",
    self: "/Subscription/BotToken",
  };

  const els = {
    alert: document.getElementById("botsetupAlert"),
    form: document.getElementById("botsetupForm"),
    platform: document.getElementById("botsetupPlatform"),
    name: document.getElementById("botsetupName"),
    username: document.getElementById("botsetupUsername"),
    token: document.getElementById("botsetupToken"),
    submit: document.getElementById("botsetupSubmit"),
    list: document.getElementById("botsetupList"),
    refresh: document.getElementById("botsetupRefreshList"),
    current: document.getElementById("botsetupCurrent"),
    statusTitle: document.getElementById("botsetupStatusTitle"),
    statusMeta: document.getElementById("botsetupStatusMeta"),
    statusBadge: document.getElementById("botsetupStatusBadge"),
    adminNote: document.getElementById("botsetupAdminNote"),
    btnUseSystem: document.getElementById("btnUseSystem"),
    btnRequestCustom: document.getElementById("btnRequestCustom"),
    customNote: document.getElementById("customNote"),
    customPlatform: document.getElementById("customPlatform"),
    panelOwn: document.getElementById("panelOwn"),
    panelSystem: document.getElementById("panelSystem"),
    panelCustom: document.getElementById("panelCustom"),
    systemBotPick: document.getElementById("systemBotPick"),
    systemBotPickWrap: document.getElementById("systemBotPickWrap"),
  };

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
    const n = Number(p);
    if (n === 1) return "تلگرام";
    if (n === 2) return "بله";
    return "نامشخص";
  }

  function showPanel(mode) {
    document.querySelectorAll(".botsetup-mode-card").forEach((btn) => {
      btn.classList.toggle("is-active", btn.dataset.mode === mode);
    });
    els.panelOwn?.classList.toggle("d-none", mode !== "own");
    els.panelSystem?.classList.toggle("d-none", mode !== "system");
    els.panelCustom?.classList.toggle("d-none", mode !== "custom");
  }

  function applyStatus(status) {
    if (!status) return;
    const registered = !!status.isRegistered;
    page.dataset.registered = registered ? "1" : "0";
    page.dataset.mode = String(status.mode ?? 0);
    page.dataset.status = String(status.status ?? 0);

    const activeBots = Array.isArray(status.activeSystemBots) ? status.activeSystemBots : [];
    const systemOk = !!status.systemBotAvailable && activeBots.length > 0;
    page.dataset.system = systemOk ? "1" : "0";

    const systemCard = document.querySelector('.botsetup-mode-card[data-mode="system"]');
    if (systemCard) {
      systemCard.disabled = !systemOk;
      systemCard.classList.toggle("is-disabled", !systemOk);
    }
    if (els.btnUseSystem) els.btnUseSystem.disabled = !systemOk;
    if (els.systemBotPickWrap) {
      els.systemBotPickWrap.classList.toggle("d-none", !systemOk);
    }
    if (els.systemBotPick) {
      const current = els.systemBotPick.value;
      els.systemBotPick.innerHTML = activeBots.map((b) => {
        let label = b.name || "ربات سامانه";
        if (b.username) label += ` (@${String(b.username).replace(/^@/, "")})`;
        label += Number(b.platform) === 1 ? " — تلگرام" : " — بله";
        return `<option value="${b.id}">${esc(label)}</option>`;
      }).join("");
      if (current && [...els.systemBotPick.options].some((o) => o.value === current)) {
        els.systemBotPick.value = current;
      }
    }

    if (els.current) {
      const show = registered || (status.status ?? 0) > 0;
      els.current.classList.toggle("d-none", !show);
    }
    if (els.statusTitle) els.statusTitle.textContent = status.statusName || "";
    if (els.statusMeta) {
      let meta = status.modeName || "";
      if (status.displayName) meta += ` — ${status.displayName}`;
      if (status.username) meta += ` (@${String(status.username).replace(/^@/, "")})`;
      els.statusMeta.textContent = meta;
    }
    if (els.statusBadge) {
      els.statusBadge.textContent = status.statusName || "";
      els.statusBadge.className = "badge " + (
        registered ? "bg-success" :
        status.status === 2 ? "bg-warning text-dark" :
        status.status === 3 ? "bg-danger" : "bg-secondary"
      );
    }
  }

  function renderList(bots) {
    if (!els.list) return;
    const list = Array.isArray(bots) ? bots : [];
    if (!list.length) {
      els.list.innerHTML = `<div class="botsetup-empty"><i class="bi bi-robot"></i><p>هنوز ربات فعالی برای این باشگاه نیست.</p></div>`;
      return;
    }
    els.list.innerHTML = list.map((b) => {
      const uname = b.username ? `@${esc(b.username)}` : "—";
      return `<article class="botsetup-item">
        <div class="botsetup-item-main">
          <strong>${esc(b.name)}</strong>
          <span class="botsetup-pill">${platformLabel(b.platform)}</span>
        </div>
        <div class="botsetup-item-meta text-muted small">${uname}</div>
      </article>`;
    }).join("");
  }

  async function loadStatus() {
    const result = await PoolApi.post(urls.status, {});
    if (PoolApi.isSuccess(result)) applyStatus(result.data ?? result.Data);
  }

  async function loadList() {
    try {
      const result = await PoolApi.post(urls.list, {});
      if (!PoolApi.isSuccess(result)) {
        showAlert(PoolApi.getMessage(result, "خطا در دریافت لیست"), false);
        return;
      }
      renderList(result.data ?? result.Data ?? []);
    } catch {
      showAlert("خطا در ارتباط با سرور", false);
    }
  }

  document.querySelectorAll(".botsetup-mode-card").forEach((btn) => {
    btn.addEventListener("click", () => {
      if (btn.disabled || btn.classList.contains("is-disabled")) return;
      showPanel(btn.dataset.mode);
    });
  });

  els.form?.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (els.submit) els.submit.disabled = true;
    try {
      const result = await PoolApi.post(urls.register, {
        name: (els.name?.value || "").trim(),
        platform: parseInt(els.platform?.value || "0", 10),
        token: (els.token?.value || "").trim(),
        username: (els.username?.value || "").trim() || null,
      }, { loading: "در حال ثبت توکن..." });

      const ok = PoolApi.isSuccess(result);
      showAlert(PoolApi.getMessage(result, ok ? "توکن ثبت شد" : "خطا"), ok);
      if (ok) {
        if (els.token) els.token.value = "";
        applyStatus(result.data ?? result.Data);
        await loadList();
      }
    } finally {
      if (els.submit) els.submit.disabled = false;
    }
  });

  els.btnUseSystem?.addEventListener("click", async () => {
    els.btnUseSystem.disabled = true;
    try {
      const pickId = parseInt(els.systemBotPick?.value || "0", 10);
      const result = await PoolApi.post(urls.useSystem, {
        systemBotSettingId: pickId > 0 ? pickId : null
      }, { loading: "فعال‌سازی ربات سامانه..." });
      const ok = PoolApi.isSuccess(result);
      showAlert(PoolApi.getMessage(result, ok ? "ربات سامانه فعال شد" : "خطا"), ok);
      if (ok) {
        applyStatus(result.data ?? result.Data);
        await loadList();
      }
    } finally {
      els.btnUseSystem.disabled = page.dataset.system !== "1";
    }
  });

  els.btnRequestCustom?.addEventListener("click", async () => {
    els.btnRequestCustom.disabled = true;
    try {
      const result = await PoolApi.post(urls.requestCustom, {
        note: (els.customNote?.value || "").trim() || null,
        platform: parseInt(els.customPlatform?.value || "2", 10),
      }, { loading: "ثبت درخواست..." });
      const ok = PoolApi.isSuccess(result);
      showAlert(PoolApi.getMessage(result, ok ? "درخواست ثبت شد" : "خطا"), ok);
      if (ok) applyStatus(result.data ?? result.Data);
    } finally {
      els.btnRequestCustom.disabled = false;
    }
  });

  els.refresh?.addEventListener("click", () => {
    loadStatus();
    loadList();
  });

  const q = new URLSearchParams(window.location.search);
  if (q.get("registered") === "1") {
    showAlert("ربات با موفقیت راه‌اندازی شد.", true);
  } else if (q.get("purchased") === "1") {
    showAlert("اشتراک ربات فعال شد. یکی از روش‌های زیر را انتخاب کنید.", true);
  }

  showPanel("own");
  loadStatus().catch(() => {});
  loadList();
})();

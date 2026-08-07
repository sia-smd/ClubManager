(function () {
  const root = document.querySelector(".botmon-page");
  if (!root || root.dataset.configured !== "1") return;

  const platform = Number(root.dataset.platform || 0);
  const platformTitle = root.dataset.platformTitle || "ربات";
  const FEED_PAGE_SIZE = 40;
  const USERS_PAGE_SIZE = 15;

  const TYPE_LABELS = {
    1: "پیام ورودی",
    2: "دستور",
    3: "پاسخ دستور",
    4: "فراخوانی API",
    5: "پیام خروجی",
    6: "برادکست",
    7: "خطا",
    8: "کاربر / احراز",
  };

  const els = {
    alert: document.getElementById("botmonAlert"),
    feed: document.getElementById("botmonFeed"),
    empty: document.getElementById("botmonEmpty"),
    feedPager: document.getElementById("botmonFeedPager"),
    bot: document.getElementById("botmonBot"),
    botWrap: document.getElementById("botmonBotWrap"),
    type: document.getElementById("botmonType"),
    topic: document.getElementById("botmonTopic"),
    linked: document.getElementById("botmonLinked"),
    phone: document.getElementById("botmonPhone"),
    search: document.getElementById("botmonSearch"),
    fromDisplay: document.getElementById("botmonFromDisplay"),
    toDisplay: document.getElementById("botmonToDisplay"),
    from: document.getElementById("botmonFrom"),
    to: document.getElementById("botmonTo"),
    live: document.getElementById("botmonLive"),
    updated: document.getElementById("botmonUpdated"),
    usersBody: document.getElementById("botmonUsersBody"),
    usersPager: document.getElementById("botmonUsersPager"),
    userPhone: document.getElementById("botmonUserPhone"),
    userSearch: document.getElementById("botmonUserSearch"),
    userLinked: document.getElementById("botmonUserLinked"),
    sToday: document.getElementById("sToday"),
    sUsers: document.getElementById("sUsers"),
    sLinked: document.getElementById("sLinked"),
    sActive: document.getElementById("sActive"),
  };

  let timer = null;
  let knownIds = new Set();
  let firstLoad = true;
  let bots = [];
  let topic = "";
  let feedPage = 1;
  let feedTotal = 0;
  let usersPage = 1;
  let usersTotal = 0;
  /** @type {any[]} */
  let allItems = [];
  let phoneTimer = null;
  let searchTimer = null;

  function escapeHtml(s) {
    return String(s ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  function botDisplayName(name, username) {
    const n = String(name ?? "").trim();
    const u = String(username ?? "").trim();
    const looksBroken = !n || /^[?\s]+$/.test(n);
    if (looksBroken) return u ? `@${u}` : "ربات";
    return u ? `${n} @${u}` : n;
  }

  function detectTopic(item) {
    const blob = `${item.summary || ""} ${item.detail || ""}`.toLowerCase();
    const fa = `${item.summary || ""} ${item.detail || ""}`;
    if (
      fa.includes("بدهکار") ||
      fa.includes("بدهی") ||
      blob.includes("/api/bot/debt") ||
      fa.includes("بابت")
    )
      return "debt";
    if (
      fa.includes("حضور") ||
      fa.includes("غیاب") ||
      blob.includes("/api/bot/attendance") ||
      fa.includes("حاضر") ||
      fa.includes("غایب")
    )
      return "attendance";
    return "other";
  }

  function filteredItems(items) {
    if (!topic) return items;
    return items.filter((a) => detectTopic(a) === topic);
  }

  function showAlert(msg, ok) {
    if (!els.alert) return;
    const text = window.PoolApi?.sanitizeUserMessage
      ? PoolApi.sanitizeUserMessage(msg)
      : String(msg || "خطایی رخ داده است.");
    els.alert.className = `alert mb-3 ${ok ? "alert-success" : "alert-danger"}`;
    els.alert.textContent = text;
    els.alert.classList.remove("d-none");
  }

  function hideAlert() {
    if (els.alert) els.alert.classList.add("d-none");
  }

  async function api(url) {
    const res = await fetch(url, { headers: { Accept: "application/json" } });
    const data = await res.json();
    if (!data || data.type === "error" || data.typeInt === 1) {
      throw new Error(data?.message || "خطا در دریافت داده");
    }
    return data.data;
  }

  function formatTime(iso) {
    if (window.PoolApi?.formatDateTime) return PoolApi.formatDateTime(iso);
    if (!iso) return "—";
    try {
      return new Date(iso).toLocaleString("fa-IR", {
        calendar: "persian",
        hour: "2-digit",
        minute: "2-digit",
        second: "2-digit",
        month: "2-digit",
        day: "2-digit",
        year: "numeric",
      });
    } catch {
      return iso;
    }
  }

  function filterDateValue(which) {
    const hidden = which === "from" ? els.from : els.to;
    const display = which === "from" ? els.fromDisplay : els.toDisplay;
    return (hidden?.value || display?.value || "").trim();
  }

  function clearFilterDates() {
    if (els.from) els.from.value = "";
    if (els.to) els.to.value = "";
    if (els.fromDisplay) els.fromDisplay.value = "";
    if (els.toDisplay) els.toDisplay.value = "";
  }

  function initJalaliFilters() {
    if (typeof mds === "undefined" || !mds.MdsPersianDateTimePicker) return;
    if (els.fromDisplay && els.from) {
      new mds.MdsPersianDateTimePicker(els.fromDisplay, {
        targetTextSelector: "#botmonFromDisplay",
        targetDateSelector: "#botmonFrom",
        textFormat: "yyyy/MM/dd",
        dateFormat: "yyyy/MM/dd",
        persianNumber: true
      });
    }
    if (els.toDisplay && els.to) {
      new mds.MdsPersianDateTimePicker(els.toDisplay, {
        targetTextSelector: "#botmonToDisplay",
        targetDateSelector: "#botmonTo",
        textFormat: "yyyy/MM/dd",
        dateFormat: "yyyy/MM/dd",
        persianNumber: true
      });
    }
  }

  function formatPhone(phone) {
    if (!phone) return "—";
    const p = String(phone);
    if (p.startsWith("98") && p.length === 12) return "0" + p.slice(2);
    return p;
  }

  function userLabel(u) {
    if (!u) return "کاربر ناشناس";
    const name =
      [u.firstName, u.lastName].filter(Boolean).join(" ") ||
      u.username ||
      `chat ${u.chatId}`;
    const phone = u.phone ? ` · ${formatPhone(u.phone)}` : u.isIdentityLinked ? "" : " · بدون شماره";
    return name + phone;
  }

  function selectedBotId() {
    return els.bot?.value || bots[0]?.id || "";
  }

  function dayStartIso(dateStr) {
    if (!dateStr) return "";
    return window.PoolApi?.toApiDateIso
      ? PoolApi.toApiDateIso(dateStr, false)
      : new Date(`${dateStr}T00:00:00`).toISOString();
  }

  function dayEndIso(dateStr) {
    if (!dateStr) return "";
    return window.PoolApi?.toApiDateIso
      ? PoolApi.toApiDateIso(dateStr, true)
      : new Date(`${dateStr}T23:59:59.999`).toISOString();
  }

  function activityParams(page) {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: String(FEED_PAGE_SIZE),
    });
    const botId = selectedBotId();
    if (botId) params.set("botId", botId);
    if (els.type.value) params.set("type", els.type.value);
    if (els.phone.value.trim()) params.set("phone", els.phone.value.trim());
    if (els.search.value.trim()) params.set("q", els.search.value.trim());
    if (els.linked.value === "1") params.set("linkedOnly", "true");
    const fromVal = filterDateValue("from");
    const toVal = filterDateValue("to");
    if (fromVal) params.set("from", dayStartIso(fromVal));
    if (toVal) params.set("to", dayEndIso(toVal));
    return params;
  }

  function usersParams(page) {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: String(USERS_PAGE_SIZE),
    });
    if (els.userPhone.value.trim()) params.set("phone", els.userPhone.value.trim());
    if (els.userSearch.value.trim()) params.set("q", els.userSearch.value.trim());
    if (els.userLinked.value === "1") params.set("linkedOnly", "true");
    if (els.userLinked.value === "0") params.set("linkedOnly", "false");
    return params;
  }

  function renderPager(host, page, total, pageSize, onPage) {
    if (!host) return;
    const pages = Math.max(1, Math.ceil((total || 0) / pageSize));
    if (!total) {
      host.innerHTML = "";
      return;
    }
    host.innerHTML = `
      <div class="botmon-pager-inner">
        <button type="button" class="btn btn-outline-secondary btn-sm" data-dir="-1" ${page <= 1 ? "disabled" : ""}>قبلی</button>
        <span class="botmon-pager-info">صفحه ${page.toLocaleString("fa-IR")} از ${pages.toLocaleString("fa-IR")} · ${total.toLocaleString("fa-IR")} مورد</span>
        <button type="button" class="btn btn-outline-secondary btn-sm" data-dir="1" ${page >= pages ? "disabled" : ""}>بعدی</button>
      </div>`;
    host.querySelectorAll("button[data-dir]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const dir = Number(btn.getAttribute("data-dir"));
        onPage(Math.min(pages, Math.max(1, page + dir)));
      });
    });
  }

  function renderFeed(items) {
    const view = filteredItems(items);
    if (!view.length) {
      els.feed.innerHTML = "";
      els.empty.classList.remove("d-none");
      els.empty.textContent = topic || els.phone.value || els.search.value || filterDateValue("from") || filterDateValue("to")
        ? "برای این فیلتر رویدادی نیست."
        : `هنوز رویدادی نیست. در ${platformTitle} /start بزنید.`;
      return;
    }
    els.empty.classList.add("d-none");
    els.feed.innerHTML = view
      .map((a) => {
        const isNew = !firstLoad && !knownIds.has(a.id);
        const type = a.type;
        const label = TYPE_LABELS[type] || a.typeName || type;
        const topicTag = detectTopic(a);
        const topicBadge =
          topicTag === "debt"
            ? `<span class="botmon-topic debt">بدهکاری</span>`
            : topicTag === "attendance"
              ? `<span class="botmon-topic att">حضور و غیاب</span>`
              : "";
        const detail = a.detail
          ? `<details><summary>جزئیات</summary><pre>${escapeHtml(a.detail)}</pre></details>`
          : "";
        return `<article class="botmon-item${isNew ? " is-new" : ""}">
          <div class="botmon-meta">
            <span class="botmon-badge t${type}">${label}</span>
            ${topicBadge}
            <span>${formatTime(a.createdAt)}</span>
            <span>${escapeHtml(botDisplayName(a.botName, a.botUsername))}</span>
          </div>
          <div class="botmon-body">
            <strong>${escapeHtml(a.summary || "—")}</strong>
            <div class="who">${escapeHtml(userLabel(a.user))}</div>
            ${detail}
          </div>
        </article>`;
      })
      .join("");
    view.forEach((a) => knownIds.add(a.id));
    firstLoad = false;
  }

  async function loadBots() {
    const all = (await api("/BotMonitor/Bots")) || [];
    bots = (Array.isArray(all) ? all : []).filter((b) => {
      const p = Number(b.platform ?? b.Platform ?? 0);
      return p === platform;
    });

    if (!bots.length) {
      els.bot.innerHTML = "";
      els.botWrap?.classList.add("d-none");
      throw new Error(`ربات ${platformTitle} ثبت نشده است.`);
    }

    const current = els.bot.value;
    els.bot.innerHTML = bots
      .map(
        (b) =>
          `<option value="${b.id}">${escapeHtml(botDisplayName(b.name, b.username))}</option>`
      )
      .join("");

    if (current && bots.some((b) => b.id === current)) els.bot.value = current;
    else els.bot.value = bots[0].id;

    if (bots.length > 1) els.botWrap?.classList.remove("d-none");
    else els.botWrap?.classList.add("d-none");
  }

  async function loadSummary() {
    const botId = selectedBotId();
    if (!botId) return;
    const s = await api(`/BotMonitor/Summary?botId=${encodeURIComponent(botId)}`);
    els.sToday.textContent = s.todayEvents ?? "—";
    els.sUsers.textContent = s.totalUsers ?? "—";
    els.sLinked.textContent = s.linkedUsers ?? "—";
    els.sActive.textContent = s.activeUsers ?? "—";
  }

  async function loadActivity(resetPage) {
    if (resetPage) feedPage = 1;
    const botId = selectedBotId();
    if (!botId) {
      allItems = [];
      feedTotal = 0;
      renderFeed([]);
      renderPager(els.feedPager, 1, 0, FEED_PAGE_SIZE, () => {});
      return;
    }
    const data = await api(`/BotMonitor/Activity?${activityParams(feedPage)}`);
    allItems = data.items || [];
    feedTotal = data.total || 0;
    feedPage = data.page || feedPage;
    renderFeed(allItems);
    renderPager(els.feedPager, feedPage, feedTotal, FEED_PAGE_SIZE, async (p) => {
      feedPage = p;
      firstLoad = true;
      knownIds = new Set();
      await loadActivity(false).catch((e) => showAlert(e.message, false));
    });
    const shown = filteredItems(allItems).length;
    els.updated.textContent = `آخرین بروزرسانی: ${formatTime(new Date().toISOString())} · نمایش ${shown.toLocaleString("fa-IR")} از ${feedTotal.toLocaleString("fa-IR")} رویداد`;
  }

  async function loadUsers(resetPage) {
    if (resetPage) usersPage = 1;
    const botId = selectedBotId();
    if (!botId) {
      els.usersBody.innerHTML = `<tr><td colspan="7" class="text-muted text-center py-4">ربات ${platformTitle} پیدا نشد.</td></tr>`;
      renderPager(els.usersPager, 1, 0, USERS_PAGE_SIZE, () => {});
      return;
    }
    const data = await api(`/BotMonitor/Users?botId=${encodeURIComponent(botId)}&${usersParams(usersPage)}`);
    const list = data.items || (Array.isArray(data) ? data : []);
    usersTotal = data.total ?? list.length;
    usersPage = data.page || usersPage;

    if (!list.length) {
      els.usersBody.innerHTML = `<tr><td colspan="7" class="text-muted text-center py-4">کاربری با این فیلتر پیدا نشد.</td></tr>`;
    } else {
      els.usersBody.innerHTML = list
        .map((u) => {
          const name =
            [u.firstName, u.lastName].filter(Boolean).join(" ") || "—";
          const linked = u.isIdentityLinked
            ? `<span class="badge text-bg-success">بله</span>`
            : `<span class="badge text-bg-secondary">خیر</span>`;
          return `<tr>
            <td>${escapeHtml(name)}</td>
            <td>${u.username ? "@" + escapeHtml(u.username) : "—"}</td>
            <td class="botmon-phone-cell">${escapeHtml(formatPhone(u.phone))}</td>
            <td>${linked}</td>
            <td>${formatTime(u.firstSeenAt)}</td>
            <td>${formatTime(u.lastSeenAt)}</td>
            <td class="text-muted small" dir="ltr">${escapeHtml(u.chatId)}</td>
          </tr>`;
        })
        .join("");
    }

    renderPager(els.usersPager, usersPage, usersTotal, USERS_PAGE_SIZE, async (p) => {
      usersPage = p;
      await loadUsers(false).catch((e) => showAlert(e.message, false));
    });
  }

  async function refreshAll(resetFeedPage) {
    try {
      hideAlert();
      await Promise.all([loadSummary(), loadActivity(!!resetFeedPage)]);
    } catch (e) {
      showAlert(e.message || "خطا در اتصال به ربات", false);
    }
  }

  function startTimer() {
    stopTimer();
    if (!els.live.checked) return;
    timer = setInterval(() => refreshAll(false), 4000);
  }

  function stopTimer() {
    if (timer) clearInterval(timer);
    timer = null;
  }

  function debounce(fn, ms) {
    return () => {
      clearTimeout(phoneTimer);
      phoneTimer = setTimeout(fn, ms);
    };
  }

  document.getElementById("botmonRefresh").addEventListener("click", () => refreshAll(true));
  document.getElementById("botmonApplyFilters").addEventListener("click", async () => {
    knownIds = new Set();
    firstLoad = true;
    await refreshAll(true);
  });
  document.getElementById("botmonClearFilters").addEventListener("click", async () => {
    els.type.value = "";
    els.topic.value = "";
    topic = "";
    els.linked.value = "";
    els.phone.value = "";
    els.search.value = "";
    clearFilterDates();
    knownIds = new Set();
    firstLoad = true;
    await refreshAll(true);
  });
  document.getElementById("botmonLoadUsers").addEventListener("click", () =>
    loadUsers(true).catch((e) => showAlert(e.message, false))
  );

  els.bot.addEventListener("change", async () => {
    knownIds = new Set();
    firstLoad = true;
    await refreshAll(true);
    await loadUsers(true).catch(() => {});
  });
  els.type.addEventListener("change", async () => {
    knownIds = new Set();
    firstLoad = true;
    await loadActivity(true).catch((e) => showAlert(e.message, false));
  });
  els.topic?.addEventListener("change", () => {
    topic = els.topic.value || "";
    knownIds = new Set();
    firstLoad = true;
    renderFeed(allItems);
    const shown = filteredItems(allItems).length;
    els.updated.textContent = `فیلتر موضوع · نمایش ${shown.toLocaleString("fa-IR")} از ${allItems.length.toLocaleString("fa-IR")} رویداد این صفحه`;
  });
  els.linked?.addEventListener("change", async () => {
    knownIds = new Set();
    firstLoad = true;
    await loadActivity(true).catch((e) => showAlert(e.message, false));
  });
  function onDateFilterChanged() {
    knownIds = new Set();
    firstLoad = true;
    loadActivity(true).catch((e) => showAlert(e.message, false));
  }

  els.fromDisplay?.addEventListener("change", onDateFilterChanged);
  els.toDisplay?.addEventListener("change", onDateFilterChanged);
  els.from?.addEventListener("change", onDateFilterChanged);
  els.to?.addEventListener("change", onDateFilterChanged);

  const applyTextFilters = debounce(async () => {
    knownIds = new Set();
    firstLoad = true;
    await loadActivity(true).catch((e) => showAlert(e.message, false));
  }, 450);
  els.phone?.addEventListener("input", applyTextFilters);
  els.search?.addEventListener("input", applyTextFilters);

  const applyUserFilters = () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(() => {
      loadUsers(true).catch((e) => showAlert(e.message, false));
    }, 450);
  };
  els.userPhone?.addEventListener("input", applyUserFilters);
  els.userSearch?.addEventListener("input", applyUserFilters);
  els.userLinked?.addEventListener("change", () =>
    loadUsers(true).catch((e) => showAlert(e.message, false))
  );

  els.live.addEventListener("change", startTimer);

  (async () => {
    try {
      initJalaliFilters();
      await loadBots();
      await refreshAll(true);
      await loadUsers(true);
      startTimer();
    } catch (e) {
      showAlert(e.message || "خطا در بارگذاری مانیتور ربات", false);
    }
  })();
})();

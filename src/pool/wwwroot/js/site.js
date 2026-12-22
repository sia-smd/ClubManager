(function () {
    const logoutBtn = document.getElementById("logoutBtn");
    if (logoutBtn) {
        logoutBtn.addEventListener("click", async function () {
            try {
                const res = await fetch("/Auth/Logout", {
                    method: "POST",
                    headers: { "Content-Type": "application/json", "Accept": "application/json" },
                    body: JSON.stringify({ type: "success", data: {} })
                });
                const result = await res.json();
                if (result.type === "success") {
                    window.location.href = "/Auth/Login";
                }
            } catch {
                window.location.href = "/Auth/Login";
            }
        });
    }

    const sidebar = document.getElementById("appSidebar");
    const backdrop = document.getElementById("sidebarBackdrop");
    const toggle = document.getElementById("sidebarToggle");

    if (!sidebar || !toggle) return;

    function openSidebar() {
        sidebar.classList.add("open");
        backdrop?.classList.add("show");
        document.body.style.overflow = "hidden";
    }

    function closeSidebar() {
        sidebar.classList.remove("open");
        backdrop?.classList.remove("show");
        document.body.style.overflow = "";
    }

    toggle.addEventListener("click", function () {
        if (sidebar.classList.contains("open")) {
            closeSidebar();
        } else {
            openSidebar();
        }
    });

    backdrop?.addEventListener("click", closeSidebar);

    document.querySelectorAll("[data-sidebar-group-toggle]").forEach(function (btn) {
        btn.addEventListener("click", function (e) {
            e.preventDefault();
            const group = btn.closest(".sidebar-group");
            if (!group) return;
            const open = group.classList.toggle("is-open");
            btn.setAttribute("aria-expanded", open ? "true" : "false");
        });
    });

    document.querySelectorAll(".sidebar-link").forEach(function (link) {
        link.addEventListener("click", function () {
            if (link.hasAttribute("data-sidebar-group-toggle")) return;
            if (window.innerWidth < 992) closeSidebar();
        });
    });

    window.addEventListener("resize", function () {
        if (window.innerWidth >= 992) {
            closeSidebar();
        }
    });

    initClubSwitcher();
})();

async function initClubSwitcher() {
    const host = document.getElementById("clubSwitchHost");
    if (!host) return;

    try {
        const res = await fetch("/Auth/MyCompanies", {
            method: "POST",
            headers: { "Content-Type": "application/json", "Accept": "application/json" },
            body: JSON.stringify({ type: "success", data: {} })
        });
        const result = await res.json();
        if (result.type !== "success") return;

        const companies = result.data || result.Data || [];
        if (companies.length <= 1) return;

        host.classList.remove("d-none");
        const select = document.createElement("select");
        select.className = "form-select form-select-sm d-inline-block w-auto";
        select.id = "clubSwitchSelect";

        companies.forEach((c) => {
            const opt = document.createElement("option");
            opt.value = c.companyId ?? c.CompanyId;
            opt.textContent = c.companyName ?? c.CompanyName ?? `باشگاه ${opt.value}`;
            select.appendChild(opt);
        });

        host.innerHTML = "";
        host.appendChild(select);

        select.addEventListener("change", async () => {
            const companyId = parseInt(select.value, 10);
            if (!companyId) return;
            const sw = await fetch("/Auth/SwitchCompany", {
                method: "POST",
                headers: { "Content-Type": "application/json", "Accept": "application/json" },
                body: JSON.stringify({ type: "success", data: { companyId } })
            });
            const swResult = await sw.json();
            if (swResult.type === "success") {
                window.location.href = swResult.data?.redirectUrl || swResult.Data?.RedirectUrl || "/Home/Index";
            }
        });
    } catch {
        /* ignore */
    }
}

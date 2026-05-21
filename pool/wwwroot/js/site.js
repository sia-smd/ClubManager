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

    document.querySelectorAll(".sidebar-link").forEach(function (link) {
        link.addEventListener("click", function () {
            if (window.innerWidth < 992) closeSidebar();
        });
    });

    window.addEventListener("resize", function () {
        if (window.innerWidth >= 992) {
            closeSidebar();
        }
    });
})();

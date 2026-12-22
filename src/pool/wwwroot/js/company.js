(function () {
    const urls = {
        list: "/Company/List",
        create: "/Company/Create",
        update: "/Company/Update"
    };

    const form = document.getElementById("dataForm");
    const modalEl = document.getElementById("formModal");
    const modal = modalEl ? bootstrap.Modal.getOrCreateInstance(modalEl) : null;
    const btnAdd = document.getElementById("btnAdd");
    const formAlert = document.getElementById("formAlert");
    const modalTitle = document.getElementById("modalTitle");
    const recordId = document.getElementById("recordId");
    const adminFieldsSection = document.getElementById("adminFieldsSection");

    function formField(id) {
        return form?.querySelector(`#${id}`) || document.getElementById(id);
    }

    function readMobileField(id) {
        const raw = formField(id)?.value ?? "";
        return PoolApi.normalizeDigits(raw).replace(/[^\d]/g, "");
    }

    function readTextField(id) {
        return (formField(id)?.value ?? "").trim();
    }

    let allCompanies = [];

    function normalizeCompany(item) {
        const adminName = (item.adminName ?? item.AdminName ?? "").trim();
        return {
            id: item.id ?? item.Id,
            companyName: item.companyName ?? item.CompanyName ?? "",
            phone: item.phone ?? item.Phone ?? "",
            address: item.address ?? item.Address ?? "",
            description: item.description ?? item.Description ?? "",
            domains: item.domains ?? item.Domains ?? [],
            isActive: item.isActive ?? item.IsActive,
            chatChannelId: item.chatChannelId ?? item.ChatChannelId ?? "",
            dailyDeductionRate: item.dailyDeductionRate ?? item.DailyDeductionRate ?? 0,
            hasAdmin: item.hasAdmin ?? item.HasAdmin ?? false,
            adminMobile: item.adminMobile ?? item.AdminMobile ?? "",
            adminName: adminName || "—",
            userCount: item.userCount ?? item.UserCount ?? 0,
            totalSales: item.totalSales ?? item.TotalSales ?? 0,
            membershipBalance: item.membershipBalance ?? item.MembershipBalance ?? 0
        };
    }

    function adminCell(row) {
        if (!row.hasAdmin) {
            return '<span class="badge bg-danger">بدون مدیر</span>';
        }
        const name = PoolApi.escapeHtml(row.adminName || "مدیر");
        const mobile = PoolApi.escapeHtml(row.adminMobile || "");
        return `<div class="small lh-sm"><div class="fw-semibold">${name}</div><div class="text-muted" dir="ltr">${mobile}</div></div>`;
    }

    function channelBadge(row) {
        if (!window.poolHasChat) return "—";
        return row.chatChannelId
            ? '<span class="badge bg-success">ساخته شده</span>'
            : '<span class="badge bg-warning text-dark">در انتظار</span>';
    }

    window.poolHasChat = document.getElementById("companyPageRoot")?.dataset.hasChat === "1";

    const tableColumns = [
        PoolTable.col.index(),
        PoolTable.col.text("companyName", "نام باشگاه"),
        { title: "دامنه‌ها", render: row => row.domains.map(host => `<div dir="ltr">${PoolApi.escapeHtml(host)}</div>`).join("") || "—" },
        {
            title: "مدیر باشگاه",
            render: (row) => adminCell(row)
        },
        {
            title: "کاربران",
            align: "center",
            render: (row) => `<span class="badge bg-secondary">${row.userCount ?? 0}</span>`
        },
        PoolTable.col.money("totalSales", "مجموع فروش"),
        PoolTable.col.money("membershipBalance", "موجودی عضویت"),
        PoolTable.col.text("phone", "تلفن"),
        PoolTable.col.money("dailyDeductionRate", "کسر روزانه"),
        PoolTable.col.status("isActive")
    ];

    if (window.poolHasChat) {
        tableColumns.push({
            title: "کانال چت",
            align: "center",
            render: (row) => channelBadge(row)
        });
    }

    tableColumns.push(PoolTable.col.edit());

    let table = PoolTable.createTable({
        container: "#poolTable",
        columns: tableColumns,
        emptyText: "باشگاهی ثبت نشده است",
        onEdit: (row) => openModal("edit", row),
        onStatusChange: PoolApi.createStatusToggle({
            getTable: () => table,
            url: urls.update,
            buildPayload: (row, isActive) => ({
                id: row.id,
                companyName: row.companyName,
                phone: row.phone || null,
                address: row.address || null,
                description: row.description || null,
                domains: row.domains || [],
                dailyDeductionRate: row.dailyDeductionRate || 0,
                isActive
            })
        })
    });

    PoolApi.bindMoneyInput(document.getElementById("dailyDeductionRate"));

    async function loadTable() {
        table.setLoading();
        try {
            const result = await PoolApi.post(urls.list, { activeOnly: false });
            if (!PoolApi.isSuccess(result)) {
                table.setError(PoolApi.getMessage(result));
                return;
            }
            allCompanies = (result.data || []).map(normalizeCompany);
            table.setData(allCompanies);
        } catch {
            table.setError("خطا در ارتباط با سرور");
        }
    }

    function openModal(mode, item) {
        PoolApi.hideAlert(formAlert);
        const isEdit = mode === "edit";
        recordId.value = isEdit ? item.id : "0";
        modalTitle.textContent = isEdit ? "ویرایش باشگاه" : "افزودن باشگاه";
        document.getElementById("companyName").value = item?.companyName || "";
        document.getElementById("phone").value = item?.phone || "";
        document.getElementById("address").value = item?.address || "";
        document.getElementById("description").value = item?.description || "";
        document.getElementById("domains").value = (item?.domains || []).join("\n");
        document.getElementById("dailyDeductionRate").value = item?.dailyDeductionRate
            ? PoolApi.formatMoney(item.dailyDeductionRate, { forInput: true })
            : "";
        document.getElementById("isActive").checked = item?.isActive !== false;

        if (adminFieldsSection) {
            adminFieldsSection.classList.toggle("d-none", isEdit);
        }
        const adminMobileEl = formField("adminMobile");
        const adminPasswordEl = formField("adminPassword");
        if (adminMobileEl) {
            adminMobileEl.value = "";
        }
        if (adminPasswordEl) {
            adminPasswordEl.value = "";
        }

        modal?.show();
    }

    if (btnAdd) {
        btnAdd.innerHTML = '<i class="bi bi-plus-lg"></i> افزودن باشگاه';
        btnAdd.addEventListener("click", function (e) {
            e.preventDefault();
            openModal("add", null);
        });
    }

    form?.addEventListener("submit", async function (e) {
        e.preventDefault();
        PoolApi.hideAlert(formAlert);
        const btn = document.getElementById("btnSave");
        btn.disabled = true;

        const isEdit = parseInt(recordId.value, 10) > 0;
        const dailyRateRaw = PoolApi.parseMoney(document.getElementById("dailyDeductionRate")?.value);
        const payload = {
            companyName: document.getElementById("companyName").value.trim(),
            domains: document.getElementById("domains").value.split(/[\s,،]+/).filter(Boolean),
            phone: document.getElementById("phone").value.trim() || null,
            address: document.getElementById("address").value.trim() || null,
            description: document.getElementById("description").value.trim() || null,
            isActive: document.getElementById("isActive").checked,
            dailyDeductionRate: dailyRateRaw > 0 ? dailyRateRaw : 0
        };

        if (!isEdit) {
            const adminMobile = readMobileField("adminMobile");
            const adminPassword = readTextField("adminPassword");
            if (!adminMobile) {
                PoolApi.showAlert(formAlert, "شماره موبایل مدیر باشگاه الزامی است");
                btn.disabled = false;
                return;
            }
            if (adminMobile.length !== 11 || !adminMobile.startsWith("09")) {
                PoolApi.showAlert(formAlert, "شماره موبایل مدیر باید ۱۱ رقم و با ۰۹ شروع شود");
                btn.disabled = false;
                return;
            }
            if (!adminPassword) {
                PoolApi.showAlert(formAlert, "رمز عبور مدیر باشگاه الزامی است");
                btn.disabled = false;
                return;
            }
            payload.adminMobile = adminMobile;
            payload.adminPassword = adminPassword;
        }

        if (isEdit) payload.id = parseInt(recordId.value, 10);

        try {
            const result = await PoolApi.post(isEdit ? urls.update : urls.create, payload);
            if (PoolApi.isSuccess(result)) {
                modal?.hide();
                await loadTable();
                if (!isEdit) {
                    await PoolDialog.alert({
                        title: "موفق",
                        message: PoolApi.getMessage(
                            result,
                            window.poolHasChat
                                ? "باشگاه و حساب مدیر ثبت شد. کانال چت در پس‌زمینه ساخته می‌شود."
                                : "باشگاه و حساب مدیر ثبت شد."
                        ),
                        variant: "success"
                    });
                }
                return;
            }
            PoolApi.showAlert(formAlert, PoolApi.getMessage(result, "خطا در ذخیره"));
        } catch {
            PoolApi.showAlert(formAlert, "خطا در ارتباط با سرور");
        } finally {
            btn.disabled = false;
        }
    });

    loadTable();
})();

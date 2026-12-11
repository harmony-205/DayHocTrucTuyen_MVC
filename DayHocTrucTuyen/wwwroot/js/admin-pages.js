(function () {
    "use strict";

    function getToken() {
        const input = document.querySelector('#adminAntiforgeryForm input[name="__RequestVerificationToken"]');
        return input ? input.value : "";
    }

    function escapeHtml(str) {
        return String(str ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function showAlert(message, type) {
        const box = document.getElementById("adminLiveAlert");
        if (!box) return;
        box.className = "alert alert-" + (type || "info") + " shadow-sm";
        box.textContent = message;
        box.classList.remove("d-none");
    }

    async function postForm(url, params) {
        const body = new URLSearchParams(params);
        body.append("__RequestVerificationToken", getToken());
        const res = await fetch(url, {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded",
                "X-Requested-With": "XMLHttpRequest"
            },
            body: body.toString()
        });
        const data = await res.json().catch(function () { return {}; });
        return { ok: res.ok, data };
    }

    function refreshTable(selector) {
        if (window.jQuery && window.jQuery(selector).length) {
            window.jQuery(selector).bootstrapTable("refresh");
        }
    }

    // ==================== SHARED FORMATTERS ====================

    window.dhtAdminAvatarFormatter = function (val, row) {
        const src = escapeHtml(val || "/images/default-avatar.svg");
        const alt = escapeHtml(row && row.hoTen ? row.hoTen : "Avatar");
        return '<img src="' + src + '" alt="' + alt + '" class="rounded-circle border" style="width:38px;height:38px;object-fit:cover;" />';
    };

    window.dhtAdminStatusFormatter = function (val, row) {
        const active = row && row.trangThai === true;
        const cls = active ? "bg-success-subtle text-success border border-success-subtle" : "bg-danger-subtle text-danger border border-danger-subtle";
        return '<span class="badge ' + cls + '">' + escapeHtml(val || "") + "</span>";
    };

    // ==================== 1. QUẢN LÝ NGƯỜI DÙNG (Màn 9) ====================

    window.dhtAdminUserQueryParams = function (params) {
        const role = document.getElementById("filterUserRole");
        const status = document.getElementById("filterUserStatus");
        if (role && role.value) params.role = role.value;
        if (status && status.value) params.status = status.value;
        return params;
    };

    window.dhtAdminUserActionsFormatter = function (maNd, row) {
        const safeId = escapeHtml(maNd);
        const isActive = row && row.trangThai === true;
        const lockIcon = isActive ? "bi-lock-fill" : "bi-unlock-fill";
        const lockTitle = isActive ? "Khóa tài khoản" : "Mở khóa tài khoản";
        const lockBtnCls = isActive ? "btn-outline-danger" : "btn-outline-success";

        return '<div class="d-inline-flex gap-1">' +
            '<a href="/profile/info/' + encodeURIComponent(maNd) + '" class="btn btn-sm btn-outline-secondary" title="Xem hồ sơ"><i class="bi bi-eye-fill"></i></a>' +
            '<button type="button" class="btn btn-sm ' + lockBtnCls + ' btn-admin-lock-user" data-mand="' + safeId + '" data-active="' + (isActive ? "true" : "false") + '" title="' + lockTitle + '"><i class="bi ' + lockIcon + '"></i></button>' +
            "</div>";
    };

    // ==================== 2. PHÊ DUYỆT GIÁO VIÊN ====================

    window.dhtAdminApproveQueryParams = function (params) {
        const st = document.getElementById("filterApproveStatus");
        if (st) params.status = st.value;
        return params;
    };

    window.dhtAdminApproveStatusFormatter = function (val, row) {
        const st = row ? row.trangThai : 0;
        const cls = st === 1 ? "bg-success" : (st === 2 ? "bg-danger" : "bg-warning text-dark");
        return '<span class="badge ' + cls + '">' + escapeHtml(val || "") + "</span>";
    };

    window.dhtAdminApproveActionsFormatter = function (maNd, row) {
        const safeId = escapeHtml(maNd);
        const safeName = escapeHtml(row && row.hoTen ? row.hoTen : maNd);
        const viewBtn = '<a href="/profile/info/' + encodeURIComponent(maNd) + '" class="btn btn-sm btn-outline-secondary" title="Xem hồ sơ"><i class="bi bi-eye-fill"></i></a>';
        if (!row || row.trangThai !== 0) return viewBtn;

        return '<div class="d-inline-flex gap-1">' +
            viewBtn +
            '<button type="button" class="btn btn-sm btn-success btn-admin-approve-teacher" data-mand="' + safeId + '" data-name="' + safeName + '" title="Chấp thuận lên Giáo viên"><i class="bi bi-check-lg"></i></button>' +
            '<button type="button" class="btn btn-sm btn-danger btn-admin-reject-teacher" data-mand="' + safeId + '" data-name="' + safeName + '" title="Từ chối yêu cầu"><i class="bi bi-x-lg"></i></button>' +
            "</div>";
    };

    // ==================== 3. DUYỆT / TỪ CHỐI RÚT TIỀN ====================

    window.dhtAdminGiveMoneyQueryParams = function (params) {
        const st = document.getElementById("filterGiveMoneyStatus");
        if (st) params.status = st.value;
        return params;
    };

    window.dhtAdminGiveMoneyStatusFormatter = function (val, row) {
        const st = row ? row.trangThai : 0;
        const cls = st === 1 ? "bg-success" : (st === 2 ? "bg-danger" : "bg-warning text-dark");
        return '<span class="badge ' + cls + '">' + escapeHtml(val || "") + "</span>";
    };

    window.dhtAdminGiveMoneyActionsFormatter = function (maNd, row) {
        if (!row || row.trangThai !== 0) {
            return '<span class="small text-muted">Đã xử lý</span>';
        }
        const safeId = escapeHtml(maNd);
        const safeTime = escapeHtml(row.thoiGianIso || "");
        const safeName = escapeHtml(row.hoTen || maNd);
        const safeAmt = escapeHtml(row.soTienFormatted || "");

        return '<div class="d-inline-flex gap-1">' +
            '<button type="button" class="btn btn-sm btn-success btn-admin-approve-money" data-mand="' + safeId + '" data-time="' + safeTime + '" data-name="' + safeName + '" data-amount="' + safeAmt + '" title="Xác nhận đã chuyển tiền"><i class="bi bi-check-lg"></i></button>' +
            '<button type="button" class="btn btn-sm btn-danger btn-admin-reject-money" data-mand="' + safeId + '" data-time="' + safeTime + '" data-name="' + safeName + '" data-amount="' + safeAmt + '" title="Từ chối & Hoàn tiền"><i class="bi bi-arrow-counterclockwise"></i></button>' +
            "</div>";
    };

    // ==================== 4. QUẢN LÝ LỚP HỌC ====================

    window.dhtAdminRoomQueryParams = function (params) {
        const st = document.getElementById("filterRoomStatus");
        if (st && st.value) params.status = st.value;
        return params;
    };

    window.dhtAdminRoomActionsFormatter = function (maLop, row) {
        const safeId = escapeHtml(maLop);
        const slug = row && row.biDanh ? row.biDanh : maLop;
        const isActive = row && row.trangThai === true;
        const lockIcon = isActive ? "bi-lock-fill" : "bi-unlock-fill";
        const lockTitle = isActive ? "Khóa lớp học" : "Mở khóa lớp học";
        const lockBtnCls = isActive ? "btn-outline-danger" : "btn-outline-success";

        return '<div class="d-inline-flex gap-1">' +
            '<a href="/courses/room/detail/' + encodeURIComponent(slug) + '" class="btn btn-sm btn-outline-secondary" title="Xem lớp học"><i class="bi bi-eye-fill"></i></a>' +
            '<button type="button" class="btn btn-sm ' + lockBtnCls + ' btn-admin-lock-room" data-malop="' + safeId + '" data-active="' + (isActive ? "true" : "false") + '" title="' + lockTitle + '"><i class="bi ' + lockIcon + '"></i></button>' +
            "</div>";
    };

    // ==================== 5. BÁO CÁO VI PHẠM ====================

    window.dhtAdminReportActionsFormatter = function (maBaoCao, row) {
        const safeBc = escapeHtml(maBaoCao);
        const safeMaNd = escapeHtml(row && row.maNd ? row.maNd : "");
        const safeChiMuc = escapeHtml(row && row.chiMuc ? row.chiMuc : "");

        return '<div class="d-inline-flex gap-1">' +
            '<button type="button" class="btn btn-sm btn-outline-primary btn-admin-open-noti" data-mand="' + safeMaNd + '" data-chimuc="' + safeChiMuc + '" title="Gửi thông báo phản hồi / cảnh cáo"><i class="bi bi-bell-fill"></i></button>' +
            '<button type="button" class="btn btn-sm btn-outline-danger btn-admin-remove-report" data-mabaocao="' + safeBc + '" title="Xóa báo cáo đã xử lý"><i class="bi bi-trash-fill"></i></button>' +
            "</div>";
    };

    // ==================== EVENT DELEGATION ====================

    document.addEventListener("change", function (e) {
        if (e.target.id === "filterUserRole" || e.target.id === "filterUserStatus") {
            refreshTable("#adminUsersTable");
        } else if (e.target.id === "filterApproveStatus") {
            refreshTable("#adminApproveTable");
        } else if (e.target.id === "filterGiveMoneyStatus") {
            refreshTable("#adminGiveMoneyTable");
        } else if (e.target.id === "filterRoomStatus") {
            refreshTable("#adminRoomsTable");
        }
    });

    document.addEventListener("click", async function (e) {
        const lockUserBtn = e.target.closest(".btn-admin-lock-user");
        if (lockUserBtn) {
            const maNd = lockUserBtn.getAttribute("data-mand");
            const isActive = lockUserBtn.getAttribute("data-active") === "true";
            if (!confirm((isActive ? "Khóa" : "Mở khóa") + " tài khoản " + maNd + "?")) return;
            const res = await postForm("/admin/user/LockUser", { MaNd: maNd });
            showAlert(res.data.message || "Đã cập nhật trạng thái tài khoản.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) refreshTable("#adminUsersTable");
            return;
        }

        const approveTeacherBtn = e.target.closest(".btn-admin-approve-teacher");
        if (approveTeacherBtn) {
            const maNd = approveTeacherBtn.getAttribute("data-mand");
            const name = approveTeacherBtn.getAttribute("data-name");
            if (!confirm("Phê duyệt " + name + " (" + maNd + ") trở thành Giáo viên?")) return;
            const res = await postForm("/admin/user/setApprove", { MaNd: maNd, Approve: "true" });
            showAlert(res.data.message || "Đã phê duyệt.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) refreshTable("#adminApproveTable");
            return;
        }

        const rejectTeacherBtn = e.target.closest(".btn-admin-reject-teacher");
        if (rejectTeacherBtn) {
            const idEl = document.getElementById("rejectTeacherMaNd");
            const nameEl = document.getElementById("rejectTeacherName");
            const reasonEl = document.getElementById("rejectTeacherReason");
            if (idEl) idEl.value = rejectTeacherBtn.getAttribute("data-mand") || "";
            if (nameEl) nameEl.textContent = rejectTeacherBtn.getAttribute("data-name") || "";
            if (reasonEl) reasonEl.value = "";
            const modalEl = document.getElementById("rejectTeacherModal");
            if (modalEl && typeof bootstrap !== "undefined") bootstrap.Modal.getOrCreateInstance(modalEl).show();
            return;
        }

        const approveMoneyBtn = e.target.closest(".btn-admin-approve-money");
        if (approveMoneyBtn) {
            const maNd = approveMoneyBtn.getAttribute("data-mand");
            const time = approveMoneyBtn.getAttribute("data-time");
            const name = approveMoneyBtn.getAttribute("data-name");
            const amt = approveMoneyBtn.getAttribute("data-amount");
            if (!confirm("Xác nhận đã chuyển " + amt + " cho " + name + "?")) return;
            const res = await postForm("/admin/user/setGiveMoney", { MaNd: maNd, ThoiGian: time, Approve: "true" });
            showAlert(res.data.message || "Đã xác nhận chuyển tiền.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) refreshTable("#adminGiveMoneyTable");
            return;
        }

        const rejectMoneyBtn = e.target.closest(".btn-admin-reject-money");
        if (rejectMoneyBtn) {
            const idEl = document.getElementById("rejectWithdrawMaNd");
            const timeEl = document.getElementById("rejectWithdrawTime");
            const userEl = document.getElementById("rejectWithdrawUser");
            const amtEl = document.getElementById("rejectWithdrawAmount");
            const reasonEl = document.getElementById("rejectWithdrawReason");
            if (idEl) idEl.value = rejectMoneyBtn.getAttribute("data-mand") || "";
            if (timeEl) timeEl.value = rejectMoneyBtn.getAttribute("data-time") || "";
            if (userEl) userEl.textContent = rejectMoneyBtn.getAttribute("data-name") || "";
            if (amtEl) amtEl.textContent = rejectMoneyBtn.getAttribute("data-amount") || "";
            if (reasonEl) reasonEl.value = "";
            const modalEl = document.getElementById("rejectWithdrawModal");
            if (modalEl && typeof bootstrap !== "undefined") bootstrap.Modal.getOrCreateInstance(modalEl).show();
            return;
        }

        const lockRoomBtn = e.target.closest(".btn-admin-lock-room");
        if (lockRoomBtn) {
            const maLop = lockRoomBtn.getAttribute("data-malop");
            const isActive = lockRoomBtn.getAttribute("data-active") === "true";
            if (!confirm((isActive ? "Khóa" : "Mở khóa") + " lớp học " + maLop + "?")) return;
            const res = await postForm("/admin/room/LockRoom", { MaLop: maLop });
            showAlert(res.data.message || "Đã cập nhật trạng thái lớp học.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) refreshTable("#adminRoomsTable");
            return;
        }

        const openNotiBtn = e.target.closest(".btn-admin-open-noti");
        if (openNotiBtn) {
            const idEl = document.getElementById("sendNotiMaNd");
            const titleEl = document.getElementById("sendNotiTitle");
            const bodyEl = document.getElementById("sendNotiBody");
            const linkEl = document.getElementById("sendNotiLink");
            const chiMuc = openNotiBtn.getAttribute("data-chimuc") || "";
            if (idEl) idEl.value = openNotiBtn.getAttribute("data-mand") || "";
            if (titleEl) titleEl.value = "Phản hồi báo cáo vi phạm";
            if (bodyEl) bodyEl.value = chiMuc ? ("Quản trị viên đã tiếp nhận và xử lý báo cáo liên quan đến: " + chiMuc + ".") : "";
            if (linkEl) linkEl.value = chiMuc.startsWith("/") ? chiMuc : "/user/notification/Detail";
            const modalEl = document.getElementById("adminSendNotiModal");
            if (modalEl && typeof bootstrap !== "undefined") bootstrap.Modal.getOrCreateInstance(modalEl).show();
            return;
        }

        const removeReportBtn = e.target.closest(".btn-admin-remove-report");
        if (removeReportBtn) {
            const maBc = removeReportBtn.getAttribute("data-mabaocao");
            if (!confirm("Xóa báo cáo vi phạm " + maBc + "?")) return;
            const res = await postForm("/admin/room/removeReport", { MaBaoCao: maBc });
            showAlert(res.data.message || "Đã xóa báo cáo.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) refreshTable("#adminReportsTable");
        }
    });

    // Modal form submissions
    const frmRejectTeacher = document.getElementById("frmRejectTeacher");
    if (frmRejectTeacher) {
        frmRejectTeacher.addEventListener("submit", async function (e) {
            e.preventDefault();
            const maNd = document.getElementById("rejectTeacherMaNd").value;
            const reason = document.getElementById("rejectTeacherReason").value.trim();
            const res = await postForm("/admin/user/setApprove", { MaNd: maNd, Approve: "false", GhiChu: reason });
            showAlert(res.data.message || "Đã xử lý.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) {
                bootstrap.Modal.getOrCreateInstance(document.getElementById("rejectTeacherModal")).hide();
                refreshTable("#adminApproveTable");
            }
        });
    }

    const frmRejectWithdraw = document.getElementById("frmRejectWithdraw");
    if (frmRejectWithdraw) {
        frmRejectWithdraw.addEventListener("submit", async function (e) {
            e.preventDefault();
            const maNd = document.getElementById("rejectWithdrawMaNd").value;
            const time = document.getElementById("rejectWithdrawTime").value;
            const reason = document.getElementById("rejectWithdrawReason").value.trim();
            const res = await postForm("/admin/user/setGiveMoney", { MaNd: maNd, ThoiGian: time, Approve: "false", GhiChu: reason });
            showAlert(res.data.message || "Đã xử lý.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) {
                bootstrap.Modal.getOrCreateInstance(document.getElementById("rejectWithdrawModal")).hide();
                refreshTable("#adminGiveMoneyTable");
            }
        });
    }

    const frmAdminSendNoti = document.getElementById("frmAdminSendNoti");
    if (frmAdminSendNoti) {
        frmAdminSendNoti.addEventListener("submit", async function (e) {
            e.preventDefault();
            const maNd = document.getElementById("sendNotiMaNd").value.trim();
            const tieuDe = document.getElementById("sendNotiTitle").value.trim();
            const noiDung = document.getElementById("sendNotiBody").value.trim();
            const lienKet = document.getElementById("sendNotiLink").value.trim();
            const res = await postForm("/admin/room/sendNoti", { MaNd: maNd, TieuDe: tieuDe, NoiDung: noiDung, LienKet: lienKet });
            showAlert(res.data.message || "Đã gửi thông báo.", res.ok && res.data.success ? "success" : "danger");
            if (res.ok && res.data.success) {
                bootstrap.Modal.getOrCreateInstance(document.getElementById("adminSendNotiModal")).hide();
            }
        });
    }
})();

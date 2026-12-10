(function () {
    "use strict";

    function getAntiForgeryToken() {
        const input = document.querySelector('#profileAntiforgeryForm input[name="__RequestVerificationToken"]')
            || document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : "";
    }

    function showBannerAlert(message, type) {
        const box = document.getElementById("profileLiveAlert");
        if (!box) return;
        box.className = "alert alert-" + (type || "info") + " shadow-sm";
        box.textContent = message;
        box.classList.remove("d-none");
    }

    function showFeedback(el, message, type) {
        if (!el) return;
        el.className = "alert alert-" + (type || "info") + " small py-2 px-3 mt-3 mb-0";
        el.textContent = message;
        el.classList.remove("d-none");
    }

    // 1. Thích / Bỏ thích trang cá nhân (ThichTrang)
    const likeBtn = document.querySelector("[data-like-profile]");
    if (likeBtn) {
        likeBtn.addEventListener("click", async function () {
            const targetMaNd = likeBtn.getAttribute("data-like-profile");
            if (!targetMaNd) return;

            likeBtn.disabled = true;
            try {
                const body = new URLSearchParams();
                body.append("targetMaNd", targetMaNd);
                body.append("__RequestVerificationToken", getAntiForgeryToken());

                const res = await fetch("/profile/toggleLike", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    body: body.toString()
                });
                const data = await res.json();
                if (res.ok && data.success) {
                    const isLiked = !!data.liked;
                    likeBtn.setAttribute("data-liked", isLiked ? "true" : "false");
                    likeBtn.classList.toggle("btn-danger", isLiked);
                    likeBtn.classList.toggle("btn-light", !isLiked);
                    likeBtn.title = isLiked ? "Bỏ yêu thích trang cá nhân" : "Yêu thích trang cá nhân";

                    const icon = likeBtn.querySelector("i");
                    if (icon) {
                        icon.className = "bi " + (isLiked ? "bi-heart-fill" : "bi-heart") + " me-1";
                    }
                    const label = likeBtn.querySelector(".like-btn-label");
                    if (label) {
                        label.textContent = isLiked ? "Đã yêu thích" : "Yêu thích";
                    }

                    const countEl = document.getElementById("statLikeCount");
                    if (countEl && typeof data.tongLuotThich === "number") {
                        countEl.textContent = String(data.tongLuotThich);
                    }
                    const recentEl = document.getElementById("statLikeRecentText");
                    if (recentEl && typeof data.luotThichTuanNay === "number") {
                        recentEl.textContent = data.luotThichTuanNay + " lượt yêu thích gần đây";
                    }
                } else {
                    showBannerAlert(data.message || "Không thể cập nhật trạng thái yêu thích.", "warning");
                }
            } catch {
                showBannerAlert("Lỗi kết nối máy chủ khi yêu thích trang cá nhân.", "danger");
            } finally {
                likeBtn.disabled = false;
            }
        });
    }

    // 2. Xem trước & tải lên Ảnh đại diện (/profile/setAvt) và Ảnh bìa (/profile/setBg)
    function wireImageUpload(inputId, previewId, formId, feedbackId, targetImgId, modalId) {
        const fileInput = document.getElementById(inputId);
        const previewImg = document.getElementById(previewId);
        const form = document.getElementById(formId);
        const feedback = document.getElementById(feedbackId);

        if (fileInput && previewImg) {
            fileInput.addEventListener("change", function () {
                const file = fileInput.files && fileInput.files[0];
                if (!file) return;
                const reader = new FileReader();
                reader.onload = function (e) {
                    if (e.target && e.target.result) {
                        previewImg.src = e.target.result;
                    }
                };
                reader.readAsDataURL(file);
            });
        }

        if (form) {
            form.addEventListener("submit", async function (e) {
                e.preventDefault();
                const submitBtn = form.querySelector('button[type="submit"]');
                if (submitBtn) submitBtn.disabled = true;

                try {
                    const formData = new FormData(form);
                    const res = await fetch(form.action, {
                        method: "POST",
                        headers: { "X-Requested-With": "XMLHttpRequest" },
                        body: formData
                    });
                    const data = await res.json();
                    if (res.ok && data.success) {
                        const targetImg = document.getElementById(targetImgId);
                        if (targetImg && data.url) {
                            targetImg.src = data.url + "?v=" + Date.now();
                        }
                        showBannerAlert(data.message || "Cập nhật ảnh thành công!", "success");
                        const modalEl = document.getElementById(modalId);
                        if (modalEl && typeof bootstrap !== "undefined") {
                            bootstrap.Modal.getOrCreateInstance(modalEl).hide();
                        }
                    } else {
                        showFeedback(feedback, data.message || "Tải ảnh thất bại.", "danger");
                    }
                } catch {
                    showFeedback(feedback, "Lỗi kết nối khi tải ảnh lên máy chủ.", "danger");
                } finally {
                    if (submitBtn) submitBtn.disabled = false;
                }
            });
        }
    }

    wireImageUpload("avtFileInput", "avtPreviewImg", "frmChangeAvt", "avtUploadFeedback", "profileAvatarImg", "changeAvtModal");
    wireImageUpload("bgFileInput", "bgPreviewImg", "frmChangeBg", "bgUploadFeedback", "profileCoverImg", "changeBgModal");

    // 3. Đổi mật khẩu (/account/changePass)
    const changePassForm = document.getElementById("frmChangePassword");
    if (changePassForm) {
        changePassForm.addEventListener("submit", async function (e) {
            e.preventDefault();
            const feedback = document.getElementById("changePassFeedback");
            const submitBtn = changePassForm.querySelector('button[type="submit"]');
            if (submitBtn) submitBtn.disabled = true;

            try {
                const body = new URLSearchParams(new FormData(changePassForm));
                const res = await fetch(changePassForm.action, {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    body: body.toString()
                });
                const data = await res.json();
                if (res.ok && data.success) {
                    showFeedback(feedback, data.message || "Đổi mật khẩu thành công.", "success");
                    changePassForm.reset();
                } else {
                    showFeedback(feedback, data.message || "Không thể đổi mật khẩu.", "danger");
                }
            } catch {
                showFeedback(feedback, "Lỗi kết nối khi đổi mật khẩu.", "danger");
            } finally {
                if (submitBtn) submitBtn.disabled = false;
            }
        });
    }

    // 4. Luồng Học sinh đăng ký làm Giáo viên (PheDuyet)
    const teacherFeedback = document.getElementById("teacherRegisFeedback");
    const panelNone = document.getElementById("teacherStateNone");
    const panelPending = document.getElementById("teacherStatePending");
    const panelRejected = document.getElementById("teacherStateRejected");
    const panelApproved = document.getElementById("teacherStateApproved");
    const pendingDateEl = document.getElementById("teacherPendingDate");
    const reasonBox = document.getElementById("teacherRejectionReasonBox");

    function switchTeacherState(state, ngayDangKy) {
        if (panelNone) panelNone.classList.toggle("d-none", state !== -1);
        if (panelPending) panelPending.classList.toggle("d-none", state !== 0);
        if (panelApproved) panelApproved.classList.toggle("d-none", state !== 1);
        if (panelRejected) panelRejected.classList.toggle("d-none", state !== 2);
        if (pendingDateEl && ngayDangKy) pendingDateEl.textContent = ngayDangKy;
    }

    async function submitTeacherRegistration() {
        const noteInput = document.getElementById("teacherRegisNote");
        const body = new URLSearchParams();
        body.append("ghiChu", noteInput ? noteInput.value : "");
        body.append("__RequestVerificationToken", getAntiForgeryToken());

        try {
            const res = await fetch("/profile/regisTeacher", {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded",
                    "X-Requested-With": "XMLHttpRequest"
                },
                body: body.toString()
            });
            const data = await res.json();
            if (res.ok && data.success) {
                switchTeacherState(0, data.ngayDangKy);
                showFeedback(teacherFeedback, data.message, "success");
            } else {
                showFeedback(teacherFeedback, data.message || "Không thể gửi yêu cầu.", "warning");
            }
        } catch {
            showFeedback(teacherFeedback, "Lỗi kết nối máy chủ.", "danger");
        }
    }

    const btnRegisTeacher = document.getElementById("btnRegisTeacher");
    if (btnRegisTeacher) btnRegisTeacher.addEventListener("click", submitTeacherRegistration);

    const btnResubmitTeacher = document.getElementById("btnResubmitTeacher");
    if (btnResubmitTeacher) btnResubmitTeacher.addEventListener("click", submitTeacherRegistration);

    const btnCancelTeacher = document.getElementById("btnCancelTeacher");
    if (btnCancelTeacher) {
        btnCancelTeacher.addEventListener("click", async function () {
            if (!confirm("Bạn có chắc chắn muốn hủy yêu cầu đăng ký làm Giáo viên đang chờ duyệt?")) return;
            const body = new URLSearchParams();
            body.append("__RequestVerificationToken", getAntiForgeryToken());
            try {
                const res = await fetch("/profile/cancelTeacher", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    body: body.toString()
                });
                const data = await res.json();
                if (res.ok && data.success) {
                    switchTeacherState(-1);
                    showFeedback(teacherFeedback, data.message, "info");
                } else {
                    showFeedback(teacherFeedback, data.message || "Không thể hủy yêu cầu.", "warning");
                }
            } catch {
                showFeedback(teacherFeedback, "Lỗi kết nối máy chủ.", "danger");
            }
        });
    }

    const btnRefreshTeacher = document.getElementById("btnRefreshTeacherState");
    if (btnRefreshTeacher) {
        btnRefreshTeacher.addEventListener("click", async function () {
            try {
                const res = await fetch("/profile/getStateTeacher", {
                    method: "POST",
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });
                const data = await res.json();
                if (res.ok && data.success) {
                    switchTeacherState(data.state, data.ngayDangKy);
                    showFeedback(teacherFeedback, "Trạng thái hiện tại: " + data.stateText, "info");
                }
            } catch {
                showFeedback(teacherFeedback, "Lỗi kết nối khi kiểm tra trạng thái.", "danger");
            }
        });
    }

    const btnViewReason = document.getElementById("btnViewReasonTeacher");
    if (btnViewReason) {
        btnViewReason.addEventListener("click", async function () {
            try {
                const res = await fetch("/profile/viewReason", {
                    method: "POST",
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });
                const data = await res.json();
                if (res.ok && data.success && reasonBox) {
                    reasonBox.textContent = "";
                    const strong = document.createElement("strong");
                    strong.textContent = "Lý do từ chối: ";
                    reasonBox.appendChild(strong);
                    reasonBox.appendChild(document.createTextNode(data.reason || ""));
                    reasonBox.classList.remove("d-none");
                } else {
                    showFeedback(teacherFeedback, data.message || "Không có lý do từ chối.", "warning");
                }
            } catch {
                showFeedback(teacherFeedback, "Lỗi kết nối khi xem lý do từ chối.", "danger");
            }
        });
    }

    // 5. Đồng bộ Ngày / Tháng / Năm -> input hidden NgaySinh trên Màn 13 (Edit)
    const dobDay = document.getElementById("dobDay");
    const dobMonth = document.getElementById("dobMonth");
    const dobYear = document.getElementById("dobYear");
    const dobHidden = document.getElementById("ngaySinhHidden");

    function syncDobValue() {
        if (!dobDay || !dobMonth || !dobYear || !dobHidden) return;
        const y = parseInt(dobYear.value, 10);
        const m = parseInt(dobMonth.value, 10);
        const maxDay = new Date(y, m, 0).getDate();
        let d = parseInt(dobDay.value, 10);
        if (d > maxDay) {
            d = maxDay;
            dobDay.value = String(d);
        }
        const mm = String(m).padStart(2, "0");
        const dd = String(d).padStart(2, "0");
        dobHidden.value = y + "-" + mm + "-" + dd;
    }

    if (dobDay && dobMonth && dobYear) {
        dobDay.addEventListener("change", syncDobValue);
        dobMonth.addEventListener("change", syncDobValue);
        dobYear.addEventListener("change", syncDobValue);
        syncDobValue();
    }
})();

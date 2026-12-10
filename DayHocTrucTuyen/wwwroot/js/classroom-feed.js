(function () {
    "use strict";

    function getAntiForgeryToken() {
        const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
        return tokenInput ? tokenInput.value : "";
    }

    async function postFormAjax(url, dataObj) {
        const formData = new FormData();
        const token = getAntiForgeryToken();
        if (token) {
            formData.append("__RequestVerificationToken", token);
        }
        Object.keys(dataObj).forEach(function (k) {
            if (dataObj[k] !== undefined && dataObj[k] !== null) {
                formData.append(k, dataObj[k]);
            }
        });

        const resp = await fetch(url, {
            method: "POST",
            headers: {
                "X-Requested-With": "XMLHttpRequest",
                "Accept": "application/json"
            },
            body: formData
        });

        let payload = null;
        try {
            payload = await resp.json();
        } catch (_) {
            // fallback nếu không phải JSON
        }

        if (resp.status === 403) {
            alert("Bạn không có quyền thực hiện thao tác này (403 Forbidden)!");
            return { ok: false, status: 403, data: payload };
        }

        return { ok: resp.ok, status: resp.status, data: payload };
    }

    // 1. Sinh mã bí danh ngẫu nhiên xxx-xxx-xxx (Màn 15 Modal & Màn 18 EditRoom)
    document.querySelectorAll("[data-gen-alias]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const target = document.querySelector(btn.getAttribute("data-gen-alias"));
            if (!target) return;
            const chars = "abcdefghijklmnopqrstuvwxyz";
            const seg = function () {
                let s = "";
                for (let i = 0; i < 3; i++) {
                    s += chars.charAt(Math.floor(Math.random() * chars.length));
                }
                return s;
            };
            target.value = seg() + "-" + seg() + "-" + seg();
        });
    });

    // 2. Xem trước ảnh bìa mới trên Màn 18 (Đổi thông tin lớp học)
    const editCoverInput = document.getElementById("editCoverFileInput");
    if (editCoverInput) {
        editCoverInput.addEventListener("change", function () {
            const nameSpan = document.getElementById("editCoverFileName");
            const previewImg = document.getElementById("editCoverPreviewImg");
            const file = editCoverInput.files && editCoverInput.files[0];
            if (!file) {
                if (nameSpan) nameSpan.textContent = "Chưa có ảnh nào được chọn";
                return;
            }
            if (nameSpan) nameSpan.textContent = file.name;
            if (previewImg) {
                const reader = new FileReader();
                reader.onload = function (ev) {
                    previewImg.src = ev.target.result;
                };
                reader.readAsDataURL(file);
            }
        });
    }

    // 3. Hiển thị tên tệp đính kèm khi soạn Bài đăng mới / Bình luận (Màn 17)
    const newPostFile = document.getElementById("newPostAttachmentInput");
    if (newPostFile) {
        newPostFile.addEventListener("change", function () {
            const label = document.getElementById("newPostAttachmentLabel");
            if (label) {
                label.textContent = (newPostFile.files && newPostFile.files[0]) ? newPostFile.files[0].name : "";
            }
        });
    }

    document.querySelectorAll(".js-comment-file-input").forEach(function (fileInput) {
        fileInput.addEventListener("change", function () {
            const form = fileInput.closest("form");
            const lbl = form ? form.querySelector(".js-comment-file-label") : null;
            if (!lbl) return;
            if (fileInput.files && fileInput.files[0]) {
                lbl.textContent = "Đính kèm: " + fileInput.files[0].name;
                lbl.classList.remove("d-none");
            } else {
                lbl.textContent = "";
                lbl.classList.add("d-none");
            }
        });
    });

    // 4. Xác nhận tham gia lớp có thu phí (Màn 16)
    const joinGuestForm = document.getElementById("joinCourseGuestForm");
    if (joinGuestForm) {
        joinGuestForm.addEventListener("submit", async function (e) {
            e.preventDefault();
            const submitBtn = joinGuestForm.querySelector('button[type="submit"]');
            const price = parseFloat(submitBtn ? (submitBtn.getAttribute("data-join-price") || "0") : "0");
            const priceLabel = submitBtn ? submitBtn.getAttribute("data-join-price-label") : "";

            if (price > 0) {
                const ok = confirm("Lớp học này có học phí " + priceLabel + " (trừ trực tiếp từ Ví của bạn). Bạn xác nhận tham gia?");
                if (!ok) return;
            }

            const idInput = joinGuestForm.querySelector('input[name="id"]');
            const res = await postFormAjax("/courses/room/setJoinRoom", { id: idInput ? idInput.value : "" });
            if (res.ok && res.data && res.data.success) {
                window.location.href = res.data.redirectUrl || window.location.href;
            } else if (res.data && res.data.message) {
                alert(res.data.message);
            }
        });
    }

    // 5. Rời lớp học
    document.querySelectorAll("[data-leave-room]").forEach(function (el) {
        el.addEventListener("click", async function (e) {
            e.preventDefault();
            if (!confirm("Bạn có chắc chắn muốn rời khỏi lớp học này không?")) return;
            const roomId = el.getAttribute("data-leave-room");
            const res = await postFormAjax("/courses/room/setLeaveRoom", { id: roomId });
            if (res.ok && res.data && res.data.success) {
                window.location.href = res.data.redirectUrl || "/courses/room";
            } else if (res.data && res.data.message) {
                alert(res.data.message);
            }
        });
    });

    // 6. Thả cảm xúc / Hủy cảm xúc bài đăng (AJAX cập nhật tại chỗ)
    document.querySelectorAll("[data-like-post]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
            const maBai = btn.getAttribute("data-like-post");
            const res = await postFormAjax("/courses/post/setLikePost", { maBai: maBai });
            if (res.ok && res.data && res.data.success) {
                const icon = btn.querySelector("i");
                const countBadge = btn.querySelector(".js-like-count");
                btn.classList.toggle("is-liked", !!res.data.liked);
                if (icon) {
                    icon.className = res.data.liked ? "bi bi-heart-fill" : "bi bi-heart";
                }
                if (countBadge) {
                    countBadge.textContent = res.data.likeCount;
                }
            } else if (res.data && res.data.message) {
                alert(res.data.message);
            }
        });
    });

    // 7. Ghim / Bỏ ghim bài viết (chỉ Chủ lớp — sai chủ lớp Server trả 403)
    document.querySelectorAll("[data-pin-post]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
            const maBai = btn.getAttribute("data-pin-post");
            const res = await postFormAjax("/courses/post/setGhim", { maBai: maBai });
            if (res.ok && res.data && res.data.success) {
                window.location.reload();
            } else if (res.data && res.data.message) {
                alert(res.data.message);
            }
        });
    });

    // 8. Khóa / Mở khóa bình luận bài đăng
    document.querySelectorAll("[data-toggle-post-lock]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
            const maBai = btn.getAttribute("data-toggle-post-lock");
            const res = await postFormAjax("/courses/post/setTrangThaiPost", { maBai: maBai });
            if (res.ok && res.data && res.data.success) {
                window.location.reload();
            } else if (res.data && res.data.message) {
                alert(res.data.message);
            }
        });
    });

    // 9. Xóa bài đăng
    document.querySelectorAll("[data-delete-post]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
            if (!confirm("Bạn có chắc chắn muốn xóa bài đăng này không?")) return;
            const maBai = btn.getAttribute("data-delete-post");
            const res = await postFormAjax("/courses/post/deletePost", { maBai: maBai });
            if (res.ok && res.data && res.data.success) {
                const card = document.getElementById("post-" + maBai);
                if (card) card.remove();
            } else if (res.data && res.data.message) {
                alert(res.data.message);
            }
        });
    });

    // 10. Xóa bình luận
    document.querySelectorAll("[data-delete-comment]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
            if (!confirm("Xóa bình luận này?")) return;
            const maBai = btn.getAttribute("data-delete-comment");
            const commentUser = btn.getAttribute("data-comment-user");
            const ticks = btn.getAttribute("data-comment-ticks");
            const res = await postFormAjax("/courses/post/deleteComment", {
                maBai: maBai,
                commentUser: commentUser,
                ticks: ticks
            });
            if (res.ok && res.data && res.data.success) {
                const row = btn.closest(".js-comment-row");
                if (row) row.remove();
            } else if (res.data && res.data.message) {
                alert(res.data.message);
            }
        });
    });

    // 11. Gắn đối tượng báo cáo động khi mở Modal Báo cáo vi phạm
    document.querySelectorAll("[data-report-target]").forEach(function (trigger) {
        trigger.addEventListener("click", function () {
            const targetVal = trigger.getAttribute("data-report-target");
            const chiMucInput = document.getElementById("reportChiMucInput");
            if (chiMucInput && targetVal) {
                chiMucInput.value = targetVal;
            }
        });
    });

    const reportForm = document.getElementById("reportViolationForm");
    if (reportForm) {
        reportForm.addEventListener("submit", async function (e) {
            e.preventDefault();
            const fd = new FormData(reportForm);
            const resp = await fetch(reportForm.action, {
                method: "POST",
                headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" },
                body: fd
            });
            const data = await resp.json().catch(function () { return null; });
            if (resp.ok && data && data.success) {
                alert(data.message);
                reportForm.querySelector('textarea[name="NoiDung"]').value = "";
                const modalEl = document.getElementById("reportViolationModal");
                if (modalEl && window.bootstrap) {
                    const inst = window.bootstrap.Modal.getInstance(modalEl);
                    if (inst) inst.hide();
                }
            } else {
                alert((data && data.message) || "Không thể gửi báo cáo vi phạm.");
            }
        });
    }

    // 12. Đánh giá lớp học qua AJAX
    const ratingForm = document.getElementById("ratingCourseForm");
    if (ratingForm) {
        ratingForm.addEventListener("submit", async function (e) {
            e.preventDefault();
            const fd = new FormData(ratingForm);
            const resp = await fetch(ratingForm.action, {
                method: "POST",
                headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" },
                body: fd
            });
            const data = await resp.json().catch(function () { return null; });
            if (resp.ok && data && data.success) {
                const badge = document.getElementById("roomAvgRatingBadge");
                if (badge) {
                    badge.innerHTML = '<i class="bi bi-star-fill me-1"></i>' +
                        Number(data.averageRating).toFixed(1) +
                        ' <span class="text-muted fw-normal">(' + data.reviewCount + ' đánh giá)</span>';
                }
                alert(data.message);
                const modalEl = document.getElementById("ratingCourseModal");
                if (modalEl && window.bootstrap) {
                    const inst = window.bootstrap.Modal.getInstance(modalEl);
                    if (inst) inst.hide();
                }
            } else {
                alert((data && data.message) || "Không thể gửi đánh giá lớp học.");
            }
        });
    }

    // 13. Thống kê bài đăng & thành viên mới trong tuần (Apache ECharts)
    let weeklyChartInstance = null;
    document.querySelectorAll("[data-room-stats]").forEach(function (el) {
        el.addEventListener("click", async function (e) {
            e.preventDefault();
            const roomId = el.getAttribute("data-room-stats");
            const resp = await fetch("/courses/room/getPostAndMemsOfWeek?id=" + encodeURIComponent(roomId), {
                headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" }
            });
            if (!resp.ok) {
                alert("Không thể tải dữ liệu thống kê lớp học.");
                return;
            }
            const data = await resp.json();
            document.getElementById("statPostsWeek").textContent = data.postsThisWeek;
            document.getElementById("statMemsWeek").textContent = data.newMembersThisWeek;
            document.getElementById("statTotalMems").textContent = data.totalMembers;
            document.getElementById("statAvgRating").textContent = Number(data.averageRating).toFixed(1) + " ★";

            const modalEl = document.getElementById("weeklyStatsModal");
            if (modalEl && window.bootstrap) {
                const modal = window.bootstrap.Modal.getOrCreateInstance(modalEl);
                modal.show();
                modalEl.addEventListener("shown.bs.modal", function renderOnce() {
                    modalEl.removeEventListener("shown.bs.modal", renderOnce);
                    const chartDom = document.getElementById("weeklyStatsChart");
                    if (chartDom && window.echarts) {
                        if (!weeklyChartInstance) {
                            weeklyChartInstance = window.echarts.init(chartDom);
                        }
                        const labels = (data.daily || []).map(function (d) { return d.date; });
                        const posts = (data.daily || []).map(function (d) { return d.posts; });
                        const mems = (data.daily || []).map(function (d) { return d.newMembers; });
                        weeklyChartInstance.setOption({
                            tooltip: { trigger: "axis" },
                            legend: { data: ["Bài đăng mới", "Học viên mới"] },
                            grid: { left: "4%", right: "4%", bottom: "6%", containLabel: true },
                            xAxis: { type: "category", data: labels },
                            yAxis: { type: "value", minInterval: 1 },
                            series: [
                                { name: "Bài đăng mới", type: "bar", data: posts, itemStyle: { color: "#fa6342" } },
                                { name: "Học viên mới", type: "line", smooth: true, data: mems, itemStyle: { color: "#008dcd" } }
                            ]
                        });
                        weeklyChartInstance.resize();
                    }
                });
            }
        });
    });
})();

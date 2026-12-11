(function () {
    "use strict";

    function getToken() {
        const inp = document.querySelector('input[name="__RequestVerificationToken"]');
        return inp ? inp.value : "";
    }

    async function postForm(url, obj) {
        const fd = new FormData();
        const tok = getToken();
        if (tok) fd.append("__RequestVerificationToken", tok);
        Object.keys(obj).forEach(function (k) {
            if (obj[k] !== undefined && obj[k] !== null) {
                fd.append(k, obj[k]);
            }
        });
        const resp = await fetch(url, {
            method: "POST",
            headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" },
            body: fd
        });
        const data = await resp.json().catch(function () { return null; });
        return { ok: resp.ok, status: resp.status, data: data };
    }

    // ==================== 1. TRANG LÀM BÀI THI (WorkExam) ====================
    const workRoot = document.getElementById("workExamRoot");
    if (workRoot) {
        const maPhong = workRoot.getAttribute("data-exam-id");
        const lanThu = workRoot.getAttribute("data-attempt");
        const totalQuestions = parseInt(workRoot.getAttribute("data-total-questions") || "0", 10);
        let remainingSec = parseInt(workRoot.getAttribute("data-remaining-seconds") || "0", 10);
        let isSubmitting = false;

        const timerEl = document.getElementById("examCountdownTimer");
        const progressText = document.getElementById("examAnsweredProgress");
        const progressBar = document.getElementById("examProgressBar");
        const submitBtn = document.getElementById("btnSubmitExam");
        const endForm = document.getElementById("examEndForm");

        function formatTimer(sec) {
            const safe = Math.max(0, sec);
            const h = Math.floor(safe / 3600);
            const m = Math.floor((safe % 3600) / 60);
            const s = safe % 60;
            const pad = function (n) { return n < 10 ? "0" + n : String(n); };
            return h > 0 ? pad(h) + ":" + pad(m) + ":" + pad(s) : pad(m) + ":" + pad(s);
        }

        function updateTimerUi() {
            if (!timerEl) return;
            timerEl.textContent = formatTimer(remainingSec);
            if (remainingSec <= 120) {
                timerEl.classList.remove("text-primary");
                timerEl.classList.add("text-danger");
            }
        }

        async function submitExamNow(autoTriggered) {
            if (isSubmitting) return;
            isSubmitting = true;
            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span>Đang nộp bài...';
            }

            const res = await postForm("/courses/exam/setEndExam", { maPhong: maPhong, lanThu: lanThu });
            if (res.ok && res.data && res.data.success) {
                if (autoTriggered) {
                    alert("Hết thời gian làm bài! Hệ thống đã tự động nộp bài của bạn.");
                }
                window.location.href = res.data.redirectUrl;
            } else if (endForm) {
                endForm.submit();
            }
        }

        updateTimerUi();
        const intervalId = setInterval(function () {
            remainingSec--;
            updateTimerUi();
            if (remainingSec <= 0) {
                clearInterval(intervalId);
                submitExamNow(true);
            }
        }, 1000);

        if (submitBtn) {
            submitBtn.addEventListener("click", function () {
                if (confirm("Bạn chắc chắn muốn nộp bài thi ngay bây giờ?")) {
                    clearInterval(intervalId);
                    submitExamNow(false);
                }
            });
        }

        // Lưu đáp án tức thời mỗi khi học viên chọn radio / checkbox
        document.querySelectorAll(".js-exam-answer-input").forEach(function (input) {
            input.addEventListener("change", async function () {
                const stt = input.getAttribute("data-stt");
                const card = document.getElementById("q-" + stt);
                if (!card) return;

                const checked = Array.from(card.querySelectorAll(".js-exam-answer-input:checked"))
                    .map(function (el) { return el.value; });

                card.querySelectorAll(".exam-option-row").forEach(function (row) {
                    const cb = row.querySelector(".js-exam-answer-input");
                    row.classList.toggle("is-selected", !!(cb && cb.checked));
                });

                const dapAnStr = checked.join(",");
                const res = await postForm("/courses/exam/setDapAnThi", {
                    MaPhong: maPhong,
                    LanThu: lanThu,
                    Stt: stt,
                    DapAn: dapAnStr
                });

                if (res.ok && res.data && res.data.success) {
                    const navCell = document.querySelector('[data-nav-stt="' + stt + '"]');
                    if (navCell) {
                        navCell.classList.toggle("is-answered", !!res.data.dapAn);
                    }
                    const ind = card.querySelector(".js-save-indicator");
                    if (ind) {
                        ind.classList.remove("d-none");
                        setTimeout(function () { ind.classList.add("d-none"); }, 1800);
                    }
                    if (progressText && progressBar && totalQuestions > 0) {
                        const ansCnt = res.data.answeredCount || 0;
                        progressText.textContent = ansCnt + " / " + totalQuestions;
                        progressBar.style.width = Math.round(ansCnt * 100 / totalQuestions) + "%";
                    }
                } else if (res.data && res.data.expired) {
                    clearInterval(intervalId);
                    submitExamNow(true);
                }
            });
        });
    }

    // ==================== 2. TRANG QUẢN LÝ ĐỀ (Manage) ====================
    const manageRoot = document.getElementById("examManageRoot");
    if (manageRoot) {
        const modalEl = document.getElementById("questionModal");
        const form = document.getElementById("questionModalForm");
        const titleEl = document.getElementById("questionModalLabel");
        const sttInput = document.getElementById("questSttInput");
        const stemInput = document.getElementById("questStemInput");
        const optA = document.getElementById("questOptA");
        const optB = document.getElementById("questOptB");
        const optC = document.getElementById("questOptC");
        const optD = document.getElementById("questOptD");
        const ansInput = document.getElementById("questAnswerInput");
        const solInput = document.getElementById("questSolutionInput");

        const btnAdd = document.getElementById("btnOpenAddQuestion");
        if (btnAdd && modalEl && form) {
            btnAdd.addEventListener("click", function () {
                form.action = "/courses/exam/createQuest";
                if (titleEl) titleEl.textContent = "Thêm câu hỏi mới";
                if (sttInput) sttInput.value = "0";
                if (stemInput) stemInput.value = "";
                if (optA) optA.value = "";
                if (optB) optB.value = "";
                if (optC) optC.value = "";
                if (optD) optD.value = "";
                if (ansInput) ansInput.value = "";
                if (solInput) solInput.value = "";
                window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
            });
        }

        document.querySelectorAll("[data-edit-quest]").forEach(function (btn) {
            btn.addEventListener("click", async function () {
                const stt = btn.getAttribute("data-edit-quest");
                const maPhong = btn.getAttribute("data-exam-id");
                const res = await postForm("/courses/exam/getQuestEdit", { maPhong: maPhong, stt: stt });
                if (!res.ok || !res.data || !res.data.success) {
                    alert("Không thể tải dữ liệu câu hỏi.");
                    return;
                }
                form.action = "/courses/exam/editQuest";
                if (titleEl) titleEl.textContent = "Chỉnh sửa câu hỏi số " + res.data.stt;
                if (sttInput) sttInput.value = res.data.stt;
                if (stemInput) stemInput.value = res.data.stem || "";
                if (optA) optA.value = res.data.optionA || "";
                if (optB) optB.value = res.data.optionB || "";
                if (optC) optC.value = res.data.optionC || "";
                if (optD) optD.value = res.data.optionD || "";
                if (ansInput) ansInput.value = res.data.dapAn || "";
                if (solInput) solInput.value = res.data.loiGiai || "";
                window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
            });
        });

        document.querySelectorAll("[data-delete-quest]").forEach(function (btn) {
            btn.addEventListener("click", async function () {
                const stt = btn.getAttribute("data-delete-quest");
                const maPhong = btn.getAttribute("data-exam-id");
                if (!confirm("Bạn có chắc muốn xóa câu hỏi số " + stt + " khỏi đề thi?")) return;
                const res = await postForm("/courses/exam/deleteQuest", { maPhong: maPhong, stt: stt });
                if (res.ok && res.data && res.data.success) {
                    window.location.reload();
                } else {
                    alert((res.data && res.data.message) || "Không thể xóa câu hỏi.");
                }
            });
        });
    }

    // ==================== 3. BẢNG ĐIỂM & CẤM THI (PointBoard) ====================
    document.querySelectorAll("[data-open-ban-modal]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const maNd = btn.getAttribute("data-open-ban-modal");
            const name = btn.getAttribute("data-student-name");
            const inp = document.getElementById("banStudentMaNd");
            const lbl = document.getElementById("banStudentNameLabel");
            const modalEl = document.getElementById("banStudentModal");
            if (inp) inp.value = maNd;
            if (lbl) lbl.textContent = name;
            if (modalEl && window.bootstrap) {
                window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
            }
        });
    });

    document.querySelectorAll("[data-unban-student]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
            if (!confirm("Gỡ lệnh cấm thi cho học viên này?")) return;
            const maNd = btn.getAttribute("data-unban-student");
            const maPhong = btn.getAttribute("data-exam-id");
            const res = await postForm("/courses/exam/setBanned", { MaPhong: maPhong, MaNd: maNd });
            if (res.ok && res.data && res.data.success) {
                window.location.reload();
            } else {
                alert((res.data && res.data.message) || "Không thể gỡ lệnh cấm thi.");
            }
        });
    });
})();

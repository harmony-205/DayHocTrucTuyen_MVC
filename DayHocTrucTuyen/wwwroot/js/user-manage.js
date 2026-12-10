(function () {
    "use strict";

    // Formatter cho cột biến động số tiền trên Bootstrap Table
    window.dhtTransAmountFormatter = function (value, row) {
        const css = row && row.thuVao ? "text-success fw-bold" : "text-danger fw-bold";
        const span = document.createElement("span");
        span.className = css;
        span.textContent = value || "";
        return span.outerHTML;
    };

    // 1. Khởi tạo biểu đồ ECharts 12 tháng (Thu vào vs Chi ra)
    const chartContainer = document.getElementById("transHistoryChart");
    const yearSelect = document.getElementById("transYearSelect");
    const totalInBadge = document.getElementById("chartTotalInBadge");
    const totalOutBadge = document.getElementById("chartTotalOutBadge");
    let chartInstance = null;

    async function loadTransChart(year) {
        if (!chartContainer || typeof echarts === "undefined") return;
        if (!chartInstance) {
            chartInstance = echarts.init(chartContainer);
            window.addEventListener("resize", function () {
                if (chartInstance) chartInstance.resize();
            });
        }

        try {
            const res = await fetch("/user/manage/getTransHisOfYear?year=" + encodeURIComponent(year));
            if (!res.ok) return;
            const data = await res.json();

            if (totalInBadge && data.tongThuFormatted) {
                totalInBadge.textContent = "Thu: " + data.tongThuFormatted;
            }
            if (totalOutBadge && data.tongChiFormatted) {
                totalOutBadge.textContent = "Chi: " + data.tongChiFormatted;
            }

            chartInstance.setOption({
                tooltip: { trigger: "axis" },
                legend: { data: ["Thu vào", "Chi ra"], bottom: 0 },
                grid: { left: "3%", right: "4%", top: "10%", bottom: "14%", containLabel: true },
                xAxis: {
                    type: "category",
                    boundaryGap: false,
                    data: data.labels || []
                },
                yAxis: {
                    type: "value",
                    axisLabel: {
                        formatter: function (v) {
                            return v >= 1000 ? (v / 1000) + "k" : v;
                        }
                    }
                },
                series: [
                    {
                        name: "Thu vào",
                        type: "line",
                        smooth: true,
                        data: data.thuVao || [],
                        itemStyle: { color: "#22c55e" },
                        areaStyle: { color: "rgba(34, 197, 94, 0.14)" }
                    },
                    {
                        name: "Chi ra",
                        type: "line",
                        smooth: true,
                        data: data.chiRa || [],
                        itemStyle: { color: "#fa6342" },
                        areaStyle: { color: "rgba(250, 99, 66, 0.12)" }
                    }
                ]
            });
        } catch {
            // Bỏ qua lỗi mạng tạm thời
        }
    }

    if (yearSelect) {
        loadTransChart(yearSelect.value);
        yearSelect.addEventListener("change", function () {
            loadTransChart(yearSelect.value);
        });
    }

    // 2. Chọn nhanh mệnh giá nạp MoMo
    const depositInput = document.getElementById("depositAmountInput");
    document.querySelectorAll(".deposit-preset-btn").forEach(function (btn) {
        btn.addEventListener("click", function () {
            if (depositInput) {
                depositInput.value = btn.getAttribute("data-amount") || "50000";
            }
        });
    });

    // 3. Gửi yêu cầu rút tiền (/user/vi/ycRutTien) qua AJAX
    const withdrawForm = document.getElementById("frmWithdrawRequest");
    if (withdrawForm) {
        withdrawForm.addEventListener("submit", async function (e) {
            e.preventDefault();
            const feedback = document.getElementById("withdrawFeedback");
            const submitBtn = withdrawForm.querySelector('button[type="submit"]');
            if (submitBtn) submitBtn.disabled = true;

            try {
                const body = new URLSearchParams(new FormData(withdrawForm));
                const res = await fetch(withdrawForm.action, {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    body: body.toString()
                });
                const data = await res.json();
                if (res.ok && data.success) {
                    const liveAlert = document.getElementById("manageLiveAlert");
                    if (liveAlert) {
                        liveAlert.className = "alert alert-success shadow-sm";
                        liveAlert.textContent = data.message;
                        liveAlert.classList.remove("d-none");
                    }
                    const sidebarBal = document.getElementById("sidebarWalletBalance");
                    if (sidebarBal && data.soDuFormatted) sidebarBal.textContent = data.soDuFormatted;
                    const modalBal = document.getElementById("modalWithdrawBalance");
                    if (modalBal && data.soDuFormatted) modalBal.textContent = data.soDuFormatted;

                    withdrawForm.reset();
                    const modalEl = document.getElementById("withdrawRequestModal");
                    if (modalEl && typeof bootstrap !== "undefined") {
                        bootstrap.Modal.getOrCreateInstance(modalEl).hide();
                    }
                    if (window.jQuery && window.jQuery("#transHisTable").length) {
                        window.jQuery("#transHisTable").bootstrapTable("refresh");
                    }
                    if (yearSelect) loadTransChart(yearSelect.value);
                } else if (feedback) {
                    feedback.className = "alert alert-danger small mt-3 mb-0";
                    feedback.textContent = data.message || "Không thể tạo yêu cầu rút tiền.";
                    feedback.classList.remove("d-none");
                }
            } catch {
                if (feedback) {
                    feedback.className = "alert alert-danger small mt-3 mb-0";
                    feedback.textContent = "Lỗi kết nối máy chủ.";
                    feedback.classList.remove("d-none");
                }
            } finally {
                if (submitBtn) submitBtn.disabled = false;
            }
        });
    }
})();

(function () {
    "use strict";

    function getToken() {
        const el = document.querySelector('#notiAntiforgeryForm input[name="__RequestVerificationToken"]');
        return el ? el.value : "";
    }

    function updateBadges(unreadCount) {
        const headerBadge = document.getElementById("unreadNotiBadge");
        if (headerBadge) {
            headerBadge.textContent = String(unreadCount);
            headerBadge.classList.toggle("d-none", unreadCount <= 0);
        }
        const pill = document.getElementById("notiUnreadCounterPill");
        if (pill) {
            pill.textContent = unreadCount + " chưa đọc";
            pill.classList.toggle("d-none", unreadCount <= 0);
        }
    }

    document.querySelectorAll(".notification-row").forEach(function (row) {
        row.addEventListener("click", async function (e) {
            if (row.getAttribute("data-noti-read") === "true") return;
            const maTb = row.getAttribute("data-noti-id");
            const href = row.getAttribute("href");
            if (!maTb) return;

            e.preventDefault();
            try {
                const body = new URLSearchParams();
                body.append("maTb", maTb);
                body.append("__RequestVerificationToken", getToken());

                const res = await fetch("/user/notification/setDaXemThongBao", {
                    method: "POST",
                    headers: { "Content-Type": "application/x-www-form-urlencoded" },
                    body: body.toString()
                });
                if (res.ok) {
                    const data = await res.json();
                    row.setAttribute("data-noti-read", "true");
                    row.classList.remove("bg-primary-subtle", "bg-opacity-10");
                    const dot = row.querySelector(".noti-unread-dot");
                    if (dot) dot.remove();
                    if (typeof data.unreadCount === "number") updateBadges(data.unreadCount);
                }
            } catch {
                // ignore
            } finally {
                if (href && href !== "/user/notification/Detail") {
                    window.location.href = href;
                }
            }
        });
    });

    const markAllBtn = document.getElementById("btnMarkAllRead");
    if (markAllBtn) {
        markAllBtn.addEventListener("click", async function () {
            markAllBtn.disabled = true;
            try {
                const body = new URLSearchParams();
                body.append("__RequestVerificationToken", getToken());

                const res = await fetch("/user/notification/setXemTatCaThongBao", {
                    method: "POST",
                    headers: { "Content-Type": "application/x-www-form-urlencoded" },
                    body: body.toString()
                });
                if (res.ok) {
                    document.querySelectorAll(".notification-row").forEach(function (row) {
                        row.setAttribute("data-noti-read", "true");
                        row.classList.remove("bg-primary-subtle", "bg-opacity-10");
                        const dot = row.querySelector(".noti-unread-dot");
                        if (dot) dot.remove();
                    });
                    updateBadges(0);
                    markAllBtn.classList.add("d-none");
                }
            } finally {
                markAllBtn.disabled = false;
            }
        });
    }
})();

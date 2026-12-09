(function () {
    "use strict";

    if (typeof signalR === "undefined") return;

    const hubElement = document.getElementById("appHeaderRoot");
    if (!hubElement || hubElement.dataset.authenticated !== "true") return;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/models/ChatHub")
        .withAutomaticReconnect()
        .build();

    connection.on("UserOnlineStateChanged", function (userId, isOnline) {
        document.querySelectorAll(`[data-online-user="${userId}"]`).forEach(function (dot) {
            dot.classList.toggle("is-online", !!isOnline);
        });
    });

    connection.on("ReceiveMessage", function (senderMaNd, noiDung, timestamp) {
        const badge = document.getElementById("unreadMsgBadge");
        if (badge) {
            const current = parseInt(badge.textContent || "0", 10) || 0;
            badge.textContent = String(current + 1);
            badge.classList.remove("d-none");
        }
        window.dispatchEvent(new CustomEvent("dht:message-received", {
            detail: { senderMaNd, noiDung, timestamp }
        }));
    });

    connection.start().catch(function (err) {
        console.warn("SignalR ChatHub connection deferred:", err);
    });

    window.dhtChatConnection = connection;
})();

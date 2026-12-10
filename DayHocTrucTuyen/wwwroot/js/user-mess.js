(function () {
    "use strict";

    const root = document.getElementById("chatAppRoot");
    if (!root) return;

    let activePeerId = root.getAttribute("data-selected-peer") || "";
    let currentOffset = 0;
    const pageLimit = 25;

    const msgContainer = document.getElementById("chatMessagesContainer");
    const loadMoreWrap = document.getElementById("chatLoadMoreWrap");
    const loadMoreBtn = document.getElementById("btnLoadMoreMessages");
    const sendForm = document.getElementById("chatSendForm");
    const msgInput = document.getElementById("chatMessageInput");
    const sendBtn = document.getElementById("chatSendBtn");
    const peerAvatar = document.getElementById("chatPeerAvatar");
    const peerOnlineDot = document.getElementById("chatPeerOnlineDot");
    const peerName = document.getElementById("chatPeerName");
    const peerStatus = document.getElementById("chatPeerStatusText");
    const peerProfileLink = document.getElementById("chatPeerProfileLink");
    const searchInput = document.getElementById("chatContactSearch");

    function getToken() {
        const el = document.querySelector('#chatAntiforgeryForm input[name="__RequestVerificationToken"]');
        return el ? el.value : "";
    }

    function updateHeaderBadge(total) {
        const badge = document.getElementById("unreadMsgBadge");
        if (!badge) return;
        badge.textContent = String(total);
        badge.classList.toggle("d-none", total <= 0);
    }

    function createMessageBubble(isMine, noiDung, thoiGian) {
        const row = document.createElement("div");
        row.className = "d-flex flex-column " + (isMine ? "align-items-end" : "align-items-start");

        const bubble = document.createElement("div");
        bubble.className = "px-3 py-2 rounded-3 shadow-sm small " + (isMine ? "bg-primary text-white" : "bg-white text-dark border");
        bubble.style.maxWidth = "75%";
        bubble.style.whiteSpace = "pre-wrap";
        bubble.style.wordBreak = "break-word";
        bubble.textContent = noiDung || "";

        const meta = document.createElement("div");
        meta.className = "text-muted mt-1";
        meta.style.fontSize = "0.72rem";
        meta.textContent = thoiGian || "";

        row.appendChild(bubble);
        row.appendChild(meta);
        return row;
    }

    async function loadConversation(peerId, appendOlder) {
        if (!peerId) return;
        activePeerId = peerId;
        if (!appendOlder) currentOffset = 0;

        document.querySelectorAll(".chat-peer-item").forEach(function (btn) {
            const matched = btn.getAttribute("data-peer-id") === peerId;
            btn.classList.toggle("bg-primary-subtle", matched);
            btn.classList.toggle("bg-opacity-25", matched);
            if (matched) {
                const badge = btn.querySelector(".peer-unread-badge");
                if (badge) {
                    badge.textContent = "0";
                    badge.classList.add("d-none");
                }
            }
        });

        try {
            const body = new URLSearchParams();
            body.append("peerMaNd", peerId);
            body.append("offset", String(currentOffset));
            body.append("limit", String(pageLimit));

            const res = await fetch("/user/mess/getTinNhanTuUser", {
                method: "POST",
                headers: { "Content-Type": "application/x-www-form-urlencoded" },
                body: body.toString()
            });
            if (!res.ok) return;
            const data = await res.json();
            if (!data.success) return;

            if (data.peer) {
                if (peerAvatar) peerAvatar.src = data.peer.avatarUrl || "/images/default-avatar.svg";
                if (peerName) peerName.textContent = data.peer.hoTen || peerId;
                if (peerOnlineDot) {
                    peerOnlineDot.setAttribute("data-online-user", data.peer.maNd);
                    peerOnlineDot.classList.toggle("is-online", !!data.peer.isOnline);
                }
                if (peerStatus) {
                    peerStatus.textContent = (data.peer.isOnline ? "Đang trực tuyến" : "Ngoại tuyến") + " • " + (data.peer.tenVaiTro || "");
                }
                if (peerProfileLink) {
                    peerProfileLink.href = "/profile/info/" + encodeURIComponent(data.peer.maNd);
                    peerProfileLink.classList.remove("d-none");
                }
            }

            if (msgInput) msgInput.disabled = false;
            if (sendBtn) sendBtn.disabled = false;
            if (typeof data.unreadTotal === "number") updateHeaderBadge(data.unreadTotal);

            const messages = data.messages || [];
            if (!appendOlder) {
                msgContainer.textContent = "";
                if (messages.length === 0) {
                    const empty = document.createElement("div");
                    empty.className = "m-auto text-center text-muted small";
                    empty.textContent = "Chưa có tin nhắn nào. Hãy gửi lời chào đầu tiên!";
                    msgContainer.appendChild(empty);
                } else {
                    messages.forEach(function (m) {
                        msgContainer.appendChild(createMessageBubble(m.isMine, m.noiDung, m.thoiGian));
                    });
                    msgContainer.scrollTop = msgContainer.scrollHeight;
                }
            } else {
                const fragment = document.createDocumentFragment();
                messages.forEach(function (m) {
                    fragment.appendChild(createMessageBubble(m.isMine, m.noiDung, m.thoiGian));
                });
                msgContainer.prepend(fragment);
            }

            currentOffset += messages.length;
            if (loadMoreWrap) loadMoreWrap.classList.toggle("d-none", !data.hasMore);
        } catch {
            // ignore network error
        }
    }

    document.querySelectorAll(".chat-peer-item").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const peerId = btn.getAttribute("data-peer-id");
            if (peerId) loadConversation(peerId, false);
        });
    });

    if (loadMoreBtn) {
        loadMoreBtn.addEventListener("click", function () {
            if (activePeerId) loadConversation(activePeerId, true);
        });
    }

    if (sendForm) {
        sendForm.addEventListener("submit", async function (e) {
            e.preventDefault();
            if (!activePeerId || !msgInput) return;
            const content = msgInput.value.trim();
            if (!content) return;

            sendBtn.disabled = true;
            try {
                const body = new URLSearchParams();
                body.append("receiverMaNd", activePeerId);
                body.append("noiDung", content);
                body.append("__RequestVerificationToken", getToken());

                const res = await fetch("/user/mess/sendNewTinNhan", {
                    method: "POST",
                    headers: { "Content-Type": "application/x-www-form-urlencoded" },
                    body: body.toString()
                });
                const data = await res.json();
                if (res.ok && data.success && data.message) {
                    if (msgContainer.firstElementChild && msgContainer.firstElementChild.classList.contains("m-auto")) {
                        msgContainer.textContent = "";
                    }
                    msgContainer.appendChild(createMessageBubble(true, data.message.noiDung, data.message.thoiGian));
                    msgContainer.scrollTop = msgContainer.scrollHeight;
                    msgInput.value = "";
                    currentOffset += 1;

                    // Đẩy real-time qua SignalR ChatHub (/models/ChatHub)
                    if (window.dhtChatConnection && window.dhtChatConnection.state === "Connected") {
                        window.dhtChatConnection.invoke("SendToUser", activePeerId, content).catch(function () { });
                    }
                }
            } finally {
                sendBtn.disabled = false;
                msgInput.focus();
            }
        });
    }

    // Lắng nghe tin nhắn thời gian thực từ chat-signalr.js
    window.addEventListener("dht:message-received", function (e) {
        const detail = e.detail;
        if (!detail) return;
        if (detail.senderMaNd === activePeerId) {
            if (msgContainer.firstElementChild && msgContainer.firstElementChild.classList.contains("m-auto")) {
                msgContainer.textContent = "";
            }
            msgContainer.appendChild(createMessageBubble(false, detail.noiDung, detail.timestamp));
            msgContainer.scrollTop = msgContainer.scrollHeight;
            currentOffset += 1;
        }
    });

    // Tìm kiếm thành viên trong sidebar
    if (searchInput) {
        searchInput.addEventListener("input", function () {
            const kw = searchInput.value.trim().toLowerCase();
            document.querySelectorAll(".chat-peer-item").forEach(function (btn) {
                const name = (btn.getAttribute("data-peer-name") || "").toLowerCase();
                btn.classList.toggle("d-none", kw !== "" && !name.includes(kw));
            });
        });
    }

    const markAllBtn = document.getElementById("btnMarkAllMessagesRead");
    if (markAllBtn) {
        markAllBtn.addEventListener("click", async function () {
            const res = await fetch("/user/mess/setXemTatCaTinNhan", { method: "POST" });
            if (res.ok) {
                document.querySelectorAll(".peer-unread-badge").forEach(function (b) {
                    b.textContent = "0";
                    b.classList.add("d-none");
                });
                updateHeaderBadge(0);
            }
        });
    }

    if (activePeerId) {
        loadConversation(activePeerId, false);
    }
})();

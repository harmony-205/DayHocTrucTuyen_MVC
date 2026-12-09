(function () {
    "use strict";

    // 1. Ẩn hiệu ứng tải trang (Loading animation)
    window.addEventListener("load", function () {
        const loader = document.getElementById("pageLoader");
        if (loader) {
            loader.classList.add("is-hidden");
        }
    });

    // 2. Nút cuộn lên đầu trang (Scroll To Top Button)
    const scrollBtn = document.getElementById("scrollToTopBtn");
    if (scrollBtn) {
        window.addEventListener("scroll", function () {
            if (window.scrollY > 240) {
                scrollBtn.classList.add("show");
            } else {
                scrollBtn.classList.remove("show");
            }
        });

        scrollBtn.addEventListener("click", function () {
            window.scrollTo({ top: 0, behavior: "smooth" });
        });
    }

    // 3. Hỗ trợ tìm kiếm bằng giọng nói (Voice Search Button — Màn 6 & Màn 15)
    document.querySelectorAll("[data-voice-target]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const targetSelector = btn.getAttribute("data-voice-target");
            const input = document.querySelector(targetSelector);
            const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
            if (!SpeechRecognition || !input) {
                alert("Trình duyệt hiện tại không hỗ trợ nhận diện giọng nói.");
                return;
            }
            const recognition = new SpeechRecognition();
            recognition.lang = "vi-VN";
            recognition.interimResults = false;
            recognition.onresult = function (event) {
                const transcript = event.results[0][0].transcript;
                input.value = transcript;
                input.dispatchEvent(new Event("input", { bubbles: true }));
                if (input.form) {
                    input.form.requestSubmit();
                }
            };
            recognition.start();
        });
    });

    // 4. Sao chép liên kết chia sẻ lớp học
    document.querySelectorAll("[data-copy-link]").forEach(function (el) {
        el.addEventListener("click", function (e) {
            e.preventDefault();
            const url = el.getAttribute("data-copy-link") || window.location.href;
            navigator.clipboard.writeText(url).then(function () {
                alert("Đã sao chép liên kết lớp học vào bộ nhớ tạm!");
            });
        });
    });
})();

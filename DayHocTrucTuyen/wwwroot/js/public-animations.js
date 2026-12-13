(function () {
    "use strict";

    const prefersReducedMotion =
        window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    function formatNumberVi(value) {
        return Math.round(value).toLocaleString("vi-VN");
    }

    function markRevealDone(el) {
        el.classList.add("is-reveal-done");
        el.style.removeProperty("--reveal-delay");
    }

    function revealImmediately(el) {
        el.classList.add("is-revealed", "is-reveal-done");
    }

    function revealWithTransition(el) {
        if (el.classList.contains("is-revealed")) return;

        const delayMs = parseInt(el.getAttribute("data-reveal-delay") || "0", 10);
        if (!Number.isNaN(delayMs) && delayMs > 0) {
            el.style.setProperty("--reveal-delay", delayMs + "ms");
        }

        el.classList.add("is-revealed");

        const fallbackMs = (Number.isNaN(delayMs) ? 0 : delayMs) + 750;
        let finished = false;
        const onFinish = function () {
            if (finished) return;
            finished = true;
            el.removeEventListener("transitionend", onTransitionEnd);
            markRevealDone(el);
        };
        const onTransitionEnd = function (evt) {
            if (evt.target === el && (evt.propertyName === "opacity" || evt.propertyName === "transform")) {
                onFinish();
            }
        };

        el.addEventListener("transitionend", onTransitionEnd);
        window.setTimeout(onFinish, fallbackMs);
    }

    function animateCounter(el) {
        if (el.dataset.countAnimated === "1") return;
        el.dataset.countAnimated = "1";

        const rawTarget = el.getAttribute("data-count-target") ?? el.textContent ?? "0";
        const target = parseInt(String(rawTarget).replace(/[^\d-]/g, ""), 10);
        if (Number.isNaN(target) || target <= 0) {
            el.textContent = formatNumberVi(Number.isNaN(target) ? 0 : target);
            return;
        }

        if (prefersReducedMotion || typeof window.requestAnimationFrame !== "function") {
            el.textContent = formatNumberVi(target);
            return;
        }

        const customDuration = parseInt(el.getAttribute("data-count-duration") || "", 10);
        const duration = !Number.isNaN(customDuration) && customDuration > 0
            ? customDuration
            : Math.min(1400, Math.max(800, target * 30));

        const startCounting = function () {
            const startTime = performance.now();
            el.textContent = "0";

            function step(now) {
                const elapsed = now - startTime;
                const progress = Math.min(1, elapsed / duration);
                // Ease-out cubic: tăng nhanh lúc đầu và chậm dần mượt mà về cuối
                const eased = 1 - Math.pow(1 - progress, 3);
                const current = eased * target;

                el.textContent = formatNumberVi(current);

                if (progress < 1) {
                    window.requestAnimationFrame(step);
                } else {
                    el.textContent = formatNumberVi(target);
                }
            }

            window.requestAnimationFrame(step);
        };

        const parentReveal = el.closest("[data-reveal-delay]");
        const staggerDelay = parentReveal
            ? Math.min(300, Math.max(0, parseInt(parentReveal.getAttribute("data-reveal-delay") || "0", 10) || 0))
            : 0;

        if (staggerDelay > 0) {
            el.textContent = "0";
            window.setTimeout(startCounting, staggerDelay);
        } else {
            startCounting();
        }
    }

    let revealObserver = null;
    let counterObserver = null;

    function ensureObservers() {
        if (prefersReducedMotion || typeof window.IntersectionObserver !== "function") {
            return;
        }

        if (!revealObserver) {
            revealObserver = new IntersectionObserver(
                function (entries) {
                    entries.forEach(function (entry) {
                        if (!entry.isIntersecting) return;
                        revealWithTransition(entry.target);
                        revealObserver.unobserve(entry.target);
                    });
                },
                {
                    threshold: 0.08,
                    rootMargin: "0px 0px -24px 0px"
                }
            );
        }

        if (!counterObserver) {
            counterObserver = new IntersectionObserver(
                function (entries) {
                    entries.forEach(function (entry) {
                        if (!entry.isIntersecting) return;
                        animateCounter(entry.target);
                        counterObserver.unobserve(entry.target);
                    });
                },
                {
                    threshold: 0.25,
                    rootMargin: "0px 0px -20px 0px"
                }
            );
        }
    }

    function observeRevealElements(root) {
        const container = root || document;
        const elements = [];

        if (container instanceof Element && container.hasAttribute("data-reveal")) {
            elements.push(container);
        }
        container.querySelectorAll("[data-reveal]").forEach(function (el) {
            elements.push(el);
        });

        if (elements.length === 0) return;

        if (prefersReducedMotion || typeof window.IntersectionObserver !== "function") {
            elements.forEach(revealImmediately);
            return;
        }

        ensureObservers();
        elements.forEach(function (el) {
            if (el.classList.contains("is-revealed")) return;
            revealObserver.observe(el);
        });
    }

    function observeCounters(root) {
        const container = root || document;
        const counters = container.querySelectorAll("[data-count-up]");
        if (counters.length === 0) return;

        if (prefersReducedMotion || typeof window.IntersectionObserver !== "function") {
            counters.forEach(function (el) {
                const rawTarget = el.getAttribute("data-count-target") ?? el.textContent ?? "0";
                const target = parseInt(String(rawTarget).replace(/[^\d-]/g, ""), 10);
                el.textContent = formatNumberVi(Number.isNaN(target) ? 0 : target);
            });
            return;
        }

        ensureObservers();
        counters.forEach(function (el) {
            if (el.dataset.countAnimated === "1") return;
            // Đặt tạm về 0 trước khi khối số liệu cuộn vào khung nhìn để chạy tăng dần rõ ràng
            el.textContent = "0";
            counterObserver.observe(el);
        });
    }

    function revealRemainingAtBottom() {
        const doc = document.documentElement;
        if (window.innerHeight + window.scrollY < doc.scrollHeight - 28) return;

        document.querySelectorAll("[data-reveal]:not(.is-revealed)").forEach(function (el) {
            revealWithTransition(el);
            if (revealObserver) revealObserver.unobserve(el);
        });
        document.querySelectorAll("[data-count-up]").forEach(function (el) {
            if (el.dataset.countAnimated === "1") return;
            animateCounter(el);
            if (counterObserver) counterObserver.unobserve(el);
        });
    }

    function initPublicAnimations() {
        if (!prefersReducedMotion && typeof window.IntersectionObserver === "function") {
            document.documentElement.classList.add("js-reveal-ready");
        }
        observeRevealElements(document);
        observeCounters(document);
        window.addEventListener("scroll", revealRemainingAtBottom, { passive: true });
    }

    // Cho phép các trang động (VD: nút "Xem thêm khóa học" AJAX) kích hoạt hiệu ứng cho thẻ mới thêm
    window.dhtObservePublicReveals = function (root) {
        observeRevealElements(root);
        observeCounters(root);
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initPublicAnimations);
    } else {
        initPublicAnimations();
    }
})();

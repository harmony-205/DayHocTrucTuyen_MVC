(function () {
    "use strict";

    // 1. Kiểm tra Email trùng theo thời gian thực (/account/ktEmail) ở trang Đăng ký
    const regEmailInput = document.getElementById("regEmailInput");
    const emailFeedback = document.getElementById("regEmailFeedback");
    let emailCheckTimer = null;

    if (regEmailInput && emailFeedback) {
        regEmailInput.addEventListener("input", function () {
            clearTimeout(emailCheckTimer);
            const email = regEmailInput.value.trim();
            if (!email || !email.includes("@")) {
                emailFeedback.textContent = "";
                emailFeedback.className = "form-text";
                return;
            }
            emailCheckTimer = setTimeout(async function () {
                try {
                    const res = await fetch("/account/ktEmail?email=" + encodeURIComponent(email));
                    if (!res.ok) return;
                    const data = await res.json();
                    if (data.exists) {
                        emailFeedback.textContent = "Email này đã được đăng ký trên hệ thống.";
                        emailFeedback.className = "form-text text-danger fw-semibold";
                        regEmailInput.classList.add("is-invalid");
                    } else {
                        emailFeedback.textContent = "Email hợp lệ, có thể sử dụng.";
                        emailFeedback.className = "form-text text-success";
                        regEmailInput.classList.remove("is-invalid");
                    }
                } catch {
                    // ignore network transient errors
                }
            }, 350);
        });
    }

    // 2. Đăng nhập Google OAuth 2.0 (với Dev Fallback rõ ràng khi chưa điền ClientId thật)
    const googleBtn = document.getElementById("btnGoogleLogin");
    const socialAlertBox = document.getElementById("socialLoginAlert");

    function showSocialAlert(htmlMessage, type) {
        if (!socialAlertBox) {
            alert(htmlMessage.replace(/<[^>]+>/g, ""));
            return;
        }
        socialAlertBox.className = "alert alert-" + (type || "warning") + " small py-2 px-3 mt-3 mb-0 text-start";
        socialAlertBox.innerHTML = htmlMessage;
        socialAlertBox.classList.remove("d-none");
    }

    if (googleBtn) {
        googleBtn.addEventListener("click", function (e) {
            e.preventDefault();
            const isConfigured = googleBtn.dataset.configured === "true";
            const clientId = googleBtn.dataset.clientId || "";
            const returnUrl = googleBtn.dataset.returnUrl || "";

            if (!isConfigured || !clientId) {
                showSocialAlert(
                    "<strong>Chưa cấu hình Google OAuth ClientId (Chế độ Development):</strong><br/>" +
                    "Mở file <code>appsettings.json</code> và điền khóa thật vào mục <code>GoogleAuth:ClientId</code> " +
                    "(lấy từ Google Cloud Console → OAuth 2.0 Client IDs) để kích hoạt đăng nhập bằng tài khoản Google.",
                    "info"
                );
                return;
            }

            if (typeof google === "undefined" || !google.accounts || !google.accounts.oauth2) {
                showSocialAlert("Không tải được thư viện Google Identity Services. Vui lòng kiểm tra kết nối mạng.", "danger");
                return;
            }

            const tokenClient = google.accounts.oauth2.initTokenClient({
                client_id: clientId,
                scope: "openid email profile",
                callback: async function (tokenResponse) {
                    if (!tokenResponse || !tokenResponse.access_token) {
                        showSocialAlert("Xác thực Google bị hủy hoặc không hợp lệ.", "warning");
                        return;
                    }
                    try {
                        // Chỉ gửi accessToken lên Server; Server sẽ tự xác minh aud + userinfo trực tiếp với Google
                        const formData = new URLSearchParams();
                        formData.append("accessToken", tokenResponse.access_token);
                        if (returnUrl) formData.append("returnUrl", returnUrl);

                        const loginRes = await fetch("/account/loginWithGoogle", {
                            method: "POST",
                            headers: { "Content-Type": "application/x-www-form-urlencoded" },
                            body: formData.toString()
                        });
                        const result = await loginRes.json();
                        if (loginRes.ok && result.success) {
                            window.location.href = result.redirectUrl || "/";
                        } else {
                            showSocialAlert(result.message || "Đăng nhập Google thất bại.", "danger");
                        }
                    } catch (err) {
                        showSocialAlert("Lỗi kết nối khi đăng nhập Google: " + err.message, "danger");
                    }
                }
            });

            tokenClient.requestAccessToken({ prompt: "select_account" });
        });
    }

    const fbBtn = document.getElementById("btnFacebookLogin");
    if (fbBtn) {
        fbBtn.addEventListener("click", function (e) {
            e.preventDefault();
            showSocialAlert(
                "Tính năng đăng nhập nhanh hỗ trợ chuẩn qua <strong>Google OAuth 2.0</strong> theo đặc tả hệ thống. " +
                "Vui lòng đăng nhập bằng Email/Mật khẩu hoặc Google.",
                "secondary"
            );
        });
    }
})();

// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

(function () {
    const chatRefreshIntervalMs = 15000;

    function isChatPage() {
        return window.location.pathname.toLowerCase().includes("/chat");
    }

    function hasActiveDraft() {
        const activeElement = document.activeElement;
        if (!activeElement) {
            return false;
        }

        const tagName = activeElement.tagName ? activeElement.tagName.toLowerCase() : "";
        if (tagName !== "textarea" && tagName !== "input") {
            return false;
        }

        return typeof activeElement.value === "string" && activeElement.value.trim().length > 0;
    }

    function scheduleChatRefresh() {
        if (!isChatPage()) {
            return;
        }

        window.setInterval(() => {
            if (document.visibilityState !== "visible") {
                return;
            }

            if (hasActiveDraft()) {
                return;
            }

            window.location.reload();
        }, chatRefreshIntervalMs);
    }

    document.addEventListener("DOMContentLoaded", scheduleChatRefresh);
})();

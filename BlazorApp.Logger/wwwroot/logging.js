window.logging = {
    getUserAgent: function () {
        return navigator.userAgent || "";
    },
    getScreenInfo: function () {
        return {
            width: window.innerWidth,
            height: window.innerHeight
        };
    }
};

//Global client error collector
window.logging.attachGlobalErrorHandler = function (dotNetRef) {
    window.addEventListener("error", function (e) {
        dotNetRef.invokeMethodAsync("OnClientError", {
            message: e.message || "",
            source: e.filename || "",
            lineno: e.lineno || 0,
            colno: e.colno || 0
        });
    });

    window.addEventListener("unhandledrejection", function (e) {
        const msg = e.reason && e.reason.message ? e.reason.message : ("" + e.reason);
        dotNetRef.invokeMethodAsync("OnClientError", {
            message: msg,
            source: "unhandledrejection",
            lineno: 0,
            colno: 0
        });
    });
};
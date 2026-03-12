(() => {
    const storageKey = "insight.session";
    const originalFetch = window.fetch.bind(window);

    function getSession() {
        const raw = window.localStorage.getItem(storageKey);
        if (!raw) {
            return null;
        }
        try {
            return JSON.parse(raw);
        } catch {
            window.localStorage.removeItem(storageKey);
            return null;
        }
    }

    function setSession(session) {
        window.localStorage.setItem(storageKey, JSON.stringify(session));
        updateUi();
    }

    function clearSession() {
        window.localStorage.removeItem(storageKey);
        updateUi();
    }

    function isSessionExpired(session) {
        if (!session?.expiresAtUtc) {
            return false;
        }
        const parsed = parseDateLike(session.expiresAtUtc);
        if (!parsed) {
            return false;
        }
        return parsed.getTime() <= Date.now();
    }

    function ensureValidSession() {
        const session = getSession();
        if (session && isSessionExpired(session)) {
            clearSession();
            return null;
        }
        return session;
    }

    function applyHeaders(headers) {
        const session = ensureValidSession();
        if (!session) {
            return headers;
        }
        const skipPermissionVersion = headers.get("X-Skip-Permission-Version") === "true";
        if (skipPermissionVersion) {
            headers.delete("X-Skip-Permission-Version");
        }
        if (session.apiKey) {
            headers.set("X-Auth-Key", session.apiKey);
        }
        if (session.userId) {
            headers.set("X-User-Id", session.userId);
        }
        if (Array.isArray(session.roles) && session.roles.length > 0) {
            headers.set("X-User-Roles", session.roles.join(","));
        }
        if (session.token) {
            headers.set("X-Session-Token", session.token);
        }
        if (!skipPermissionVersion && session.permissionVersion) {
            headers.set("X-Permission-Version", session.permissionVersion);
        }
        return headers;
    }

    async function logout() {
        const session = ensureValidSession();
        if (!session || !session.token) {
            clearSession();
            window.location.href = "/pages/login";
            return;
        }
        try {
            await originalFetch("/api/v1/auth/logout", {
                method: "POST",
                headers: applyHeaders(new Headers({
                    "Accept": "application/json",
                    "Content-Type": "application/json"
                })),
                body: JSON.stringify({ token: session.token })
            });
        } finally {
            clearSession();
            window.location.href = "/pages/login";
        }
    }

    async function forceLogout(userId) {
        if (!userId) {
            return;
        }
        const response = await originalFetch(`/api/v1/auth/force-logout/${encodeURIComponent(userId)}`, {
            method: "POST",
            headers: applyHeaders(new Headers({
                "Accept": "application/json",
                "Content-Type": "application/json"
            })),
            body: JSON.stringify({})
        });
        return response.json();
    }

    async function refreshPermissionVersion() {
        const session = ensureValidSession();
        if (!session?.userId) {
            return null;
        }
        const response = await originalFetch("/api/v1/permissions/refresh", {
            method: "POST",
            headers: applyHeaders(new Headers({
                "Accept": "application/json",
                "Content-Type": "application/json",
                "X-Skip-Permission-Version": "true"
            })),
            body: JSON.stringify({ userId: session.userId })
        });
        const payload = await response.json();
        if (!response.ok || !payload.success) {
            return null;
        }
        const newVersion = payload.data?.sessionVersion;
        if (newVersion) {
            setSession({ ...session, permissionVersion: newVersion });
        }
        return newVersion ?? null;
    }

    async function validateSession() {
        const session = getSession();
        if (!session?.userId) {
            return;
        }
        // 避免在登录页面进行校验
        if (window.location.pathname.toLowerCase().startsWith("/pages/login")) {
            return;
        }

        try {
            const response = await originalFetch(`/api/v1/users/${encodeURIComponent(session.userId)}`, {
                method: "GET",
                headers: applyHeaders(new Headers({
                    "Accept": "application/json"
                }))
            });

            if (response.status === 401) {
                clearSession();
                window.location.href = "/pages/login";
            }
        } catch {
            // 忽略网络错误
        }
    }

    function updateUi() {
        const session = ensureValidSession();
        const userLabel = document.getElementById("authUserLabel");
        const loginLink = document.getElementById("authLoginLink");
        const logoutButton = document.getElementById("authLogoutButton");
        if (userLabel) {
            userLabel.textContent = session?.userId ? `当前用户：${session.userId}` : "";
        }
        if (loginLink) {
            loginLink.classList.toggle("d-none", !!session?.token);
        }
        if (logoutButton) {
            logoutButton.classList.toggle("d-none", !session?.token);
        }
    }

    function parseDateLike(value) {
        if (!value) {
            return null;
        }
        const parsed = value instanceof Date ? value : new Date(value);
        if (Number.isNaN(parsed.getTime())) {
            return null;
        }
        return parsed;
    }

    function formatUtc(value, locale = undefined) {
        const parsed = parseDateLike(value);
        if (!parsed) {
            return "-";
        }
        return parsed.toLocaleString(locale);
    }

    function toUtcIso(localDateTimeValue) {
        if (!localDateTimeValue || typeof localDateTimeValue !== "string") {
            return null;
        }
        const date = new Date(localDateTimeValue);
        return date.toISOString();
    }

    async function fetchWithAuth(url, options = {}) {
        const headers = new Headers(options.headers || {});
        applyHeaders(headers);

        const config = {
            ...options,
            headers: headers
        };

        return await originalFetch(url, config);
    }

    // Expose to window
    window.InsightAuth = {
        getSession,
        setSession,
        clearSession,
        logout,
        forceLogout,
        refreshPermissionVersion,
        validateSession,
        fetchWithAuth
    };

    window.InsightTime = {
        parseDateLike,
        formatUtc,
        toUtcIso
    };

    // Initialize
    window.addEventListener("DOMContentLoaded", () => {
        updateUi();
        validateSession();

        const logoutBtn = document.getElementById("authLogoutButton");
        if (logoutBtn) {
            logoutBtn.addEventListener("click", logout);
        }
    });
})();

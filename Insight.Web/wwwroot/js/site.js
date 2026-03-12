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

    function applyHeaders(headers) {
        const session = getSession();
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
        const session = getSession();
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
        const session = getSession();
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

    function updateUi() {
        const session = getSession();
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

    window.InsightAuth = {
        getSession,
        setSession,
        clearSession,
        logout,
        forceLogout,
        refreshPermissionVersion,
        updateUi
    };

    window.fetch = async (input, init) => {
        const requestInit = init ? { ...init } : {};
        const headers = new Headers(requestInit.headers || {});
        const url = typeof input === "string" ? input : input.url;
        if (url.startsWith("/") || url.startsWith(window.location.origin)) {
            requestInit.headers = applyHeaders(headers);
        }
        const response = await originalFetch(input, requestInit);
        if (response.status !== 401 || requestInit._retry) {
            return response;
        }
        const clone = response.clone();
        let payload = null;
        try {
            payload = await clone.json();
        } catch {
            payload = null;
        }
        if (payload?.error?.message === "会话权限已失效，请刷新会话。") {
            const refreshed = await refreshPermissionVersion();
            if (refreshed) {
                const retryInit = { ...requestInit, _retry: true };
                const retryHeaders = new Headers(retryInit.headers || {});
                retryInit.headers = applyHeaders(retryHeaders);
                return originalFetch(input, retryInit);
            }
        }
        return response;
    };

    document.addEventListener("DOMContentLoaded", () => {
        updateUi();
        const logoutButton = document.getElementById("authLogoutButton");
        if (logoutButton) {
            logoutButton.addEventListener("click", () => {
                logout();
            });
        }
    });
})();

// Standalone-aware API routing: calls same-origin /api/ for this service and direct ports for peers.
const host = location.hostname || "127.0.0.1";
export const SELF_SERVICE = "officer";
export const SELF_ROLE = "AgricultureOfficer";
export const SELF_FOLDER = "Officer";
const bases = {
  farmer: SELF_SERVICE === "farmer" ? "/api/" : `http://${host}:5128/api/`,
  supplier: SELF_SERVICE === "supplier" ? "/api/" : `http://${host}:5022/api/`,
  officer: SELF_SERVICE === "officer" ? "/api/" : `http://${host}:5029/api/`,
  admin: SELF_SERVICE === "admin" ? "/api/" : `http://${host}:5038/api/`,
};

export function getSession() {
  try {
    return JSON.parse(sessionStorage.getItem("agri.login")) || null;
  } catch {
    return null;
  }
}
export function setSession(login) {
  if (login) sessionStorage.setItem("agri.login", JSON.stringify(login));
  else sessionStorage.removeItem("agri.login");
}
export function dashboardUrl(user) {
  // Restrict dashboard navigation strictly to the role owned by this standalone service.
  if (user?.role !== SELF_ROLE) return "/HTML/Account/login.html";
  return `/HTML/${SELF_FOLDER}/dashboard.html`;
}
export async function apiRequest(service, path, method = "GET", data) {
  const headers = { Accept: "application/json" };
  const login = getSession();
  if (login) headers.Authorization = "Bearer " + login.token;
  if (data !== undefined) headers["Content-Type"] = "application/json";
  let response;
  try {
    response = await fetch(bases[service] + path, {
      method,
      headers,
      body: data === undefined ? undefined : JSON.stringify(data),
    });
  } catch {
    throw Error(
      `Cannot reach ${service} service. Check that it is running.`,
    );
  }
  if (response.status === 204) return null;
  const result = await response.json().catch(() => null);
  if (!response.ok) {
    if (response.status === 401 && service === SELF_SERVICE && login && !path.endsWith("/login")) {
      setSession(null);
      if (isMemberPage()) location.replace(loginUrl() + "&expired=1");
    }
    if (response.status === 429)
      throw Error("Too many attempts. Wait one minute, then try again.");
    throw Error(
      result?.message ||
        `Request failed (${response.status}). Refresh and try again.`,
    );
  }
  return result;
}

export function isMemberPage() {
  return new RegExp(`^\\/(?:pages|HTML)\\/${SELF_FOLDER}\\/`, "i").test(
    location.pathname,
  );
}
export function loginUrl() {
  return (
    "/HTML/Account/login.html?next=" + encodeURIComponent(location.pathname)
  );
}
export function afterLogin(user) {
  if (user?.role !== SELF_ROLE) return "/HTML/Account/login.html";
  const next = new URLSearchParams(location.search).get("next") || "";
  const match = next.match(
    /^\/HTML\/(Admin|Officer|Supplier|Farmer)\/[a-z-]+\.html$/i,
  );
  return match && match[1].toLowerCase() === SELF_FOLDER.toLowerCase()
    ? next
    : dashboardUrl(user);
}

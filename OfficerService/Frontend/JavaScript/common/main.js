// Shared display helpers, public pages and dashboard navigation. Role-specific actions stay in the four role files.
import {
  apiRequest,
  getSession,
  setSession,
  dashboardUrl,
  loginUrl,
  afterLogin,
  SELF_SERVICE,
  SELF_ROLE,
  SELF_FOLDER,
} from "./api.js";
const authPrefix = (svc) => (svc === "admin" ? "auth" : `${svc}auth`);
import { esc, bindForm, notice, validateReset } from "./validation.js";
export const $ = (selector) => document.querySelector(selector);
export const number = (value) =>
  Number(value || 0).toLocaleString("en-LK", { maximumFractionDigits: 2 });
export const money = (value) => "LKR " + number(value);
export const date = (value) =>
  value
    ? new Date(String(value).slice(0, 10) + "T12:00:00Z").toLocaleDateString(
        "en-GB",
        {
          day: "numeric",
          month: "short",
          year: "numeric",
          timeZone: "Asia/Colombo",
        },
      )
    : "-";
export const today = (days = 0) =>
  new Date(Date.now() + 19800000 + days * 86400000).toISOString().slice(0, 10);
export const empty = (message) => `<p class="empty">${esc(message)}</p>`;
export const tag = (value) => {
  const v = String(value || "");
  const no = ["Rejected", "OfficerRejected", "Inactive", "Not approved"].includes(v);
  const warn = [
    "Awaiting quotations", "In review", "Processing", "Pending",
    "Dispatched", "InTransit", "In transit", "Submitted",
    "QuotationsReceived", "UnderOfficerReview", "Not selected", "NotSelected"
  ].includes(v);
  return `<span class="tag ${no ? "no" : warn ? "warn" : ""}">${esc(v)}</span>`;
};
export const action = (label, key, id) =>
  `<button type="button" class="light" data-action="${key}" data-id="${Number(id)}">${esc(label)}</button>`;
export function readFileAsBase64(file) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(reader.result);
    reader.onerror = (e) => reject(e);
    reader.readAsDataURL(file);
  });
}
export function table(head, rows) {
  // Escape data at the call site; a cell can also contain an action button.
  const headings = head
    .map((label) => `<th scope="col">${esc(label)}</th>`)
    .join("");
  const body = rows.map((row) => {
    const cells = row.map(
      (value, i) => `<td data-label="${esc(head[i])}">${value}</td>`,
    );
    return "<tr>" + cells.join("") + "</tr>";
  });
  return `<div class="table-wrap"><table><thead><tr>${headings}</tr></thead><tbody>${body.join("")}</tbody></table></div>`;
}
export function requestInfo(r) {
  return `<p class="eyebrow">Request ${r.id} · ${esc(r.district)}</p><h3>${esc(r.itemName)}</h3><p class="meta">${number(r.quantity)} ${esc(r.unit)} · ${esc(r.deliveryLocation)} · Preferred ${date(r.preferredDate)}</p>`;
}
export function showAdvice(rows) {
  $("#advice-list").innerHTML = rows.length
    ? rows
        .map(
          (x) =>
            `<article class="card"><p class="eyebrow">${esc(x.district)} · ${date(x.createdAt)}</p><h3>${esc(x.title)}</h3><p>${esc(x.content)}</p><p class="meta">${esc(x.officer)} · Agriculture officer</p></article>`,
        )
        .join("")
    : empty("No recommendations for your district yet.");
}
export function openDialog(id) {
  const d = document.getElementById(id);
  d.querySelector(".error").textContent = "";
  if (!d.open) d.showModal();
}
export function bindDialogs() {
  document
    .querySelectorAll("[data-open]")
    .forEach((b) => (b.onclick = () => openDialog(b.dataset.open)));
  document
    .querySelectorAll("[data-close]")
    .forEach((b) => (b.onclick = () => b.closest("dialog").close()));
}
export function fillOptions(select, values, chosen, placeholder) {
  const options = values.map((v) => new Option(v, v, false, v === chosen));
  if (placeholder) {
    options.unshift(new Option(placeholder, "", false, !chosen));
  }
  select.replaceChildren(...options);
}
export function fillSetup(setup, user) {
  document
    .querySelectorAll("[data-unit]")
    .forEach((s) => fillOptions(s, setup.units, "kg"));
  document
    .querySelectorAll("[data-district]")
    .forEach((s) =>
      fillOptions(s, setup.districts, user?.district || "", "Select district..."),
    );
}
export function publicNav() {
  const login = getSession();
  if (login && login.user?.role !== SELF_ROLE) {
    // Discard sessions belonging to another service role so cross-service login is never reused.
    setSession(null);
    return;
  }
  if (login && $("#account-link")) {
    $("#account-link").textContent = "My dashboard";
    $("#account-link").href = dashboardUrl(login.user);
  }
}
export async function startDashboard(role, load) {
  const login = getSession();
  if (!login) {
    location.replace(loginUrl());
    return;
  }
  if (login.user?.role !== SELF_ROLE || login.user.role !== role) {
    // Never redirect to another role's dashboard inside a standalone service.
    setSession(null);
    location.replace(loginUrl());
    return;
  }
  bindDialogs();
  let ready = false;
  let lastRefreshAt = 0;
  document.querySelectorAll("[data-tab]").forEach(
    (b) =>
      (b.onclick = () => {
        document
          .querySelectorAll("[data-tab]")
          .forEach((t) => t.setAttribute("aria-pressed", String(t === b)));
        document
          .querySelectorAll("[data-panel]")
          .forEach((p) => (p.hidden = p.id !== b.dataset.tab));
        // Fetch latest cross-service updates whenever the user switches dashboard tabs.
        if (ready && !$("dialog[open]")) refresh();
      }),
  );
  // Select the linked tab immediately. A slow refresh must never undo the user’s next click.
  const initial = selectInitialSection();
  $("#sign-out").onclick = async () => {
    try {
      await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/logout`, "POST", {});
    } catch {}
    setSession(null);
    location.assign("/");
  };
  let loading = false;
  async function refresh() {
    if (loading) return;
    loading = true;
    if ($("#refresh")) $("#refresh").disabled = true;
    try {
      await load();
      lastRefreshAt = Date.now();
      if ($("#notice").classList.contains("bad")) notice("");
    } catch (e) {
      notice(e.message, true);
    } finally {
      loading = false;
      if ($("#refresh")) $("#refresh").disabled = false;
    }
  }
  if ($("#refresh")) $("#refresh").onclick = refresh;
  try {
    const user = await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/session`);
    const avatarHtml = user.profilePicture
      ? `<img src="${esc(user.profilePicture)}" alt="" class="nav-avatar" /> `
      : "";
    $("#identity").innerHTML = avatarHtml + esc(user.name) + " · " + esc(user.district) + " district";
    const profileLink = $("#nav-profile-link");
    if (profileLink) {
      profileLink.href = `/HTML/${SELF_FOLDER}/profile.html`;
    }
    fillSetup(await apiRequest(SELF_SERVICE, "setup"), user);
    if (
      initial?.[1] &&
      $(`[data-tab="${initial[0]}"]`)?.getAttribute("aria-pressed") ===
        "true" &&
      !$("dialog[open]")
    )
      openDialog(initial[1]);
    await refresh();
    ready = true;
    // Sync immediately when returning from another browser tab or window, plus periodic background polling.
    const refreshOnReturn = () => {
      if (
        !document.hidden &&
        !$("dialog[open]") &&
        Date.now() - lastRefreshAt > 1500
      ) {
        refresh();
      }
    };
    document.addEventListener("visibilitychange", refreshOnReturn);
    window.addEventListener("focus", refreshOnReturn);
    setInterval(() => {
      if (!document.hidden && !$("dialog[open]")) refresh();
    }, 30000);
  } catch (e) {
    notice(e.message, true);
  }
}

export function viewKey() {
  return location.pathname.split("/").slice(-2).join("/").toLowerCase();
}
// A subpage is a second entry into the existing tab or dialog, not a copied dashboard.
function selectInitialSection() {
  const views = {
    "admin/manage-users.html": ["accounts"],
    "admin/reports.html": ["overview"],
    "admin/transactions.html": ["transactions"],
    "farmer/products.html": ["crops"],
    "farmer/add-product.html": ["crops", "new-crop"],
    "farmer/notifications.html": ["advice"],
    "farmer/browse-suppliers.html": ["requests"],
    "farmer/orders.html": ["requests"],
    "supplier/manage-products.html": ["stock"],
    "supplier/add-product.html": ["stock", "new-stock"],
    "supplier/manage-orders.html": ["deliveries"],
    "supplier/notifications.html": ["inbox"],
    "officer/notifications.html": ["assigned"],
    "officer/verify-farmers.html": ["assigned"],
    "officer/field-reports.html": ["history"],
    "officer/compliance.html": ["compliance"],
  };
  const view = views[viewKey()];
  if (!view) return;
  document.querySelector(`[data-tab="${view[0]}"]`)?.click();
  return view;
}

// The marketplace uses the original public crop listing response.
async function startMarket() {
  let listings = [];
  function render() {
    const search = $("#search").value.trim().toLowerCase(),
      district = $("#district").value;
    const rows = listings.filter(
      (c) =>
        c.cropName.toLowerCase().includes(search) &&
        (!district || c.district === district),
    );
    $("#count").textContent =
      rows.length + (rows.length === 1 ? " listing" : " listings");
    $("#market").innerHTML = rows.length
      ? rows
          .map(
            (c) =>
              `<article class="card">${c.imageData ? `<div class="crop-card-img"><img src="${c.imageData}" alt="${esc(c.cropName)}" /></div>` : `<div class="crop-card-img placeholder-banner"><span class="crop-placeholder-icon">🌾</span></div>`}<div><p class="eyebrow">${esc(c.district)} district</p><h3>${esc(c.cropName)}</h3></div><div><p class="price">${money(c.pricePerUnit)} / ${esc(c.unit)}</p><p class="meta">${number(c.quantity)} ${esc(c.unit)} available · Harvested ${date(c.harvestDate)}</p></div><p class="grow">${esc(c.description)}</p><div class="contact"><strong>${esc(c.farmerName)}</strong><br><a href="tel:${esc(c.phone)}">Contact farmer · ${esc(c.phone)}</a></div></article>`,
          )
          .join("")
      : empty("No available crops match these filters.");
  }
  publicNav();
  let lastMarketLoadAt = 0;
  async function loadMarket() {
    listings = await apiRequest("farmer", "croplistings");
    const chosen = $("#district").value;
    const options = [
      new Option("All districts", ""),
      ...[...new Set(listings.map((c) => c.district))]
        .sort()
        .map((d) => new Option(d, d, false, d === chosen)),
    ];
    $("#district").replaceChildren(...options);
    render();
    lastMarketLoadAt = Date.now();
  }
  try {
    await loadMarket();
    $("#search").oninput = render;
    $("#district").onchange = render;
    const refreshMarketOnReturn = () => {
      if (!document.hidden && Date.now() - lastMarketLoadAt > 1500) {
        loadMarket().catch(() => {});
      }
    };
    document.addEventListener("visibilitychange", refreshMarketOnReturn);
    window.addEventListener("focus", refreshMarketOnReturn);
    setInterval(() => {
      if (!document.hidden) loadMarket().catch(() => {});
    }, 30000);
  } catch (e) {
    $("#market").textContent = "";
    notice(e.message, true);
  }
}

async function startLogin() {
  const existing = getSession();
  if (existing && existing.user?.role !== SELF_ROLE) {
    setSession(null);
  }
  async function signIn(data) {
    const login = await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/login`, "POST", {
      email: data.email,
      password: data.password,
    });
    if (!login?.user || login.user.role !== SELF_ROLE) {
      setSession(null);
      throw Error(`Only ${SELF_ROLE} accounts can sign in to this service.`);
    }
    setSession(login);
    location.assign(afterLogin(login.user));
  }
  publicNav();
  bindDialogs();
  if (new URLSearchParams(location.search).has("expired"))
    notice("Your session ended. Sign in again.");
  bindForm("login-form", async (data) => {
    try {
      await signIn(data);
    } catch (error) {
      if ($("#forgot-link")) $("#forgot-link").hidden = false;
      throw error;
    }
  });
  bindForm("register-form", async (data) => {
    await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/register`, "POST", data);
    await signIn(data);
  });
  try {
    const setup = await apiRequest(SELF_SERVICE, "setup");
    fillSetup(setup);
    if (viewKey() === "account/register.html") openDialog("register");
  } catch (e) {
    notice(e.message, true);
  }
}

// Request the signed-in account only. The role API also checks ownership.
async function startProfile(role) {
  await startDashboard(role, async () => {
    const session = getSession();
    let user;
    if (SELF_SERVICE === "admin") {
      user = await apiRequest("admin", `users/${session.user.id}`);
    } else {
      user = await apiRequest(
        SELF_SERVICE,
        `${authPrefix(SELF_SERVICE)}/profile/${session.user.id}`,
      );
    }
    const setup = await apiRequest(SELF_SERVICE, "setup").catch(() => ({ districts: [] }));
    if ($("#identity")) {
      $("#identity").textContent = `${user.name} · ${user.district} district`;
    }
    const avatarHtml = `
      <div class="profile-header-card">
        <div class="avatar-container">
          ${user.profilePicture
            ? `<img src="${esc(user.profilePicture)}" alt="Profile picture" class="profile-avatar" id="avatar-img" />`
            : `<div class="profile-avatar placeholder" id="avatar-img">${esc((user.name || "U").charAt(0).toUpperCase())}</div>`}
        </div>
        <div class="avatar-controls">
          <input type="file" id="avatar-file-input" accept="image/png,image/jpeg,image/webp,image/gif" hidden />
          <button type="button" id="btn-change-avatar">Change photo</button>
          ${user.profilePicture ? '<button type="button" id="btn-delete-avatar" class="light">Remove photo</button>' : ''}
        </div>
      </div>
    `;
    const detailsTable = table(
      ["Field", "Your details"],
      [
        ["Name", esc(user.name)],
        ["Email", esc(user.email)],
        ["Role", esc(user.role)],
        ["District", esc(user.district)],
        ["Phone", esc(user.phone)],
      ],
    );
    const editFormHtml = `
      <section class="card profile-edit-card" id="profile-edit-card" hidden>
        <div class="heading">
          <div>
            <p class="eyebrow">Account Settings</p>
            <h2>Edit profile details</h2>
          </div>
        </div>
        <form id="profile-edit-form" class="entry">
          <label>
            Full name
            <input type="text" name="name" id="profile-name" value="${esc(user.name)}" required maxlength="100" autocomplete="name" />
          </label>
          <label>
            Email address
            <input type="email" name="email" id="profile-email" value="${esc(user.email)}" required maxlength="150" autocomplete="email" />
          </label>
          <label>
            District
            <select name="district" id="profile-district" required>
              ${(setup?.districts || []).map((d) => `<option value="${esc(d)}"${d.toLowerCase() === (user.district || "").toLowerCase() ? " selected" : ""}>${esc(d)}</option>`).join("")}
            </select>
          </label>
          <label>
            Contact phone
            <input type="tel" name="phone" id="profile-phone" value="${esc(user.phone)}" required maxlength="20" autocomplete="tel" placeholder="e.g. 0771234567" />
          </label>
          <label class="wide">
            Role
            <input type="text" value="${esc(user.role)}" disabled style="background: var(--sage); color: var(--ink); cursor: not-allowed;" />
          </label>
          <div class="actions wide" style="margin-top: 16px;">
            <button type="submit" id="btn-save-profile">Save changes</button>
            <button type="button" id="btn-cancel-profile-edit" class="light">Cancel</button>
          </div>
        </form>
      </section>
    `;
    $("#profile-detail").innerHTML = avatarHtml + detailsTable +
      `<div class="profile-edit-actions"><button type="button" id="btn-edit-profile">Edit profile</button></div>` +
      editFormHtml;
    const editCard = $("#profile-edit-card");
    const editButton = $("#btn-edit-profile");
    const cancelButton = $("#btn-cancel-profile-edit");
    if (editButton && editCard) {
      editButton.onclick = () => {
        editCard.hidden = false;
        editButton.hidden = true;
        $("#profile-name")?.focus();
      };
    }
    if (cancelButton && editCard && editButton) {
      cancelButton.onclick = () => {
        profileForm.reset();
        editCard.hidden = true;
        editButton.hidden = false;
      };
    }
    const fileInput = $("#avatar-file-input");
    const changeBtn = $("#btn-change-avatar");
    const deleteBtn = $("#btn-delete-avatar");
    if (changeBtn && fileInput) {
      changeBtn.onclick = () => fileInput.click();
      fileInput.onchange = async () => {
        const file = fileInput.files?.[0];
        if (!file) return;
        if (file.size > 5 * 1024 * 1024) {
          notice("Image must be smaller than 5MB.", true);
          return;
        }
        try {
          const base64 = await readFileAsBase64(file);
          if (SELF_SERVICE === "admin") {
            await apiRequest("admin", `users/${session.user.id}/profile-picture`, "PATCH", { data: base64 });
          } else {
            await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/profile/${session.user.id}/picture`, "PATCH", { data: base64 });
          }
          notice("Profile picture updated.");
          const updatedUser = await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/session`);
          const curSession = getSession();
          if (curSession) {
            curSession.user.profilePicture = updatedUser.profilePicture;
            setSession(curSession);
          }
          await startProfile(role);
        } catch (e) {
          notice(e.message, true);
        }
      };
    }
    if (deleteBtn) {
      deleteBtn.onclick = async () => {
        try {
          if (SELF_SERVICE === "admin") {
            await apiRequest("admin", `users/${session.user.id}/profile-picture`, "DELETE");
          } else {
            await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/profile/${session.user.id}/picture`, "DELETE");
          }
          notice("Profile picture removed.");
          const curSession = getSession();
          if (curSession) {
            delete curSession.user.profilePicture;
            setSession(curSession);
          }
          await startProfile(role);
        } catch (e) {
          notice(e.message, true);
        }
      };
    }
    const profileForm = $("#profile-edit-form");
    if (profileForm) {
      profileForm.onsubmit = async (e) => {
        e.preventDefault();
        const fd = new FormData(profileForm);
        const name = fd.get("name")?.toString().trim();
        const email = fd.get("email")?.toString().trim();
        const district = fd.get("district")?.toString().trim();
        const phone = fd.get("phone")?.toString().trim();

        if (!name) {
          notice("Please enter your name.", true);
          return;
        }
        if (!email) {
          notice("Please enter your email address.", true);
          return;
        }
        if (!district) {
          notice("Please select your district.", true);
          return;
        }
        if (!phone) {
          notice("Please enter your contact phone number.", true);
          return;
        }

        try {
          const updated = SELF_SERVICE === "admin"
            ? await apiRequest("admin", `users/${session.user.id}`, "PUT", {
                name,
                email,
                district,
                phone,
                role: user.role,
              })
            : await apiRequest(SELF_SERVICE, `${authPrefix(SELF_SERVICE)}/profile/${session.user.id}`, "PUT", {
                name,
                email,
                district,
                phone,
                password: "",
              });

          const curSession = getSession();
          if (curSession && curSession.user) {
            curSession.user.name = updated.name;
            curSession.user.email = updated.email;
            curSession.user.district = updated.district;
            curSession.user.phone = updated.phone;
            if (updated.token) {
              curSession.token = updated.token;
            }
            setSession(curSession);
          }

          notice("Profile details updated successfully.");
          await startProfile(role);
        } catch (err) {
          notice(err.message, true);
        }
      };
    }
  });
}
async function startContacts() {
  publicNav();
  const crops = await apiRequest("farmer", "croplistings");
  $("#contact-list").innerHTML = crops.length
    ? crops
        .map(
          (c) =>
            `<article class="card">${c.imageData ? `<div class="crop-card-img"><img src="${c.imageData}" alt="${esc(c.cropName)}" /></div>` : `<div class="crop-card-img placeholder-banner"><span class="crop-placeholder-icon">🌾</span></div>`}<h2>${esc(c.cropName)}</h2><p>${esc(c.farmerName)} · ${esc(c.district)}</p><a href="tel:${esc(c.phone)}">Contact farmer · ${esc(c.phone)}</a></article>`,
        )
        .join("")
    : empty("No public harvest contacts are available yet.");
}
// The public side never displays a reset code. Only an administrator gets the second form.
async function startRecovery() {
  publicNav();
  bindForm("forgot-form", async (v, f) => {
    await apiRequest("admin", "auth/recovery/request", "POST", {
      email: v.email,
    });
    f.reset();
    notice(
      "If the account is eligible, its request is recorded. Contact your administrator in person.",
    );
  });
  if (getSession()?.user.role !== "Administrator") return;
  async function pending() {
    const rows = await apiRequest("admin", "auth/recovery/pending");
    const form = $("#issue-form");
    form.elements.userId.replaceChildren(
      ...rows.map((r) => new Option(r.name + " · " + r.email, r.id)),
    );
    if (!rows.length)
      form.elements.userId.add(new Option("No pending requests", ""));
    form.dataset.empty = String(!rows.length);
    form.querySelector("[type=submit]").disabled = !rows.length;
  }
  await pending();
  $("#recovery-desk").hidden = false;
  bindForm(
    "issue-form",
    async (v, f) => {
      $("#issued-label").hidden = true;
      $("#issued-code").value = "";
      const result = await apiRequest("admin", "auth/recovery/issue", "POST", {
        userId: Number(v.userId),
        password: v.password,
        verified: f.elements.verified.checked,
      });
      f.reset();
      $("#issued-code").value = result.code;
      $("#issued-label").hidden = false;
      notice("Give this code privately to the verified account holder.");
    },
    pending,
  );
}
function startReset() {
  publicNav();
  bindForm("reset-form", async (v, f) => {
    validateReset(v);
    await apiRequest("admin", "auth/recovery/complete", "POST", {
      email: v.email,
      code: v.code.trim(),
      newPassword: v.newPassword,
    });
    if (getSession()?.user.email.toLowerCase() === v.email.trim().toLowerCase())
      setSession(null);
    f.reset();
    notice("Password saved. Sign in again with your new password.");
  });
}
try {
  if ($("#market")) await startMarket();
  else if ($("#login-form")) await startLogin();
  else if ($("#profile-detail"))
    await startProfile(document.body.dataset.profile);
  else if ($("#contact-list")) await startContacts();
  else if ($("#forgot-form")) await startRecovery();
  else if ($("#reset-form")) startReset();
  else if ($("#account-link")) publicNav();
} catch (e) {
  notice(e.message, true);
}

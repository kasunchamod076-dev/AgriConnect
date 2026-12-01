// Admin page: read server records, display them, then submit actions to the owning service.
import { apiRequest, getSession } from "../common/api.js";
import { esc, notice, bindForm } from "../common/validation.js";
import {
  $,
  number,
  money,
  date,
  tag,
  action,
  empty,
  table,
  openDialog,
  startDashboard,
  readFileAsBase64,
} from "../common/main.js";
let accounts = [],
  adminCrops = [],
  selected,
  editingUserId,
  editingCropId,
  editCropImageData;
const roleName = (role) =>
  ({
    AgricultureOfficer: "Agriculture officer",
    Administrator: "Administrator",
  })[role] || role;
const group = document.body.dataset.accountRole;
async function load() {
  // Direct group pages ask SQL for one role. The normal dashboard still loads all accounts.
  if (!group) {
    const report = await apiRequest("admin", "reports/system");
    $("#metrics").innerHTML = report.metrics
      .map(
        (m) =>
          `<div class="metric"><small>${esc(m.label)}</small><strong>${m.label.includes("LKR") ? money(m.value) : number(m.value)}</strong></div>`,
      )
      .join("");
    $("#activity-list").innerHTML = report.events.length
      ? table(
          ["Date", "Area", "Activity", "Details"],
          report.events.map((e) => [
            date(e.at),
            esc(e.area),
            esc(e.action),
            esc(e.detail),
          ]),
        )
      : empty("No activity has been recorded.");

    const breakdownsEl = $("#breakdowns-wrap");
    if (breakdownsEl) {
      breakdownsEl.innerHTML = (report.breakdowns && report.breakdowns.length)
        ? report.breakdowns
            .map(
              (b) =>
                `<div class="metric"><small>${esc(b.category)} · ${tag(b.status)}</small><strong>${number(b.count)}</strong></div>`,
            )
            .join("")
        : empty("No status breakdowns available.");
    }

    const chartsEl = $("#charts-wrap");
    if (chartsEl && report.breakdowns) {
      const reqBreakdowns = report.breakdowns.filter((b) => b.category === "Requests" || b.category === "SupplyRequests");
      const delBreakdowns = report.breakdowns.filter((b) => b.category === "Deliveries");
      const maxReq = Math.max(...reqBreakdowns.map((b) => b.count), 1);
      const maxDel = Math.max(...delBreakdowns.map((b) => b.count), 1);

      const renderBars = (title, items, max) => `
        <div class="card" style="flex:1;min-width:280px;padding:1rem;">
          <h3 style="margin-bottom:0.75rem;">${title}</h3>
          <div style="display:flex;flex-direction:column;gap:0.5rem;">
            ${items.map((i) => {
              const pct = Math.round((i.count / max) * 100);
              return `<div>
                <div style="display:flex;justify-content:space-between;font-size:0.85rem;margin-bottom:0.2rem;">
                  <span>${esc(i.status)}</span>
                  <strong>${i.count}</strong>
                </div>
                <div style="background:var(--subtle,#e2e8f0);border-radius:4px;height:12px;overflow:hidden;">
                  <div style="width:${pct}%;background:var(--accent,#2e7d32);height:100%;border-radius:4px;"></div>
                </div>
              </div>`;
            }).join("")}
          </div>
        </div>`;

      chartsEl.innerHTML = `<div style="display:flex;gap:1.5rem;width:100%;flex-wrap:wrap;">
        ${renderBars("Supply requests by status", reqBreakdowns, maxReq)}
        ${renderBars("Deliveries by status", delBreakdowns, maxDel)}
      </div>`;
    }
  }

  if ($("#transactions-list")) {
    await loadTransactions();
  }
  accounts = await apiRequest(
    "admin",
    group ? "users?role=" + encodeURIComponent(group) : "users",
  );
  $("#account-list").innerHTML = table(
    ["Name / email", "Role", "District", "Status", "Manage"],
    accounts.map((a) => {
      const avatar = a.profilePicture
        ? `<img src="${esc(a.profilePicture)}" alt="" class="table-avatar" />`
        : `<div class="table-avatar placeholder">${esc(a.name.charAt(0).toUpperCase())}</div>`;
      const nameCol = `<div class="table-user-cell">${avatar}<div>${esc(a.name)}<br><small>${esc(a.email)}</small></div></div>`;
      const statusBtn = a.id === getSession().user.id
        ? "Your account"
        : action(a.isActive ? "Disable" : "Enable", "status", a.id);
      const editBtn = action("Edit", "edit-user", a.id);
      const photoBtns = `<div class="table-actions">${statusBtn} ${editBtn} ${action("Change photo", "change-user-photo", a.id)}${a.profilePicture ? " " + action("Delete photo", "delete-user-photo", a.id) : ""}</div>`;
      return [
        nameCol,
        esc(roleName(a.role)),
        esc(a.district),
        tag(a.isActive ? "Active" : "Inactive"),
        photoBtns,
      ];
    }),
  );

  const cropListEl = $("#admin-crop-list");
  if (cropListEl) {
    try {
      try {
        adminCrops = await apiRequest("farmer", "croplistings/all");
      } catch (innerErr) {
        // Fall back to public listings if peer FarmerService runs an older build without /all.
        if (String(innerErr?.message || "").includes("(404)")) {
          adminCrops = await apiRequest("farmer", "croplistings");
        } else {
          throw innerErr;
        }
      }
      cropListEl.innerHTML = adminCrops.length
        ? adminCrops
            .map(
              (c) =>
                `<article class="card"><div class="crop-card-header">${c.imageData ? `<div class="crop-thumbnail"><img src="${c.imageData}" alt="${esc(c.cropName)}" /></div>` : `<div class="crop-thumbnail placeholder">🌾</div>`}<div><h3>${esc(c.cropName)}</h3><p>${esc(c.farmerName)} · ${esc(c.district)} district · ${tag(c.isAvailable ? "Available" : "Closed")}</p><p class="meta">${number(c.quantity)} ${esc(c.unit)} · ${money(c.pricePerUnit)} / ${esc(c.unit)} · Harvested ${date(c.harvestDate)}</p>${c.description ? `<p>${esc(c.description)}</p>` : ""}</div></div><div class="list-actions">${action("Edit harvest", "admin-edit-crop", c.id)} ${action(c.imageData ? "Change photo" : "Add photo", "admin-change-crop-photo", c.id)}${c.imageData ? " " + action("Delete photo", "admin-delete-crop-photo", c.id) : ""} ${action("Delete harvest", "admin-delete-crop", c.id)}</div></article>`,
            )
            .join("")
        : empty("No available marketplace harvests found.");
    } catch (err) {
      adminCrops = [];
      const offline = String(err?.message || "").startsWith("Cannot reach");
      cropListEl.innerHTML = empty(
        offline
          ? "Farmer service is offline - marketplace harvests are unavailable."
          : (err?.message || "Unable to load marketplace harvests."),
      );
    }
  }
}
// Keep the selected row until the administrator confirms the change in the dialog.
$("#account-list").onclick = async (e) => {
  const b = e.target.closest("[data-action]");
  if (!b) return;
  const actionType = b.dataset.action;
  const id = Number(b.dataset.id);
  selected = accounts.find((a) => a.id === id);

  if (actionType === "status") {
    $("#account-detail").textContent =
      (selected.isActive ? "Disable " : "Enable ") +
      selected.name +
      " (" +
      selected.email +
      ")?";
    openDialog("account-status");
  } else if (actionType === "edit-user") {
    editingUserId = id;
    const f = $("#edit-user-form")?.elements;
    if (f) {
      f.name.value = selected.name || "";
      f.email.value = selected.email || "";
      f.district.value = selected.district || "";
      f.phone.value = selected.phone || "";
      f.role.value = selected.role || "Farmer";
    }
    openDialog("edit-user");
  } else if (actionType === "change-user-photo") {
    const input = document.createElement("input");
    input.type = "file";
    input.accept = "image/png,image/jpeg,image/webp,image/gif";
    input.onchange = async () => {
      const file = input.files?.[0];
      if (!file) return;
      if (file.size > 5 * 1024 * 1024) {
        notice("Photo must be smaller than 5MB.", true);
        return;
      }
      try {
        const base64 = await readFileAsBase64(file);
        await apiRequest("admin", `users/${id}/profile-picture`, "PATCH", { data: base64 });
        notice("User photo updated.");
        await load();
      } catch (err) {
        notice(err.message, true);
      }
    };
    input.click();
  } else if (actionType === "delete-user-photo") {
    try {
      await apiRequest("admin", `users/${id}/profile-picture`, "DELETE");
      notice("User photo deleted.");
      await load();
    } catch (err) {
      notice(err.message, true);
    }
  }
};

const adminCropListEl = $("#admin-crop-list");
if (adminCropListEl) {
  adminCropListEl.onclick = async (e) => {
    const b = e.target.closest("[data-action]");
    if (!b) return;
    const actionType = b.dataset.action;
    const id = Number(b.dataset.id);

    if (actionType === "admin-edit-crop") {
      editingCropId = id;
      editCropImageData = undefined;
      const crop = adminCrops.find((c) => c.id === id);
      if (crop) {
        const f = $("#edit-crop-form")?.elements;
        if (f) {
          f.cropName.value = crop.cropName || "";
          f.quantity.value = crop.quantity || "";
          f.unit.value = crop.unit || "kg";
          f.pricePerUnit.value = crop.pricePerUnit || "";
          f.harvestDate.value = String(crop.harvestDate).slice(0, 10);
          f.description.value = crop.description || "";
          f.isAvailable.value = String(crop.isAvailable);
        }
        const editImgInput = $("#edit-crop-image");
        if (editImgInput) editImgInput.value = "";
        const editPreview = $("#edit-crop-image-preview");
        const editPreviewImg = $("#edit-crop-preview-img");
        if (editPreview && editPreviewImg) {
          if (crop.imageData) {
            editPreviewImg.src = crop.imageData;
            editPreview.hidden = false;
          } else {
            editPreview.hidden = true;
          }
        }
      }
      openDialog("edit-crop");
    } else if (actionType === "admin-delete-crop") {
      if (confirm("Delete this harvest listing permanently?")) {
        try {
          await apiRequest("farmer", `croplistings/${id}`, "DELETE");
          notice("Harvest listing deleted.");
          await load();
        } catch (err) {
          notice(err.message, true);
        }
      }
    } else if (actionType === "admin-change-crop-photo") {
      const input = document.createElement("input");
      input.type = "file";
      input.accept = "image/png,image/jpeg,image/webp,image/gif";
      input.style.display = "none";
      document.body.appendChild(input);
      input.onchange = async () => {
        const file = input.files?.[0];
        input.remove();
        if (!file) return;
        if (file.size > 5 * 1024 * 1024) {
          notice("Photo must be smaller than 5MB.", true);
          return;
        }
        try {
          const base64 = await readFileAsBase64(file);
          await apiRequest("farmer", `croplistings/${id}/image`, "PATCH", { data: base64 });
          notice("Harvest photo updated.");
          await load();
        } catch (err) {
          notice(err.message, true);
        }
      };
      input.click();
    } else if (actionType === "admin-delete-crop-photo") {
      try {
        await apiRequest("farmer", `croplistings/${id}/image`, "DELETE");
        notice("Harvest photo deleted.");
        await load();
      } catch (err) {
        notice(err.message, true);
      }
    }
  };
}
if ($("#new-user-form"))
  bindForm(
    "new-user-form",
    (v) => apiRequest("admin", "users", "POST", v),
    async () => {
      $("#new-user-form").reset();
      notice("Account created.");
      await load();
    },
  );
if ($("#account-status-form"))
  bindForm(
    "account-status-form",
    () =>
      apiRequest("admin", `users/${selected.id}/status`, "PATCH", {
        active: !selected.isActive,
      }),
    async () => {
      notice("Account status updated.");
      await load();
    },
  );
if ($("#edit-user-form"))
  bindForm(
    "edit-user-form",
    (v) => apiRequest("admin", `users/${editingUserId}`, "PUT", v),
    async () => {
      notice("Account details updated.");
      await load();
    },
  );
const editCropImgInput = $("#edit-crop-image");
const editCropPreview = $("#edit-crop-image-preview");
const editCropPreviewImg = $("#edit-crop-preview-img");
const editCropPreviewRemove = $("#edit-crop-preview-remove");
if (editCropImgInput && editCropPreview && editCropPreviewImg) {
  editCropImgInput.onchange = async () => {
    const file = editCropImgInput.files?.[0];
    if (file) {
      if (file.size > 5 * 1024 * 1024) {
        notice("Photo must be smaller than 5MB.", true);
        editCropImgInput.value = "";
        return;
      }
      editCropImageData = await readFileAsBase64(file);
      editCropPreviewImg.src = editCropImageData;
      editCropPreview.hidden = false;
    }
  };
}
if (editCropPreviewRemove && editCropImgInput && editCropPreview) {
  editCropPreviewRemove.onclick = () => {
    editCropImgInput.value = "";
    editCropPreview.hidden = true;
    editCropImageData = "";
  };
}
if ($("#edit-crop-form"))
  bindForm(
    "edit-crop-form",
    (v) => {
      const payload = {
        cropName: v.cropName,
        quantity: Number(v.quantity),
        unit: v.unit,
        pricePerUnit: Number(v.pricePerUnit),
        harvestDate: v.harvestDate,
        description: v.description,
        isAvailable: v.isAvailable === "true",
      };
      if (editCropImageData !== undefined) {
        payload.imageData = editCropImageData;
      }
      return apiRequest("farmer", `croplistings/${editingCropId}`, "PUT", payload);
    },
    async () => {
      notice("Harvest listing updated.");
      await load();
    },
  );
let currentTxType = "requests";
async function loadTransactions(type = currentTxType) {
  const container = $("#transactions-list");
  if (!container) return;
  currentTxType = type;

  const reqBtn = $("#filter-all-reqs");
  const quoteBtn = $("#filter-all-quotes");
  const delBtn = $("#filter-all-deliveries");

  if (reqBtn) reqBtn.className = type === "requests" ? "" : "light";
  if (quoteBtn) quoteBtn.className = type === "quotes" ? "" : "light";
  if (delBtn) delBtn.className = type === "deliveries" ? "" : "light";

  try {
    if (type === "requests") {
      const list = await apiRequest("admin", "reports/all-requests");
      container.innerHTML = list.length
        ? table(
            ["ID", "Farmer", "Item", "Quantity", "District", "Status", "Preferred date", "Created"],
            list.map((r) => [
              `#${r.id}`,
              esc(r.farmerName),
              esc(r.itemName),
              `${number(r.quantity)} ${esc(r.unit)}`,
              esc(r.district),
              tag(r.status),
              date(r.preferredDate),
              date(r.createdAt),
            ]),
          )
        : empty("No supply requests found.");
    } else if (type === "quotes") {
      const list = await apiRequest("admin", "reports/all-quotes");
      container.innerHTML = list.length
        ? table(
            ["ID", "Request #", "Supplier", "Item", "Quantity", "Unit price", "Total", "Est. delivery", "Created"],
            list.map((q) => [
              `#${q.id}`,
              `#${q.supplyRequestId}`,
              esc(q.supplierName),
              esc(q.itemName),
              number(q.quantity),
              money(q.unitPrice),
              money(q.totalPrice),
              date(q.estimatedDelivery),
              date(q.createdAt),
            ]),
          )
        : empty("No quotations found.");
    } else if (type === "deliveries") {
      const list = await apiRequest("admin", "reports/all-deliveries");
      container.innerHTML = list.length
        ? table(
            ["Delivery #", "Request #", "Item", "Quantity", "Farmer", "Destination", "Status", "Est. delivery"],
            list.map((d) => [
              `#${d.id}`,
              `#${d.supplyRequestId}`,
              esc(d.itemName),
              number(d.quantity),
              esc(d.farmerName || "Farmer #" + d.farmerId),
              esc(d.address),
              tag(d.status),
              date(d.estimate),
            ]),
          )
        : empty("No deliveries found.");
    }
  } catch (err) {
    container.innerHTML = empty(`Failed to load transactions: ${esc(err.message)}`);
  }
}

$("#filter-all-reqs")?.addEventListener("click", () => loadTransactions("requests"));
$("#filter-all-quotes")?.addEventListener("click", () => loadTransactions("quotes"));
$("#filter-all-deliveries")?.addEventListener("click", () => loadTransactions("deliveries"));

await startDashboard("Administrator", load);

// Farmer page: read server records, display them, then submit actions to the owning service.
import { apiRequest } from "../common/api.js";
import { esc, notice, bindForm } from "../common/validation.js";
import {
  $,
  number,
  money,
  date,
  today,
  tag,
  action,
  empty,
  table,
  requestInfo,
  showAdvice,
  openDialog,
  startDashboard,
  viewKey,
  readFileAsBase64,
} from "../common/main.js";
let desk = { requests: [], crops: [] },
  selection = null,
  closing = null,
  editingCropId = null,
  editCropImageData = undefined;
async function load() {
  desk = await apiRequest("farmer", "farmerdashboard");
  let items = desk.requests;
  // These two direct URLs reuse the same cards without exposing unapproved bids.
  const orders = viewKey() === "farmer/orders.html",
    offers = viewKey() === "farmer/browse-suppliers.html";
  if (orders || offers) {
    items = items.filter((r) => (orders ? !!r.order : r.offers.length > 0));
    $("#requests h2").textContent = orders
      ? "My confirmed orders"
      : "Approved supplier offers";
    $("#requests .heading p").textContent = orders
      ? "Your confirmed orders and their delivery status."
      : "Compare only the quotations approved for your requests.";
    const b = $('#requests [data-open="new-request"]');
    if (b) {
      const link = document.createElement("a");
      link.href = "/HTML/Farmer/dashboard.html";
      link.textContent = "All requests";
      b.replaceWith(link);
    }
  }
  $("#request-list").innerHTML = items.length
    ? items
        .map((row) => {
          const r = row.request;
          let detail = row.decision
            ? `<p class="meta">${esc(row.decision.complianceStatus)} · ${esc(row.decision.remarks)} - ${esc(row.decision.officerName)}</p>`
            : "";
          if (row.order) {
            const q = row.offers.find((q) => q.id === row.order.quoteId);
            detail += `<p><strong>Order #${row.order.id} · ${money(row.order.totalAmount)}</strong> · ${esc(q?.supplierName || "Supplier")} · Delivery: ${tag(row.delivery?.status || "Pending")}</p>`;
          } else if (row.offers.length) {
            // An interrupted confirmation can resume only with its original quotation.
            const offers = row.delivery
              ? row.offers.filter((q) => q.id === row.delivery.quotationId)
              : row.offers;
            detail += table(
              [
                "Supplier",
                "Unit price",
                "Total",
                "Estimated delivery",
                "Officer recommendation",
                "Action",
              ],
              offers.map((q) => [
                esc(q.supplierName),
                money(q.unitPrice),
                money(q.totalPrice),
                date(q.estimatedDelivery),
                esc(row.decision?.remarks || "Recommended"),
                action("Confirm order", "select", q.id),
              ]),
            );
          }
          return `<article class="card">${requestInfo(r)}<p>${tag(row.status)}</p>${detail}</article>`;
        })
        .join("")
    : empty(
        orders
          ? "No confirmed orders yet."
          : offers
            ? "No approved offers yet."
            : "No requests yet. Use New request to contact regional suppliers.",
      );
  $("#crop-list").innerHTML = desk.crops.length
    ? desk.crops
        .map(
          (c) =>
            `<article class="card"><div class="crop-card-header">${c.imageData ? `<div class="crop-thumbnail"><img src="${c.imageData}" alt="${esc(c.cropName)}" /></div>` : `<div class="crop-thumbnail placeholder">🌾</div>`}<div><h3>${esc(c.cropName)}</h3><p>${number(c.quantity)} ${esc(c.unit)} · ${money(c.pricePerUnit)} / ${esc(c.unit)} · ${tag(c.isAvailable ? "Available" : "Closed")}</p></div></div><div class="list-actions">${action("Edit harvest", "edit-crop", c.id)} ${action(c.imageData ? "Change photo" : "Add photo", "change-crop-photo", c.id)}${c.imageData ? " " + action("Delete photo", "delete-crop-photo", c.id) : ""}${c.isAvailable ? " " + action("Close listing", "close-crop", c.id) : ""}</div></article>`,
        )
        .join("")
    : empty("You have not published any harvests.");
  try {
    showAdvice(await apiRequest("officer", "recommendations"));
  } catch {
    showAdvice([]);
  }
}
// Send IDs only. The Farmer service obtains the approved price from the supplier.
$("#request-list").onclick = (e) => {
  const b = e.target.closest("[data-action=select]");
  if (!b) return;
  const id = Number(b.dataset.id),
    row = desk.requests.find((r) => r.offers.some((q) => q.id === id)),
    q = row.offers.find((q) => q.id === id);
  selection = { supplyRequestId: row.request.id, quotationId: q.id };
  $("#offer-details").textContent =
    `${q.supplierName}: ${number(q.quantity)} ${row.request.unit} of ${q.itemName} for ${money(q.totalPrice)}. Estimated delivery: ${date(q.estimatedDelivery)}.`;
  openDialog("confirm");
};
// Closing a harvest removes it from the public market without deleting its history.
$("#crop-list").onclick = async (e) => {
  const b = e.target.closest("[data-action]");
  if (!b) return;
  const actionType = b.dataset.action;
  const id = Number(b.dataset.id);
  if (actionType === "edit-crop") {
    editingCropId = id;
    editCropImageData = undefined;
    const crop = desk.crops.find((c) => c.id === id);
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
  } else if (actionType === "close-crop") {
    closing = id;
    $("#close-detail").textContent =
      "Remove " +
      desk.crops.find((c) => c.id === closing).cropName +
      " from the public marketplace?";
    openDialog("close-listing");
  } else if (actionType === "change-crop-photo") {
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
  } else if (actionType === "delete-crop-photo") {
    try {
      await apiRequest("farmer", `croplistings/${id}/image`, "DELETE");
      notice("Harvest photo deleted.");
      await load();
    } catch (err) {
      notice(err.message, true);
    }
  }
};
const preferred = $("[name=preferredDate]"),
  harvest = $("[name=harvestDate]");
if (preferred) {
  preferred.min = today();
  preferred.value = today(7);
}
if (harvest) {
  harvest.max = today();
  harvest.value = today();
}
bindForm(
  "new-request-form",
  (v) =>
    apiRequest("farmer", "supplyrequests", "POST", {
      ...v,
      quantity: Number(v.quantity),
    }),
  async () => {
    notice("Request sent to your regional suppliers.");
    await load();
  },
);
bindForm(
  "new-crop-form",
  async (v) => {
    let imageData = null;
    const file = $("#new-crop-image")?.files?.[0];
    if (file) {
      if (file.size > 5 * 1024 * 1024) throw Error("Photo must be smaller than 5MB.");
      imageData = await readFileAsBase64(file);
    }
    return apiRequest("farmer", "croplistings", "POST", {
      ...v,
      quantity: Number(v.quantity),
      pricePerUnit: Number(v.pricePerUnit),
      imageData,
    });
  },
  async () => {
    notice("Harvest published.");
    const imgInput = $("#new-crop-image");
    if (imgInput) imgInput.value = "";
    const preview = $("#crop-image-preview");
    if (preview) preview.hidden = true;
    await load();
  },
);
const cropImgInput = $("#new-crop-image");
const cropPreview = $("#crop-image-preview");
const cropPreviewImg = $("#crop-preview-img");
const cropPreviewRemove = $("#crop-preview-remove");
if (cropImgInput && cropPreview && cropPreviewImg) {
  cropImgInput.onchange = async () => {
    const file = cropImgInput.files?.[0];
    if (file) {
      cropPreviewImg.src = await readFileAsBase64(file);
      cropPreview.hidden = false;
    } else {
      cropPreview.hidden = true;
    }
  };
}
if (cropPreviewRemove && cropImgInput && cropPreview) {
  cropPreviewRemove.onclick = () => {
    cropImgInput.value = "";
    cropPreview.hidden = true;
  };
}
bindForm(
  "confirm-form",
  () => apiRequest("farmer", "orders/confirm", "POST", selection),
  async () => {
    notice("Order confirmed.");
    await load();
  },
);
bindForm(
  "close-listing-form",
  () => apiRequest("farmer", `croplistings/${closing}/archive`, "POST", {}),
  async () => {
    notice("Harvest listing closed.");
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
await startDashboard("Farmer", load);

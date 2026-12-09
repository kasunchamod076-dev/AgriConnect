// Officer page: read server records, display them, then submit actions to the owning service.
import { apiRequest } from "../common/api.js";
import { esc, notice, bindForm } from "../common/validation.js";
import {
  $,
  number,
  money,
  date,
  tag,
  action,
  empty,
  requestInfo,
  showAdvice,
  openDialog,
  startDashboard,
  table,
  readFileAsBase64,
} from "../common/main.js";
// The farmer directory is read-only; enabling an account is still an administrator action.
if ($("#assigned-farmers")) {
  await startDashboard("AgricultureOfficer", async () => {
    const rows = await apiRequest(
      "officer",
      "officerdashboard/assigned-farmers",
    );
    $("#assigned-farmers").innerHTML = rows.length
      ? table(
          ["Farmer", "Delivery district", "Assigned requests"],
          rows.map((r) => [
            esc(r.farmerName),
            esc(r.district),
            number(r.requestCount),
          ]),
        )
      : empty("No farmers with requests assigned to you yet.");
  });
} else {
  let desk, requestId, officerCrops = [], editingCropId, editCropImageData;
  async function load() {
    desk = await apiRequest("officer", "officerdashboard");
    $("#assigned-list").innerHTML = desk.pending.length
      ? desk.pending
          .map(
            ({ request: r, offers }) =>
              `<article class="card">${requestInfo(r)}<p class="meta">${esc(r.farmerName)} · ${offers.length} quotation(s)</p><div class="list-actions">${action("Review request", "review", r.id)}</div></article>`,
          )
          .join("")
      : empty("No assigned requests awaiting a decision.");
    $("#history-list").innerHTML = desk.history.length
      ? desk.history
          .map(
            (d) =>
              `<article class="card"><p class="eyebrow">Request ${d.supplyRequestId} · ${date(d.verifiedAt)}</p><h3>${esc(d.complianceStatus)} · ${tag(d.status)}</h3><p>${esc(d.remarks)}</p><p class="meta">Eligible offers: ${d.approvedQuotationIds.length}</p></article>`,
          )
          .join("")
      : empty("You have not recorded any decisions.");
    showAdvice(await apiRequest("officer", "recommendations"));

    if ($("#compliance-list")) {
      $("#compliance-list").innerHTML = desk.compliance && desk.compliance.length
        ? table(
            ["Request", "Farmer", "Item", "Quantity", "Location", "Decision notes", "Delivery status"],
            desk.compliance.map((c) => [
              `#${c.supplyRequestId}`,
              esc(c.farmerName),
              esc(c.itemName),
              `${number(c.quantity)} ${esc(c.unit)}`,
              esc(c.deliveryAddress),
              esc(c.remarks || c.complianceStatus),
              tag(c.deliveryStatus || "Pending"),
            ]),
          )
        : empty("No approved orders to monitor yet.");
    }

    const officerCropListEl = $("#officer-crop-list");
    if (officerCropListEl) {
      try {
        try {
          officerCrops = await apiRequest("farmer", "croplistings/all");
        } catch (innerErr) {
          // Fall back to public listings if peer FarmerService runs an older build without /all.
          if (String(innerErr?.message || "").includes("(404)")) {
            officerCrops = await apiRequest("farmer", "croplistings");
          } else {
            throw innerErr;
          }
        }
        officerCropListEl.innerHTML = officerCrops.length
          ? officerCrops
              .map(
                (c) =>
                  `<article class="card"><div class="crop-card-header">${c.imageData ? `<div class="crop-thumbnail"><img src="${c.imageData}" alt="${esc(c.cropName)}" /></div>` : `<div class="crop-thumbnail placeholder">🌾</div>`}<div><h3>${esc(c.cropName)}</h3><p>${esc(c.farmerName)} · ${esc(c.district)} district · ${tag(c.isAvailable ? "Available" : "Closed")}</p><p class="meta">${number(c.quantity)} ${esc(c.unit)} · ${money(c.pricePerUnit)} / ${esc(c.unit)} · Harvested ${date(c.harvestDate)}</p>${c.description ? `<p>${esc(c.description)}</p>` : ""}</div></div><div class="list-actions">${action("Edit harvest", "officer-edit-crop", c.id)} ${action(c.imageData ? "Change photo" : "Add photo", "officer-change-crop-photo", c.id)}${c.imageData ? " " + action("Delete photo", "officer-delete-crop-photo", c.id) : ""} ${action("Delete harvest", "officer-delete-crop", c.id)}</div></article>`,
              )
              .join("")
          : empty("No marketplace harvests found.");
      } catch (err) {
        officerCrops = [];
        const offline = String(err?.message || "").startsWith("Cannot reach");
        officerCropListEl.innerHTML = empty(
          offline
            ? "Farmer service is offline - district harvests are unavailable."
            : (err?.message || "Unable to load district harvests."),
        );
      }
    }
  }
  // Review the actual quotations received on the selected, assigned request.
  if ($("#assigned-list")) {
    $("#assigned-list").onclick = (e) => {
      const b = e.target.closest("[data-action=review]");
      if (!b) return;
      requestId = Number(b.dataset.id);
      const { request: r, offers } = desk.pending.find(
          (x) => x.request.id === requestId,
        ),
        form = $("#review-form");
      form?.reset();
      if ($("#review-request")) $("#review-request").innerHTML = requestInfo(r);
      if ($("#review-offers"))
        $("#review-offers").innerHTML = offers.length
          ? offers
              .map(
                (q) =>
                  `<label class="check"><input type="checkbox" name="offers" value="${q.id}"><span><strong>${esc(q.supplierName)} · ${money(q.totalPrice)}</strong><br>${money(q.unitPrice)} per ${esc(r.unit)} · Current stock: <strong>${number(q.currentStock !== undefined ? q.currentStock : q.availableStock)} ${esc(r.unit)}</strong> (Quoted: ${number(q.availableStock)}) · ETA ${date(q.estimatedDelivery)}</span></label>`,
              )
              .join("")
          : "<p>No quotations yet. Wait for a bid to approve, or record a reason to reject.</p>";
      openDialog("review");
    };
  }
  const statusSelect = $("#review-form [name=status]");
  if (statusSelect) {
    statusSelect.onchange = (e) => {
      const rejected = e.target.value === "Rejected";
      $("#review-form")
        ?.querySelectorAll("[name=offers]")
        .forEach((c) => (c.disabled = rejected));
    };
  }
  // Only checked, compliant offers reach the farmer; the officer service enforces the final decision.
  bindForm(
    "review-form",
    (v, f) => {
      const ids = [...f.querySelectorAll("[name=offers]:checked")].map((c) =>
        Number(c.value),
      );
      if (
        v.status === "Approved" &&
        (!ids.length || v.complianceStatus !== "Compliant")
      )
        throw Error(
          "To approve, select Compliant and at least one eligible quotation.",
        );
      return apiRequest("officer", "verifications", "POST", {
        supplyRequestId: requestId,
        status: v.status,
        complianceStatus: v.complianceStatus,
        remarks: v.remarks,
        approvedQuotationIds: v.status === "Approved" ? ids : [],
      });
    },
    async () => {
      notice("Decision recorded. The farmer can now see the result.");
      await load();
    },
  );
  const officerCropListEl = $("#officer-crop-list");
  if (officerCropListEl) {
    officerCropListEl.onclick = async (e) => {
      const b = e.target.closest("[data-action]");
      if (!b) return;
      const actionType = b.dataset.action;
      const id = Number(b.dataset.id);

      if (actionType === "officer-edit-crop") {
        editingCropId = id;
        editCropImageData = undefined;
        const crop = officerCrops.find((c) => c.id === id);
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
      } else if (actionType === "officer-delete-crop") {
        if (confirm("Delete this harvest listing permanently?")) {
          try {
            await apiRequest("farmer", `croplistings/${id}`, "DELETE");
            notice("Harvest listing deleted.");
            await load();
          } catch (err) {
            notice(err.message, true);
          }
        }
      } else if (actionType === "officer-change-crop-photo") {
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
      } else if (actionType === "officer-delete-crop-photo") {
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

  bindForm(
    "new-advice-form",
    (v) => apiRequest("officer", "recommendations", "POST", v),
    async () => {
      $("#new-advice-form").reset();
      notice("District advice published.");
      await load();
    },
  );
  await startDashboard("AgricultureOfficer", load);
}

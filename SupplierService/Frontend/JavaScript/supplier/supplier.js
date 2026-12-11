// Supplier page: read server records, display them, then submit actions to the owning service.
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
  openDialog,
  startDashboard,
} from "../common/main.js";
let desk, requestId, stockId, shipment;
// The inbox is scoped to the supplier’s district; stock and deliveries are scoped to this account.
async function load() {
  desk = await apiRequest("supplier", "supplierdashboard");
  $("#inbox-list").innerHTML = desk.inbox.length
    ? desk.inbox
        .map(
          (r) =>
            `<article class="card">${requestInfo(r)}<p class="meta">Requested by ${esc(r.farmerName)}</p><div class="list-actions">${r.hasQuoted ? '<span class="tag warn">Quoted</span>' : action("Send quotation", "quote", r.id)}</div></article>`,
        )
        .join("")
    : empty("No open requests in your district.");
  $("#stock-list").innerHTML = desk.inventory.length
    ? table(
        ["Item", "Category", "Available", "Unit price", "Manage"],
        desk.inventory.map((i) => [
          esc(i.productName),
          esc(i.category || "General"),
          number(i.quantity) + " " + esc(i.unit) + (i.quantity <= 20 ? ' <span class="tag warn">Low stock</span>' : ""),
          money(i.unitPrice),
          action("Update stock", "stock", i.id) + " " + action("Delete", "delete-stock", i.id),
        ]),
      )
    : empty("Add your first inventory item to prepare a quote.");
  $("#quote-list").innerHTML = desk.quotes.length
    ? table(
        [
          "Request / item",
          "Unit price",
          "Total",
          "Estimated delivery",
          "Status",
        ],
        desk.quotes.map(({ offer: q, status, officerRemarks }) => {
          let statusHtml = tag(status);
          if (status === "Rejected" && officerRemarks) {
            statusHtml += `<br><small class="meta">Reason: ${esc(officerRemarks)}</small>`;
          }
          return [
            "#" + q.supplyRequestId + " · " + esc(q.itemName),
            money(q.unitPrice),
            money(q.totalPrice),
            date(q.estimatedDelivery),
            statusHtml,
          ];
        }),
      )
    : empty("No quotations sent yet.");
  $("#delivery-list").innerHTML = desk.deliveries.length
    ? desk.deliveries
        .map(
          (d) =>
            `<article class="card"><p class="eyebrow">Request #${d.supplyRequestId}</p><h3>${esc(d.itemName)}</h3><p class="meta">Quantity: ${number(d.quantity)} · Delivery location: ${esc(d.address)}</p>${d.preferredDate ? `<p class="meta">Preferred date: ${date(d.preferredDate)}</p>` : ""}${d.farmerName ? `<p class="meta">Farmer: <strong>${esc(d.farmerName)}</strong>${d.farmerPhone ? ` (${esc(d.farmerPhone)})` : ""}</p>` : ""}<p>${tag(d.status)}</p>${d.status === "Delivered" ? "" : '<div class="list-actions">' + action("Update status", "delivery", d.id) + "</div>"}</article>`,
        )
        .join("")
    : empty("No confirmed deliveries yet.");
}
// Offer only owned stock matching the requested item, unit and quantity. The API checks again.
$("#inbox-list").onclick = (e) => {
  const b = e.target.closest("[data-action=quote]");
  if (!b) return;
  const r = desk.inbox.find((r) => r.id === Number(b.dataset.id));
  requestId = r.id;
  const matches = desk.inventory.filter(
    (i) =>
      i.productName.toLowerCase() === r.itemName.toLowerCase() &&
      i.unit === r.unit &&
      i.quantity >= r.quantity,
  );
  const f = $("#new-quote-form").elements;
  f.inventoryId.replaceChildren(
    ...matches.map(
      (i) =>
        new Option(
          `${i.productName} · ${i.quantity} ${i.unit} available`,
          i.id,
        ),
    ),
  );
  f.unitPrice.value = matches[0]?.unitPrice ?? "";
  f.inventoryId.onchange = () => {
    f.unitPrice.value =
      matches.find((i) => i.id === Number(f.inventoryId.value))?.unitPrice ??
      "";
  };
  f.estimatedDelivery.min = today();
  f.estimatedDelivery.value = today(3);
  $("#quote-request").textContent =
    `${r.itemName} · ${r.quantity} ${r.unit} · ${r.deliveryLocation}. ` +
    (matches.length
      ? ""
      : "Add or restock the matching item and unit in Inventory first.");
  $("#new-quote-form [type=submit]").disabled = !matches.length;
  openDialog("new-quote");
};
$("#stock-list").onclick = async (e) => {
  const b = e.target.closest("[data-action]");
  if (!b) return;
  const id = Number(b.dataset.id);
  if (b.dataset.action === "stock") {
    stockId = id;
    const i = desk.inventory.find((i) => i.id === stockId),
      f = $("#edit-stock-form").elements;
    $("#stock-name").textContent = i.productName + " · " + i.unit;
    if (f.category) f.category.value = i.category || "";
    f.quantity.value = i.quantity;
    f.unitPrice.value = i.unitPrice;
    openDialog("edit-stock");
  } else if (b.dataset.action === "delete-stock") {
    if (confirm("Delete this inventory item?")) {
      try {
        await apiRequest("supplier", `inventory/${id}`, "DELETE");
        notice("Inventory item removed.");
        await load();
      } catch (err) {
        notice(err.message, true);
      }
    }
  }
};
// Status transition: Pending -> Dispatched -> In transit -> Delivered
$("#delivery-list").onclick = (e) => {
  const b = e.target.closest("[data-action=delivery]");
  if (!b) return;
  const d = desk.deliveries.find((d) => d.id === Number(b.dataset.id));
  shipment = { id: d.id, currentStatus: d.status };
  $("#ship-detail").textContent =
    `Current status: ${d.status}. Select updated delivery status for ${d.itemName} to ${d.address}:`;
  const sel = $("#ship-status-select");
  if (sel) {
    const statuses = ["Pending", "Dispatched", "InTransit", "Delivered"];
    sel.replaceChildren(
      ...statuses.map((s) => new Option(s === "InTransit" ? "In transit" : s, s, false, s === d.status))
    );
  }
  openDialog("ship");
};
bindForm(
  "new-stock-form",
  (v) =>
    apiRequest("supplier", "inventory", "POST", {
      ...v,
      quantity: Number(v.quantity),
      unitPrice: Number(v.unitPrice),
    }),
  async () => {
    notice("Inventory item added.");
    await load();
  },
);
bindForm(
  "edit-stock-form",
  (v) =>
    apiRequest("supplier", `inventory/${stockId}`, "PUT", {
      category: v.category || "",
      quantity: Number(v.quantity),
      unitPrice: Number(v.unitPrice),
    }),
  async () => {
    notice("Stock updated. Existing quotations keep their agreed prices.");
    await load();
  },
);
bindForm(
  "new-quote-form",
  (v) =>
    apiRequest("supplier", "quotations", "POST", {
      requestId,
      inventoryId: Number(v.inventoryId),
      unitPrice: Number(v.unitPrice),
      estimatedDelivery: v.estimatedDelivery,
    }),
  async () => {
    notice("Quotation sent for review.");
    await load();
  },
);
bindForm(
  "ship-form",
  (v) =>
    apiRequest("supplier", `deliveries/${shipment.id}/status`, "PATCH", {
      status: v.status || $("#ship-status-select")?.value,
    }),
  async () => {
    notice("Delivery status updated.");
    await load();
  },
);
await startDashboard("Supplier", load);

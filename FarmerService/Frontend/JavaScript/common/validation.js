// Small form and display checks. Ownership, roles and prices are still enforced by C#.
export function esc(value) {
  return String(value ?? "").replace(
    /[&<>"']/g,
    (c) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[
        c
      ],
  );
}
export function notice(text, bad = false) {
  const box = document.getElementById("notice");
  box.hidden = !text;
  box.textContent = text;
  box.classList.toggle("bad", bad);
}
// All forms share this handler. Show server validation beside the submit button and block double clicks.
export function bindForm(id, save, after) {
  const form = document.getElementById(id);
  form.onsubmit = async (event) => {
    event.preventDefault();
    const btn = form.querySelector("[type=submit]"),
      err = form.querySelector(".error");
    if (btn.disabled) return;
    btn.disabled = true;
    err.textContent = "";
    try {
      const values = Object.fromEntries(new FormData(form));
      if (typeof values.phone === "string") {
        values.phone = values.phone.trim();
      }
      await save(values, form);
      form.closest("dialog")?.close();
      if (after) await after();
    } catch (e) {
      err.textContent = e.message;
      if (!form.closest("dialog")?.open) notice(e.message, true);
    } finally {
      btn.disabled = form.dataset.empty === "true";
    }
  };
}

export function validateReset(values) {
  if (values.newPassword !== values.confirmation)
    throw Error("The two passwords do not match.");
  if (
    values.newPassword.length < 10 ||
    new TextEncoder().encode(values.newPassword).length > 72
  )
    throw Error("Use at least 10 characters and no more than 72 UTF-8 bytes.");
}

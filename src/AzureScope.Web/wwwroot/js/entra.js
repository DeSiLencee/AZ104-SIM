const one = (selector) => document.querySelector(selector);
const many = (selector) => [...document.querySelectorAll(selector)];
const memory = (key, value) => {
  try {
    if (value === undefined) return localStorage.getItem("entra." + key);
    localStorage.setItem("entra." + key, value);
  } catch {}
};
const rail = one("#rail");
rail.hidden = memory("collapsed") === "true";
one("#menu").onclick = () => memory("collapsed", (rail.hidden = !rail.hidden));
for (const menu of many("#rail details")) {
  menu.open = memory(menu.id) !== "false";
  menu.ontoggle = () => memory(menu.id, menu.open);
}
for (const a of many("#rail a,.subnav a"))
  if (a.pathname === location.pathname) a.setAttribute("aria-current", "page");
one("[data-dismiss]")?.addEventListener("click", () => one(".toast").remove());
for (const tab of many("[data-tab]"))
  tab.onclick = () => {
    for (const t of many("[data-tab]"))
      t.setAttribute("aria-current", t === tab ? "step" : "false");
    for (const s of many("[data-section]"))
      s.hidden =
        tab.dataset.tab !== "All" && tab.dataset.tab !== s.dataset.section;
  };
const derive = one("#Input_Derive"),
  local = one("#Input_LocalName"),
  nick = one("#Input_Nickname");
if (derive) {
  derive.onchange = local.oninput = () => {
    nick.readOnly = derive.checked;
    if (derive.checked) nick.value = local.value;
  };
  derive.onchange();
}
const send = one("#SendMessage");
if (send) {
  send.onchange = () => (one("#invite-message").hidden = !send.checked);
  send.onchange();
}
const search = one("#manager-search");
if (search)
  search.oninput = () => {
    for (const opt of many("#Input_ManagerId option"))
      opt.hidden =
        !!opt.value &&
        !opt.text.toLowerCase().includes(search.value.toLowerCase());
  };
document.addEventListener("click", (event) => {
  for (const menu of many(".tools details[open]"))
    if (!menu.contains(event.target)) menu.open = false;
});
const dialog = one("#confirm");
const warnings = {
  "Delete group":
    "Move selected groups to Deleted groups? Restore within 30 days.",
  "Restore group": "Restore these groups and retained relationships?",
  "Delete permanently":
    "Permanently delete the selected groups and relationships? This cannot be undone.",
  "Remove members": "Remove the selected direct memberships?",
  "Remove owners": "Remove the selected owners? Membership is unchanged.",
  "Delete user":
    "Move to Deleted users for 30 days? Manager relationships will be removed and will not be restored.",
  "Permanently delete":
    "This permanently removes the selected profiles. You cannot undo this action.",
  "Restore user":
    "Restore with the previous account status? Conflicting user principal names prevent restoration.",
  "Reset password":
    "Training only. Require a password change at next sign-in. No password is created and no email is sent.",
  "Simulate redemption": "Mark this fictional invitation accepted locally?",
};
document.addEventListener("submit", (event) => {
  const button = event.submitter;
  if (button?.name !== "operation" || button.dataset.confirmed || button.closest(".training-account, .training-picker")) return;
  event.preventDefault();
  const op = button.value;
  dialog.querySelector("h2").textContent = op;
  dialog.querySelector("p").textContent =
    button.dataset.impact ||
    warnings[op] ||
    (op === "Remove membership"
      ? "Remove membership in " + button.dataset.label + "?"
      : "") ||
    "Change the simulated account status? No real sessions are affected.";
  const list = dialog.querySelector("ul");
  list.replaceChildren();
  for (const item of event.target.querySelectorAll(
    "[name=selected]:checked,[name=selected][type=hidden]",
  )) {
    const li = document.createElement("li");
    li.textContent =
      item.dataset.label ||
      [...item.closest("tr").cells]
        .slice(1, 3)
        .map((c) => c.textContent)
        .join(" · ");
    list.append(li);
  }
  dialog.querySelector(".primary").onclick = () => {
    dialog.close();
    button.dataset.confirmed = "true";
    const approval = event.target.elements.namedItem("Input.ConfirmConversion");
    if (approval && op === "Change membership type") approval.value = "true";
    event.target.requestSubmit(button);
    if (approval) approval.value = "false";
    delete button.dataset.confirmed;
  };
  one("[data-cancel]").onclick = () => dialog.close();
  dialog.showModal();
});
if (one("#users")) userList();
function userList() {
  const groups = one("#users").hasAttribute("data-groups");
  const body = one("tbody"),
    rows = [...body.rows],
    heads = many("th button"),
    names = heads.map((b) => b.textContent);
  const query = one("#query"),
    all = one("#all"),
    filters = [];
  let page = 0,
    matched = [],
    sort = 0,
    direction = 1;
  const cell = (row, index) => row.cells[index + 1].textContent;
  const selected = () =>
    rows.filter((row) => row.querySelector("input").checked);
  function commands() {
    const pick = selected();
    const current = matched.slice(page * 20, page * 20 + 20);
    all.disabled = !current.length;
    all.checked =
      current.length > 0 && current.every((row) => pick.includes(row));
    all.indeterminate =
      !all.checked && current.some((row) => pick.includes(row));
    one("#count").textContent =
      matched.length +
      (groups
        ? " groups found · "
        : matched.length === 1
          ? " user found · "
          : " users found · ") +
      pick.length +
      " selected";
    const edit = one("#edit");
    if (edit) {
      edit.hidden = !pick.length;
      edit.disabled = pick.length !== 1;
      edit.onclick = () =>
        location.assign(pick[0].querySelector("a").href + "/edit");
    }
    for (const b of many("[name=operation]")) {
      b.hidden =
        !pick.length &&
        ["Reset password", "Enable account", "Disable account"].includes(
          b.value,
        );
      b.disabled =
        !pick.length ||
        {
          "Enable account": pick.some((r) => r.dataset.status !== "Disabled"),
          "Disable account": pick.some((r) => r.dataset.status !== "Enabled"),
          "Reset password":
            pick.length !== 1 || pick[0]?.dataset.type === "Guest",
          "Restore group": pick.some((r) => r.dataset.expired === "yes"),
          "Restore user": pick.some((r) => r.dataset.expired === "yes"),
        }[b.value] === true;
    }
  }
  function render() {
    const term = query.value.trim().toLowerCase();
    matched = rows.filter(
      (row) =>
        (groups ? names.map((_, i) => i) : [0, 1]).some((i) =>
          cell(row, i).toLowerCase().includes(term),
        ) &&
        filters.every(
          ({ input, i }) =>
            !input.value ||
            (input.tagName === "SELECT"
              ? cell(row, i) === input.value
              : cell(row, i).toLowerCase().includes(input.value.toLowerCase())),
        ),
    );
    matched.sort(
      (a, b) =>
        direction *
        cell(a, sort).localeCompare(cell(b, sort), "en", { numeric: true }),
    );
    heads.forEach((h, i) =>
      h.parentElement.setAttribute(
        "aria-sort",
        sort !== i ? "none" : direction === 1 ? "ascending" : "descending",
      ),
    );
    const included = new Set(matched);
    for (const row of rows) {
      row.hidden = true;
      if (!included.has(row)) row.querySelector("input").checked = false;
    }
    for (const row of matched.slice(page * 20, page * 20 + 20)) {
      row.hidden = false;
      body.append(row);
    }
    one("#empty").hidden = !!matched.length;
    one("#csv").disabled = !matched.length;
    one("#prev").disabled = !page;
    one("#next").disabled = (page + 1) * 20 >= matched.length;
    one("#page").textContent =
      "Page " +
      (page + 1) +
      " of " +
      Math.max(1, Math.ceil(matched.length / 20));
    commands();
  }
  const refresh = () => {
    page = 0;
    render();
  };
  heads.forEach((head, i) => {
    const name = names[i];
    head.onclick = () => {
      direction = sort === i ? -direction : 1;
      sort = i;
      refresh();
    };
    if (i) {
      const label = document.createElement("label"),
        box = document.createElement("input");
      box.type = "checkbox";
      box.checked = memory(name) !== "hide";
      box.onchange = () => {
        for (const row of one("table").rows)
          row.cells[i + 1].hidden = !box.checked;
        memory(name, box.checked ? "show" : "hide");
      };
      box.onchange();
      label.append(box, name);
      one("#columns").append(label);
    }
    if (["Object ID", "Days until permanent deletion"].includes(name)) return;
    const text =
      (groups ? name === "Name" || name === "Email address" : i < 2) ||
      name.includes("date");
    const label = document.createElement("label"),
      input = document.createElement(text ? "input" : "select");
    if (!text) {
      input.add(new Option("All", ""));
      for (const value of [...new Set(rows.map((r) => cell(r, i)))].sort())
        if (value) input.add(new Option(value, value));
    } else if (i >= 2) input.type = "date";
    label.append(name, input);
    one("#filters").append(label);
    filters.push({ input, i });
    input.oninput = refresh;
  });
  one("#clear").onclick = () => {
    query.value = "";
    filters.forEach((f) => (f.input.value = ""));
    refresh();
  };
  query.oninput = refresh;
  all.onchange = () => {
    matched
      .slice(page * 20, page * 20 + 20)
      .forEach((r) => (r.querySelector("input").checked = all.checked));
    commands();
  };
  body.onchange = commands;
  one("#next").onclick = () => {
    page++;
    render();
  };
  one("#prev").onclick = () => {
    page--;
    render();
  };
  one("#csv").onclick = () => {
    const quote = (value) =>
      '"' +
      (/^[\s\u0000-\u001f]*[=+@\-]|^[\t\r\n]/.test(value) ? "'" : "") +
      value.replaceAll('"', '""') +
      '"';
    const lines = [
      names,
      ...matched.map((row) => names.map((_, i) => cell(row, i))),
    ];
    const link = document.createElement("a");
    link.href = URL.createObjectURL(
      new Blob(
        ["\ufeff", lines.map((line) => line.map(quote).join(",")).join("\r\n")],
        { type: "text/csv;charset=utf-8" },
      ),
    );
    link.download = groups ? "groups.csv" : "users.csv";
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 10000);
  };
  render();
}

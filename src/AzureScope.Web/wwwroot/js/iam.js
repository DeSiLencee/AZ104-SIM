(() => {
  const one = (s) => document.querySelector(s),
    many = (s) => [...document.querySelectorAll(s)];
  const catalog = JSON.parse(one("#iam-catalog")?.textContent ?? "[]");
  const pane = one("#role-pane");
  const lower = (value) => value.toLowerCase().trim();
  const button = (label, action) => {
    const b = document.createElement("button");
    b.type = "button";
    b.className = "iam-link";
    b.textContent = label;
    b.onclick = action;
    return b;
  };
  for (const b of many("[data-close-iam]"))
    b.onclick = () => b.closest("dialog").close();
  function definition(tab) {
    for (const b of many("[data-definition]"))
      b.setAttribute(
        "aria-current",
        b.dataset.definition === tab ? "page" : "false",
      );
    one("#permissions").hidden = tab !== "permissions";
    one("#json").hidden = tab !== "json";
  }
  for (const b of many("[data-definition]"))
    b.onclick = () => definition(b.dataset.definition);
  for (const b of many("[data-detail]"))
    b.onclick = () => {
      const role = catalog.find((r) => r.name === b.dataset.detail);
      if (!role || !pane) return;
      one("#definition-type").textContent = role.roleType;
      const { roleName, description, assignableScopes, permissions } = role;
      const exportDoc =
        role.roleType === "CustomRole"
          ? {
              properties: {
                roleName,
                description,
                assignableScopes,
                permissions,
              },
            }
          : role;
      one("#role-download").onclick = () => {
        const a = document.createElement("a");
        a.href = URL.createObjectURL(
          new Blob([JSON.stringify(exportDoc, null, 2)], {
            type: "application/json",
          }),
        );
        a.download = "role.json";
        a.click();
        setTimeout(() => URL.revokeObjectURL(a.href), 1000);
      };
      pane.querySelector("h2").textContent = role.roleName;
      one("#role-description").textContent =
        role.description +
        " · " +
        role.name +
        " · Assignable scopes: " +
        role.assignableScopes.join(", ");
      one("#json").textContent = JSON.stringify(exportDoc, null, 2);
      one("#operation-search").value = "";
      const blocks = one("#blocks");
      blocks.replaceChildren();
      for (const permissions of role.permissions) {
        for (const key of [
          "actions",
          "notActions",
          "dataActions",
          "notDataActions",
        ]) {
          const heading = document.createElement("h3");
          heading.textContent =
            key[0].toUpperCase() +
            key.slice(1) +
            " (" +
            permissions[key].length +
            ")";
          blocks.append(heading);
          for (const op of permissions[key]) {
            const line = document.createElement("div");
            line.textContent = op;
            blocks.append(line);
          }
        }
      }
      definition("permissions");
      pane.showModal();
    };
  if (one("#operation-search")) one("#operation-search").oninput = (e) => {
    for (const line of many("#blocks div"))
      line.hidden = !lower(line.textContent).includes(lower(e.target.value));
  };
  function sorting(table, rows, refresh) {
    for (const b of table.querySelectorAll("[data-sort]")) {
      b.onclick = () => {
        const h = b.parentElement,
          i = h.cellIndex,
          asc = h.getAttribute("aria-sort") !== "ascending";
        for (const col of table.querySelectorAll("th"))
          col.removeAttribute("aria-sort");
        h.setAttribute("aria-sort", asc ? "ascending" : "descending");
        rows.sort(
          (a, b) =>
            (asc ? 1 : -1) *
            a.cells[i].textContent.localeCompare(b.cells[i].textContent, "en", {
              numeric: true,
            }),
        );
        for (const r of rows) table.tBodies[0].append(r);
        refresh();
      };
    }
  }
  const roles = one("#role-list"),
    wizard = one("#iam-wizard");
  if (roles) {
    const rows = [...roles.tBodies[0].rows];
    for (const b of many("[data-delete-role]"))
      b.onclick = () => {
        const d = one("#delete-role");
        d.querySelector("form").action =
          "/custom-roles/" +
          location.pathname.split("/").pop() +
          "/" +
          b.dataset.deleteRole;
        d.querySelector("[name=version]").value = b.dataset.version;
        d.querySelector("p").textContent =
          "Delete " + b.closest("tr").dataset.name + "?";
        d.showModal();
      };
    let index = 0;
    let family = wizard ? "job" : "";
    one("#role-prev").onclick = () => filter(--index);
    one("#role-next").onclick = () => filter(++index);
    const filter = (to) => {
      index = Number.isInteger(to) ? to : 0;
      let count = 0;
      for (const r of rows) {
        r.hidden = !!(
          (family && r.dataset.familyName !== family) ||
          (one("#category").value &&
            r.cells[3].textContent !== one("#category").value) ||
          (one("#role-type").value &&
            r.cells[2].textContent !== one("#role-type").value) ||
          !lower(r.textContent + r.dataset.key).includes(
            lower(one("#role-search").value),
          )
        );
        if (!r.hidden) r.hidden = Math.floor(count++ / 20) !== index;
      }
      one("#role-prev").disabled = index === 0;
      one("#role-next").disabled = (index + 1) * 20 >= count;
      one("#role-page").textContent =
        "Page " + (index + 1) + " of " + Math.max(1, Math.ceil(count / 20));
      one("#no-roles").hidden = count !== 0;
    };
    for (const b of many("[data-family]"))
      b.onclick = () => {
        family = b.dataset.family;
        for (const t of many("[data-family]"))
          t.setAttribute("aria-current", t === b ? "page" : "false");
        one("#category").value = "";
        filter();
      };
    one("#category").onchange =
      one("#role-type").onchange =
      one("#role-search").oninput =
        filter;
    sorting(roles, rows, filter);
    filter();
  }
  if (wizard) {
    const picker = one("#picker"),
      boxes = many("[name=principals]");
    let saved = [],
      step = "role";
    const role = () => one("[name=role]:checked")?.closest("tr").dataset;
    const selected = () => boxes.filter((b) => b.checked);
    const steps = () => [
      "role",
      "members",
      ...(role()?.condition ? ["conditions"] : []),
      "review",
    ];
    const error = (msg) => {
      one("#iam-error").textContent = msg;
      one("#iam-error").scrollIntoView({ block: "nearest" });
    };
    function renderMembers() {
      const checked = selected();
      one("#picked").textContent = "(" + checked.length + ")";
      one("#accept").disabled = !checked.length;
      for (const list of many("[data-members],#chosen")) {
        list.replaceChildren();
        if (!checked.length) list.textContent = "No members selected";
        for (const b of checked) {
          const row = document.createElement("div");
          row.className = "iam-selected";
          row.append(b.dataset.name + " · " + b.dataset.kind + " · " + b.value);
          if (!list.closest("#review"))
            row.append(
              button("Remove", () => {
                b.checked = false;
                renderMembers();
              }),
            );
          list.append(row);
        }
      }
    }
    function go(target) {
      const r = role(),
        order = steps();
      if (target !== "role" && !r) return error("Select a role.");
      if (["conditions", "review"].includes(target) && !selected().length)
        return error("Select at least one member.");
      if (
        target === "review" &&
        r.condition === "delegate" &&
        !one("#unrestricted").checked
      ) {
        go("conditions");
        return error("Choose whether to allow unrestricted delegation.");
      }
      one("#iam-error").textContent = "";
      step = target;
      for (const tab of many("[data-step]")) {
        tab.hidden = !order.includes(tab.dataset.step);
        tab.setAttribute(
          "aria-current",
          step === tab.dataset.step ? "page" : "false",
        );
        one("#" + tab.dataset.step).hidden = step !== tab.dataset.step;
      }
      for (const label of many("[data-role-name]"))
        label.textContent = r?.name || "";
      one("#delegation").hidden = r?.condition !== "delegate";
      one("#storage").hidden = r?.condition !== "storage";
      one("#privilege").hidden = r?.familyName !== "privileged";
      one("#description-value").textContent = one("#description").value;
      one("#back-step").disabled = step === "role";
      one("#next-step").hidden = one("#review-button").hidden =
        step === "review";
      one("[value=assign]").hidden = step !== "review";
      renderMembers();
    }
    for (const row of many("[data-key]"))
      row.onclick = (e) => {
        if (e.target.closest("button")) return;
        if (role() !== row.dataset) one("#unrestricted").checked = false;
        row.querySelector("input").checked = true;
        go("role");
      };
    for (const tab of many("[data-step]"))
      tab.onclick = () => go(tab.dataset.step);
    one("#next-step").onclick = () => go(steps()[steps().indexOf(step) + 1]);
    one("#back-step").onclick = () => go(steps()[steps().indexOf(step) - 1]);
    one("#review-button").onclick = () => go("review");
    one("#member-search").oninput = (e) => {
      for (const b of boxes)
        b.parentNode.hidden = !lower(b.parentNode.textContent).includes(
          lower(e.target.value),
        );
    };
    one("#pick-members").onclick = () => {
      saved = selected();
      one("#member-search").value = "";
      for (const b of boxes) b.parentNode.hidden = false;
      picker.showModal();
    };
    for (const b of boxes) b.onchange = renderMembers;
    for (const b of many("[data-discard]"))
      b.onclick = () => picker.close("discard");
    picker.oncancel = () => (picker.returnValue = "discard");
    picker.onclose = () => {
      if (picker.returnValue !== "save")
        for (const b of boxes) b.checked = saved.includes(b);
      renderMembers();
    };
    one("#accept").onclick = () => picker.close("save");
    wizard.onsubmit = (e) => {
      if (step !== "review" || e.submitter?.value !== "assign")
        e.preventDefault();
    };
    go("role");
  }
  const access = one("#access-pane");
  if (access) {
    one("#open-access").onclick = () => one("#find-access").showModal();
    if (one("#access-result")) access.showModal();
    for (const [id, selector] of [
      ["#find-person", ".access-choice"],
      ["#find-role", "#access-result tbody tr"],
    ]) {
      const field = one(id);
      if (field)
        field.oninput = () => {
          for (const row of many(selector))
            row.hidden = !lower(row.textContent).includes(lower(field.value));
        };
    }
  }
  const form = one("#assignments");
  if (!form) return;
  const table = form.querySelector("table"),
    rows = [...table.tBodies[0].rows],
    all = one("#select-page");
  const box = (row) => row.querySelector("input");
  let page = 0,
    visible = [],
    matched = [];
  function controls() {
    const selectable = visible.filter((r) => !box(r).disabled);
    const count = rows.filter((r) => box(r).checked).length;
    one("#assignment-count").textContent =
      matched.length + " items · " + count + " selected";
    one("#remove-iam").disabled = !count;
    all.checked =
      !!selectable.length && selectable.every((r) => box(r).checked);
    all.indeterminate = !all.checked && visible.some((r) => box(r).checked);
    all.disabled = !selectable.length;
  }
  function render() {
    const search = lower(one("#assignment-search").value),
      type = one("#principal-filter").value,
      role = one("#assignment-role").value;
    matched = rows.filter(
      (r) =>
        lower(r.cells[1].textContent).includes(search) &&
        (!one("#scope-filter").value ||
          r.dataset.origin === one("#scope-filter").value) &&
        (!type || r.cells[2].textContent === type) &&
        (!role || r.cells[3].textContent === role),
    );
    for (const heading of many(".iam-group")) heading.remove();
    const grouped = one("#group-by").value === "Role";
    if (grouped)
      matched.sort((a, b) =>
        a.cells[3].textContent.localeCompare(b.cells[3].textContent),
      );
    let last = "";
    for (const r of matched) table.tBodies[0].append(r);
    visible = matched.slice(page * 20, page * 20 + 20);
    for (const r of rows) {
      r.hidden = !visible.includes(r);
      if (!matched.includes(r)) box(r).checked = false;
    }
    if (grouped)
      for (const row of visible) {
        const name = row.cells[3].textContent;
        if (name !== last) {
          const heading = document.createElement("tr");
          heading.className = "iam-group";
          const cell = heading.insertCell();
          cell.colSpan = 7;
          cell.textContent = name;
          row.before(heading);
          last = name;
        }
      }
    one("#iam-empty").hidden = matched.length > 0;
    one("#previous").disabled = !page;
    one("#next").disabled = (page + 1) * 20 >= matched.length;
    one("#page-num").textContent =
      "Page " +
      (page + 1) +
      " of " +
      Math.max(1, Math.ceil(matched.length / 20));
    controls();
  }
  one("#assignment-search").oninput =
    one("#group-by").onchange =
    one("#scope-filter").onchange =
    one("#principal-filter").onchange =
    one("#assignment-role").onchange =
      () => {
        page = 0;
        render();
      };
  one("#previous").onclick = () => {
    page--;
    render();
  };
  one("#next").onclick = () => {
    page++;
    render();
  };
  all.onchange = () => {
    for (const r of visible) if (!box(r).disabled) box(r).checked = all.checked;
    controls();
  };
  table.tBodies[0].onchange = controls;
  one("#remove-iam").onclick = () => {
    const dialog = one("#remove-confirm"),
      list = dialog.querySelector("ul");
    list.replaceChildren();
    for (const r of rows.filter((r) => box(r).checked)) {
      const li = document.createElement("li");
      li.textContent =
        r.dataset.identity +
        " · " +
        r.dataset.person +
        " · " +
        r.cells[3].textContent;
      list.append(li);
    }
    dialog.showModal();
  };
  one("#download-iam").onclick = () => {
    const quote = (value) =>
      '"' +
      (/^[\s\u0000-\u001f]*[=+@\-]|^[\t\r\n]/.test(value) ? "'" : "") +
      value.replaceAll('"', '""') +
      '"';
    const csv = [
      [
        "Name",
        "Object ID",
        "Type",
        "Role",
        "Scope",
        "Condition",
        "Description",
        "Role assignment ID",
      ],
      ...matched.map((r) => [
        r.dataset.identity,
        r.dataset.person,
        r.cells[2].textContent,
        r.cells[3].textContent,
        r.dataset.scope,
        "None",
        r.cells[6].textContent,
        r.dataset.id,
      ]),
    ];
    const link = document.createElement("a");
    link.href = URL.createObjectURL(
      new Blob(
        ["\ufeff", csv.map((line) => line.map(quote).join(",")).join("\r\n")],
        { type: "text/csv;charset=utf-8" },
      ),
    );
    link.download = "role-assignments.csv";
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 10000);
  };
  sorting(table, rows, render);
  render();
})();

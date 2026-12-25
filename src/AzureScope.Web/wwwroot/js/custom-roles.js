(() => {
  const $ = (s) => document.querySelector(s),
    all = (s) => Array.from(document.querySelectorAll(s)),
    by = (id) => document.getElementById(id);
  const config = JSON.parse(by("custom-data").textContent),
    form = by("custom-form"),
    error = by("custom-error");
  const tabs = all("[data-stage]"),
    panels = all("[data-panel-role]"),
    raw = by("raw");
  const keys = ["actions", "notActions", "dataActions", "notDataActions"];
  const blank = () => ({
    roleName: "",
    description: "",
    assignableScopes: [config.current],
    permissions: [Object.fromEntries(keys.map((k) => [k, []]))],
  });
  const node = (tag, text) => {
    const n = document.createElement(tag);
    n.textContent = text;
    return n;
  };
  const command = (text, fn) => {
    const b = node("button", text);
    b.type = "button";
    b.className = "iam-link";
    b.onclick = fn;
    return b;
  };
  const matches = (v, q) => v.toLowerCase().includes(q.trim().toLowerCase());
  let doc = blank(),
    stage = 0,
    block = 0,
    busy = false,
    provider = "",
    exclude = false;
  const serialize = () => JSON.stringify({ properties: doc }, null, 2);
  function fail(message) {
    error.textContent = message;
    error.scrollIntoView({ block: "nearest" });
  }
  async function submit(operation, value, success) {
    if (busy) return;
    busy = true;
    form.inert = true;
    error.textContent = "";
    try {
      const data = new FormData(form);
      data.delete("base");
      data.set("operation", operation);
      data.set("document", value);
      const response = await fetch(location.pathname, {
        method: "POST",
        body: data,
      });
      if (!response.ok) throw Error();
      const result = await response.json();
      if (result.error) fail(result.error);
      else success(result);
    } catch {
      fail("Could not validate the role. Refresh if the session has expired.");
    } finally {
      form.inert = false;
      busy = false;
    }
  }
  const append = (target, values, remove) => {
    const row = target.insertRow();
    for (const v of values) row.insertCell().textContent = v;
    row.insertCell().append(command("Remove", remove));
  };
  function permissions() {
    const target = by("chosen-ops");
    target.replaceChildren();
    by("block-label").hidden = doc.permissions.length === 1;
    by("block").replaceChildren(
      ...doc.permissions.map((_, i) => new Option(String(i + 1), String(i))),
    );
    by("block").value = String(block);
    const b = doc.permissions[block];
    for (const key of keys)
      b[key].forEach((id, i) => {
        if (!matches(id, by("current-search").value)) return;
        const op = config.ops.find(
          (o) => o.id.toLowerCase() === id.toLowerCase(),
        );
        append(
          target,
          [
            id,
            op?.description ??
              (id.includes("*")
                ? "Wildcard"
                : "Outside local evaluation catalog"),
            key,
          ],
          () => {
            b[key].splice(i, 1);
            permissions();
          },
        );
      });
  }
  by("block").onchange = (e) => {
    block = Number(e.target.value);
    permissions();
  };
  by("current-search").oninput = permissions;
  const scopeType = (s) =>
    s.split("/").length === 3 ? "Subscription" : "Resource group";
  function scopes() {
    const target = by("chosen-scopes");
    target.replaceChildren();
    doc.assignableScopes.forEach((s, i) =>
      append(target, [s, scopeType(s)], () => {
        doc.assignableScopes.splice(i, 1);
        scopes();
      }),
    );
  }
  function sync(next) {
    doc = next;
    block = 0;
    by("role-name").value = doc.roleName;
    by("role-desc").value = doc.description;
    permissions();
    scopes();
    raw.value = serialize();
  }
  by("role-name").oninput = (e) => (doc.roleName = e.target.value);
  by("role-desc").oninput = (e) => (doc.description = e.target.value);
  function render(i) {
    stage = i;
    error.textContent = "";
    panels.forEach((s, j) => (s.hidden = i !== j));
    tabs.forEach((t, j) =>
      t.setAttribute("aria-current", j === i ? "page" : "false"),
    );
    by("role-back").disabled = !i;
    by("role-forward").hidden = by("role-review").hidden = i === 4;
    by("role-submit").hidden = i !== 4;
    if (i === 1) permissions();
    if (i === 2) scopes();
    if (i === 3) raw.value = serialize();
    if (i === 4) {
      by("review-name").textContent = doc.roleName;
      by("review-desc").textContent = doc.description;
      const review = by("review-permissions");
      review.replaceChildren();
      doc.permissions.forEach((b, n) => {
        for (const key of keys)
          for (const id of b[key])
            review.append(
              node(
                "p",
                (doc.permissions.length > 1 ? "Block " + (n + 1) + " · " : "") +
                  key +
                  " · " +
                  id,
              ),
            );
      });
      by("review-scopes").replaceChildren(
        ...doc.assignableScopes.map((s) => node("p", s)),
      );
    }
    tabs[0].scrollIntoView({ block: "nearest" });
  }
  function go(i) {
    if (!raw.readOnly) return fail("Save or cancel JSON edits first.");
    if (i === 4) return submit("validate", serialize(), () => render(i));
    render(i);
  }
  tabs.forEach((t, i) => (t.onclick = () => go(i)));
  by("role-back").onclick = () => go(stage - 1);
  by("role-forward").onclick = () => go(stage + 1);
  by("role-review").onclick = () => go(4);
  form.onsubmit = (e) => {
    e.preventDefault();
    if (stage === 4) submit("save", serialize(), (r) => location.assign(r.url));
  };
  function mode(edit) {
    raw.readOnly = !edit;
    for (const b of all("[data-json]"))
      b.hidden =
        ["Format", "Save", "Cancel edits"].includes(b.dataset.json) !== edit;
  }
  for (const b of all("[data-json]"))
    b.onclick = () => {
      error.textContent = "";
      switch (b.dataset.json) {
        case "Edit":
          mode(true);
          raw.focus();
          break;
        case "Cancel edits":
          raw.value = serialize();
          mode(false);
          break;
        case "Format":
          submit(
            "parse",
            raw.value,
            (r) => (raw.value = JSON.stringify(r, null, 2)),
          );
          break;
        case "Save":
          submit("validate", raw.value, (r) => {
            sync(r.properties);
            mode(false);
          });
          break;
        case "Copy":
          navigator.clipboard
            .writeText(raw.value)
            .catch(() => fail("Copy unavailable. Select the JSON manually."));
          break;
        case "Download": {
          const a = node("a", "");
          a.href = URL.createObjectURL(
            new Blob([serialize()], { type: "application/json" }),
          );
          a.download = "role.json";
          a.click();
          setTimeout(() => URL.revokeObjectURL(a.href), 1000);
        }
      }
    };
  mode(false);
  function load(id, clone) {
    const p = structuredClone(
      config.definitions.find((x) => x.id === id).doc.properties,
    );
    if (clone) p.roleName += " Copy";
    sync(p);
  }
  if (config.edit) load(config.edit, false);
  else {
    const select = by("clone-role");
    select.append(new Option("Select a role", ""));
    for (const d of config.definitions)
      select.append(new Option(d.doc.properties.roleName, d.id));
    select.onchange = () => {
      if (select.value) load(select.value, true);
    };
    for (const b of all("[name=base]"))
      b.onchange = () => {
        by("clone-label").hidden = b.value !== "clone";
        by("import-label").hidden = b.value !== "import";
        if (b.value === "scratch") sync(blank());
        if (b.value === "clone") select.onchange();
      };
    by("import-role").onchange = async (e) => {
      const file = e.target.files[0];
      if (!file) return;
      if (file.size > 262144) return fail("Choose a JSON file up to 256 KiB.");
      try {
        const text = new TextDecoder("utf-8", { fatal: true }).decode(
          await file.arrayBuffer(),
        );
        await submit("parse", text, (r) => sync(r.properties));
      } catch {
        fail("Choose a UTF-8 JSON file.");
      }
    };
    if (config.clone) {
      select.value = config.clone;
      $("[value=clone]").click();
    } else sync(doc);
  }
  for (const b of all("[data-dismiss]"))
    b.onclick = () => b.closest("dialog").close();
  const chosen = new Set(),
    pane = by("op-pane");
  function list() {
    const search = by("op-search").value,
      data = $("[name=plane]:checked").value === "data";
    pane.querySelector("h2").textContent = provider
      ? provider + " permissions"
      : exclude
        ? "Exclude permissions"
        : "Add permissions";
    by("providers-back").hidden = by("op-list").hidden = !provider;
    by("providers").hidden = !!provider;
    by("add-ops").disabled = !chosen.size;
    if (!provider) {
      const names = new Set(
        config.ops
          .filter((o) => matches(o.id + " " + o.description, search))
          .map((o) => o.provider),
      );
      by("providers").replaceChildren(
        ...Array.from(names)
          .sort()
          .map((name) =>
            command(name, () => {
              provider = name;
              by("op-search").value = "";
              list();
            }),
          ),
      );
      return;
    }
    const body = $("#op-list tbody");
    body.replaceChildren();
    for (const op of config.ops.filter(
      (o) =>
        o.provider === provider &&
        o.data === data &&
        matches(o.id + " " + o.description, search),
    )) {
      const row = body.insertRow(),
        label = node("label", ""),
        input = node("input", "");
      input.type = "checkbox";
      input.value = op.id;
      input.checked = chosen.has(op);
      input.onchange = () => {
        if (input.checked) chosen.add(op);
        else chosen.delete(op);
        by("add-ops").disabled = !chosen.size;
      };
      label.append(input, " " + op.id);
      row.insertCell().append(label);
      row.insertCell().textContent = op.description;
    }
  }
  function open(ex) {
    exclude = ex;
    provider = "";
    chosen.clear();
    by("op-search").value = "";
    $("[value=management]").checked = true;
    list();
    pane.showModal();
  }
  by("include").onclick = () => open(false);
  by("exclude").onclick = () => open(true);
  by("providers-back").onclick = () => {
    provider = "";
    by("op-search").value = "";
    list();
  };
  by("op-search").oninput = list;
  for (const b of all("[name=plane]")) b.onchange = list;
  by("add-ops").onclick = () => {
    for (const op of chosen) {
      const values =
        doc.permissions[block][keys[(op.data ? 2 : 0) + (exclude ? 1 : 0)]];
      if (!values.some((x) => x.toLowerCase() === op.id.toLowerCase()))
        values.push(op.id);
    }
    pane.close();
    permissions();
  };
  let selected;
  function scopeList() {
    const target = by("available-scopes");
    target.replaceChildren();
    for (const [s, name] of Object.entries(config.scopes)) {
      if (
        scopeType(s) + "s" !== by("scope-type").value ||
        !matches(s + " " + name, by("scope-query").value)
      )
        continue;
      const label = node("label", ""),
        box = node("input", "");
      box.type = "checkbox";
      box.checked = selected.has(s);
      box.onchange = () => {
        if (box.checked) selected.add(s);
        else selected.delete(s);
        scopeList();
      };
      label.append(box, " " + name, node("small", s));
      target.append(label);
    }
    by("scope-selection").replaceChildren(
      ...Array.from(selected).map((s) =>
        command((config.scopes[s] ?? s) + " · Remove", () => {
          selected.delete(s);
          scopeList();
        }),
      ),
    );
  }
  by("add-scopes").onclick = () => {
    selected = new Set(doc.assignableScopes);
    by("scope-query").value = "";
    scopeList();
    by("scope-pane").showModal();
  };
  by("scope-type").onchange = by("scope-query").oninput = scopeList;
  by("select-scopes").onclick = () => {
    doc.assignableScopes = [...selected];
    scopes();
    by("scope-pane").close();
  };
  render(0);
})();

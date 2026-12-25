(() => {
  const find = (s) => document.querySelector(s);
  const type = find("#Input_Type"),
    membership = find("#Input_Membership");
  function show(element, visible) {
    element.hidden = !visible;
    for (const input of element.querySelectorAll(
      "input,textarea,select,button",
    ))
      input.disabled = !visible;
  }
  if (membership?.dataset.current) {
    const save = find(".group-form footer .primary"),
      impact = find("#conversion-impact");
    membership.onchange = () => {
      const change = membership.value !== membership.dataset.current;
      impact.hidden = !change;
      if (find("#conversion-rule")) show(find("#conversion-rule"), change);
      save.value = change ? "Change membership type" : "Properties";
      if (change) {
        delete save.dataset.confirmed;
        save.dataset.impact = impact.textContent;
      } else save.dataset.confirmed = "true";
    };
    membership.onchange();
  }
  if (type && membership) {
    type.onchange = membership.onchange = () => {
      const security = type.value === "Security",
        dynamic = membership.value === "Dynamic User";
      show(find("#group-mail"), !security);
      show(find("#initial-Members"), !dynamic);
      show(find("#initial-rule"), dynamic);
      for (const option of document.querySelectorAll("[data-security]")) {
        show(option, security && !dynamic);
        if (!security) option.querySelector("input").checked = false;
      }
    };
    type.onchange();
  }
  for (const picker of document.querySelectorAll(".picker")) {
    const panel = picker.querySelector(".pick-panel"),
      search = panel.querySelector("[type=search]");
    search.oninput = () => {
      for (const row of panel.querySelectorAll(".choices label"))
        row.classList.toggle(
          "excluded",
          !row.textContent.toLowerCase().includes(search.value.toLowerCase()),
        );
    };
    const update = () => {
      const picks = [...panel.querySelectorAll(":checked")].map((box) =>
        box.parentNode.textContent.trim(),
      );
      panel.querySelector(".picked").textContent =
        "Selected items (" + picks.length + "): " + picks.join(", ");
      const summary = picker.querySelector("summary");
      if (summary.textContent.startsWith("＋")) return;
      summary.dataset.original ??= summary.textContent;
      summary.textContent = picks.length
        ? picks.length + " selected"
        : summary.dataset.original;
    };
    panel.onchange = update;
    update();
    panel
      .querySelector("[data-done]")
      ?.addEventListener("click", () => (picker.open = false));
    const close = document.createElement("button");
    close.type = "button";
    close.textContent = "Close";
    close.onclick = () => (picker.open = false);
    panel.append(close);
  }
  const links = find(".links");
  if (links) {
    const query = links.querySelector("[type=search]"),
      filter = links.querySelector("select");
    const update = () => {
      let count = 0;
      for (const row of links.querySelectorAll("tbody tr")) {
        row.hidden =
          (filter.value && filter.value !== row.dataset.kind) ||
          !row.textContent.toLowerCase().includes(query.value.toLowerCase());
        if (!row.hidden) count++;
        else if (row.querySelector("input"))
          row.querySelector("input").checked = false;
      }
      links.querySelector(".total").textContent = count + " results";
      const remove = links.querySelector("button");
      if (remove)
        remove.disabled = !links.querySelector(":checked[type=checkbox]");
    };
    links.oninput = update;
    update();
  }
  const builder = find("#builder");
  if (!builder) return;
  const syntax = find("#Input_Rule");
  for (const tab of document.querySelectorAll("[data-mode]"))
    tab.onclick = () => {
      for (const mode of ["configure", "validate"]) {
        find("#" + mode).hidden = tab.dataset.mode !== mode;
        find("[data-mode=" + mode + "]").setAttribute(
          "aria-current",
          tab.dataset.mode === mode ? "page" : "false",
        );
      }
    };
  find(
    find("#validation-results")
      ? "[data-mode=validate]"
      : "[data-mode=configure]",
  ).onclick();
  const add = find("#expression-add");
  add.onclick = () => {
    if (builder.children.length >= 5) return;
    const row = find("#expression").content.firstElementChild.cloneNode(true);
    const [logic, field, operator, input] =
      row.querySelectorAll("select,input");
    field.onchange = operator.onchange = () => {
      const bool = field.value === "accountEnabled";
      for (const o of operator.options)
        o.disabled = bool && !["-eq", "-ne"].includes(o.value);
      if (bool && operator.selectedOptions[0]?.disabled) operator.value = "-eq";
      input.placeholder = bool
        ? "true or false"
        : ["-in", "-notIn"].includes(operator.value)
          ? '["IT","HR"]'
          : "Value";
    };
    row.querySelector("button").onclick = () => row.remove();
    builder.append(row);
    return row;
  };
  // Only round-trip the flat form produced by this builder. The original text
  // remains authoritative, including when parentheses cannot be represented.
  function loadRows() {
    const pattern =
      /(?: -(and|or) )?\(user\.([A-Za-z]+) (-[A-Za-z]+) ("[^"\\]*"|true|false)\)/gy;
    let end = 0;
    while (end < syntax.value.length && builder.children.length < 5) {
      const match = pattern.exec(syntax.value);
      if (!match || Boolean(end) !== Boolean(match[1])) return false;
      const [logic, field, op, input] = add
        .onclick()
        .querySelectorAll("select,input");
      logic.value = match[1] === "or" ? "Or" : "And";
      field.value = match[2];
      op.value = match[3];
      if (
        !field.value ||
        !op.value ||
        (field.value === "accountEnabled") === match[4].startsWith('"')
      )
        return false;
      input.value =
        field.value === "accountEnabled" ? match[4] : match[4].slice(1, -1);
      end = pattern.lastIndex;
    }
    return end === syntax.value.length;
  }
  if (!syntax.value) add.onclick();
  else if (!loadRows()) builder.replaceChildren();
  find("#generate").onclick = () => {
    if (!builder.children.length) return;
    let text = "";
    for (const [i, row] of [...builder.children].entries()) {
      const [logic, field, op, input] = row.querySelectorAll("select,input");
      if (
        field.value === "accountEnabled" &&
        !/^(true|false)$/i.test(input.value)
      ) {
        input.setCustomValidity("Enter true or false.");
        input.reportValidity();
        input.setCustomValidity("");
        return;
      }
      const list = ["-in", "-notIn"].includes(op.value);
      if (list) {
        try {
          const values = JSON.parse(input.value);
          if (
            !Array.isArray(values) ||
            !values.length ||
            values.some((v) => typeof v !== "string")
          )
            throw Error();
        } catch {
          input.setCustomValidity('Enter a list such as ["IT","HR"].');
          input.reportValidity();
          input.setCustomValidity("");
          return;
        }
      }
      if (i) text += " -" + logic.value.toLowerCase() + " ";
      text +=
        "(user." +
        field.value +
        " " +
        op.value +
        " " +
        (list || field.value === "accountEnabled"
          ? input.value
          : JSON.stringify(input.value)) +
        ")";
    }
    if (
      !syntax.value ||
      syntax.value === text ||
      window.confirm("Replace the current rule syntax with these expressions?")
    )
      syntax.value = text;
  };
})();

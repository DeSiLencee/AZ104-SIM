export function initializeResourceViews() {
    for (const list of document.querySelectorAll("[data-resource-list]")) {
        const search = list.querySelector("[data-row-search]");
        const filters = [...list.querySelectorAll("[data-column]")];
        const rows = [...list.querySelectorAll("[data-resource-row]")];
        const pagination = list.querySelector("[data-pagination]");
        const previous = list.querySelector("[data-previous]");
        const next = list.querySelector("[data-next]");
        const size = Math.max(1, Number(list.dataset.pageSize) || 25);
        let page = 0;
        function enableStorageView() {
            const download = list.querySelector("[data-download]");
            if (!download) return;
            const headers = [...list.querySelectorAll("[data-order]")];
            const columns = [...list.querySelectorAll("[data-display-column]")];
            const key = "storage.hiddenColumns";
            for (const column of columns) {
                const index = Number(column.dataset.displayColumn);
                const apply = () => {
                    headers[index - 1].parentElement.hidden = !column.checked;
                    for (const row of rows) row.cells[index].hidden = !column.checked;
                };
                try { column.checked = !(localStorage.getItem(key) || "").split(",").includes(String(index)); }
                catch { /* Browser storage is optional. */ }
                apply();
                column.addEventListener("change", () => {
                    apply();
                    const hidden = columns.filter(c => !c.checked).map(c => c.dataset.displayColumn);
                    try { localStorage.setItem(key, hidden.join(",")); }
                    catch { /* Keep the current view in memory. */ }
                });
            }
            headers.forEach((button, offset) => button.addEventListener("click", () => {
                const header = button.parentElement;
                const reverse = header.getAttribute("aria-sort") === "ascending";
                headers.forEach(b => b.parentElement.removeAttribute("aria-sort"));
                header.setAttribute("aria-sort", reverse ? "descending" : "ascending");
                const value = row => row.cells[offset + 1].textContent.trim();
                rows.sort((a, b) => value(a).localeCompare(value(b)) * (reverse ? -1 : 1));
                const body = list.querySelector("tbody");
                for (const row of rows) body.insertBefore(row, list.querySelector("[data-resource-empty]"));
                reset();
            }));
            download.addEventListener("click", () => {
                const quote = value => {
                    const text = value.trim();
                    const safe = /^[=+@-]/.test(text) ? "'" + text : text;
                    return '"' + safe.replaceAll('"', '""') + '"';
                };
                const values = headers.map((button,i) => [button, i + 1]).filter(([b]) => !b.parentElement.hidden);
                const lines = [values.map(([b]) => quote(b.textContent)).join(",")];
                for (const row of rows.filter(matches))
                    lines.push(values.map(([,index]) => quote(row.cells[index].textContent)).join(","));
                const link = document.createElement("a");
                link.href = URL.createObjectURL(new Blob(["﻿" + lines.join("\r\n")], {type:"text/csv;charset=utf-8"}));
                link.download = "storage-accounts.csv";
                link.click();
                setTimeout(() => URL.revokeObjectURL(link.href), 1000);
            });
        }
        function matches(row) {
            const query = search.value.trim().toLowerCase();
            return (
                (row.textContent + " " + (row.dataset.searchText ?? "")).toLowerCase().includes(query) && filters.every(filter =>
                    !filter.value || row.cells[Number(filter.dataset.column) + 1]?.textContent.trim() === filter.value));
        }
        function update() {
            const matching = rows.filter(matches);
            const pageCount = Math.ceil(matching.length / size);
            const visible = new Set(matching.slice(page * size, (page + 1) * size));
            rows.forEach(row => { row.hidden = !visible.has(row); });
            list.querySelector("[data-resource-empty]").hidden = matching.length > 0;
            pagination.hidden = pageCount <= 1;
            previous.disabled = page === 0;
            next.disabled = page >= pageCount - 1;
            list.querySelector("[data-page-status]").textContent = `Page ${page + 1} of ${pageCount}`;
        }
        function reset() { page = 0; update(); }
        enableStorageView();
        search.addEventListener("input", reset);
        filters.forEach(filter => filter.addEventListener("change", reset));
        previous.addEventListener("click", () => { page--; update(); });
        next.addEventListener("click", () => { page++; update(); });
        update();
    }
    for (const nav of document.querySelectorAll("[data-blade-nav]")) {
        const filter = nav.querySelector("[data-blade-filter]");
        filter?.addEventListener("input", () => {
            const query = filter.value.trim().toLowerCase();
            for (const group of nav.querySelectorAll("[data-blade-group]")) {
                const links = [...group.querySelectorAll("a")];
                links.forEach(link => { link.hidden = !link.textContent.toLowerCase().includes(query); });
                group.hidden = links.every(link => link.hidden);
            }
        });
    }
}

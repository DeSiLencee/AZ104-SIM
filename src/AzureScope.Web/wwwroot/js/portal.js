import { preferences, searchEntries } from "./preferences.js?v=3.2";
import { initializeResourceViews } from "./resource-views.js";

const byId = id => document.getElementById(id);
const { services, destinations, resources, notification, trainingFavorites } = JSON.parse(byId("portal-catalog").textContent);
const catalog = new Map(services.map(service => [service.Id, service]));
const prefs = preferences({
    getItem: key => window.localStorage.getItem(key),
    setItem: (key, value) => window.localStorage.setItem(key, value)
}, trainingFavorites);

function serviceIcon(name) {
    const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    const use = document.createElementNS(icon.namespaceURI, "use");
    icon.setAttribute("aria-hidden", "true");
    use.setAttribute("href", "/icons/portal.svg#" + name);
    icon.append(use);
    return icon;
}

function link(label, route) {
    const anchor = document.createElement("a");
    anchor.href = route;
    anchor.textContent = label;
    return anchor;
}

function renderFavorites() {
    const saved = new Set(prefs.favorites());
    const navigation = byId("favorites");
    navigation.replaceChildren();
    for (const id of saved) {
        const service = catalog.get(id);
        if (!service) continue;
        const label = { "virtual-networks": "Virtual network", "load-balancers": "Load balancer" }[service.Id];
        const anchor = link(label ?? service.Name, service.Route);
        anchor.prepend(serviceIcon(service.Symbol));

        if (location.pathname === service.Route) anchor.setAttribute("aria-current", "page");
        navigation.append(anchor);
    }
    if (!navigation.children.length) navigation.textContent = "No favorites. Add services from All services.";
    for (const button of document.querySelectorAll("[data-favorite]"))
        button.setAttribute("aria-pressed", saved.has(button.dataset.favorite));
}

for (const button of document.querySelectorAll("[data-favorite]")) {
    button.addEventListener("click", () => {
        const service = catalog.get(button.dataset.favorite);
        prefs.toggleFavorite(service.Id);
        const added = prefs.favorites().includes(service.Id);
        renderFavorites();
        addNotification(`${service.Name} ${added ? "added to" : "removed from"} favorites.`);
    });
}
renderFavorites();
byId("restore-training-favorites").addEventListener("click", () => {
    if (!window.confirm("Replace your current service favorites with the training profile?")) return;
    prefs.restoreTrainingFavorites();
    renderFavorites();
    addNotification("Training service favorites restored.");
});

const panelButtons = [...document.querySelectorAll("[data-panel]")];
const menuButton = panelButtons.find(button => button.dataset.panel === "portal-menu");
const menu = byId("portal-menu");
const desktop = matchMedia("(min-width: 1000px)");
let docked = false;
function setDocked() {
    docked = desktop.matches && prefs.menuOpen;
    if (activeButton === menuButton) closePanel();
    document.body.classList.toggle("menu-docked", docked);
    menu.hidden = !docked;
    menuButton.setAttribute("aria-expanded", String(docked));
}
function toggleDockedMenu() {
    menu.hidden = !menu.hidden;
    document.body.classList.toggle("menu-docked", !menu.hidden);
    menuButton.setAttribute("aria-expanded", String(!menu.hidden));
    if (!menu.hidden) menu.querySelector("[data-close]").focus();
    else menuButton.focus();
}
let activeButton;
function closePanel(restoreFocus = false) {
    if (!activeButton) return;
    byId(activeButton.dataset.panel).hidden = true;
    activeButton.setAttribute("aria-expanded", "false");
    if (restoreFocus) activeButton.focus();
    activeButton = undefined;
}
function openPanel(button, focus = true) {
    closePanel();
    closeSearch();
    activeButton = button;
    const panel = byId(button.dataset.panel);
    panel.hidden = false;
    button.setAttribute("aria-expanded", "true");
    if (focus) panel.querySelector("[data-close]")?.focus();
}
for (const button of panelButtons) {
    button.addEventListener("click", () => {
        if (docked && button === menuButton) toggleDockedMenu();
        else if (activeButton === button) closePanel(true);
        else openPanel(button);
    });
}
document.querySelectorAll("[data-close]").forEach(button =>
    button.addEventListener("click", () => {
        if (docked && menu.contains(button)) toggleDockedMenu();
        else closePanel(true);
    }));

function addNotification(message) {
    const item = document.createElement("li");
    item.textContent = message + " ";
    const dismiss = document.createElement("button");
    dismiss.type = "button";
    dismiss.textContent = "Dismiss";
    dismiss.setAttribute("aria-label", "Dismiss " + message);
    dismiss.addEventListener("click", () => {
        item.remove();
        byId("notification-empty").hidden = byId("notification-items").children.length > 0;
        (byId("notification-items").querySelector("button") ?? byId("notifications").querySelector("[data-close]")).focus();
    });
    item.append(dismiss);
    byId("notification-items").prepend(item);
    byId("notification-empty").hidden = true;
}
if (notification) addNotification(notification);

for (const input of document.querySelectorAll('[name="theme"]')) {
    input.checked = input.value === prefs.theme;
    input.addEventListener("change", () => {
        prefs.theme = input.value;
        document.documentElement.dataset.theme = prefs.theme;
    });
}
const remember = byId("remember-menu");
remember.checked = prefs.menuOpen;
remember.addEventListener("change", () => {
    prefs.menuOpen = remember.checked;
    setDocked();
});
desktop.addEventListener("change", setDocked);

const search = byId("search");
let searchPrefixTime = 0;
document.addEventListener("keydown", event => {
    if (event.repeat || event.ctrlKey || event.metaKey || event.altKey ||
        event.target.closest?.("input, textarea, select, [contenteditable]")) return;
    const now = performance.now();
    if (event.key === "/" && searchPrefixTime && now - searchPrefixTime < 1000) {
        event.preventDefault();
        search.focus();
    }
    searchPrefixTime = event.key.toLowerCase() === "g" ? now : 0;
});
const results = byId("search-results");
let resultLinks = [];
let selected = -1;
function closeSearch() {
    results.hidden = true;
    search.setAttribute("aria-expanded", "false");
    resultLinks = [];
    selected = -1;
}
function appendResults(title, entries) {
    if (!entries.length) return;
    const heading = document.createElement("h3");
    heading.textContent = title;
    results.append(heading);
    for (const entry of entries) {
        const anchor = link(entry.ContextLabel ? entry.Name + " · " + entry.ContextLabel : entry.Name, entry.Route);
        if (title === "Documentation (external)") anchor.rel = "noreferrer";
        if (entry.Symbol || entry.ContextLabel) anchor.prepend(serviceIcon(entry.Symbol ?? "svc-resource-groups"));
        anchor.addEventListener("keydown", handleSearchKey);
        resultLinks.push(anchor);
        results.append(anchor);
    }
}
let recentServices = [];
try {
    const ids = JSON.parse(localStorage.getItem('azurescope.recent-services') || '[]');
    if (Array.isArray(ids)) recentServices = ids.filter(id => catalog.has(id)).slice(0, 6);
    const current = services.find(service => service.Route === location.pathname);
    if (current) {
        recentServices = [current.Id, ...recentServices.filter(id => id !== current.Id)].slice(0, 6);
        localStorage.setItem('azurescope.recent-services', JSON.stringify(recentServices));
    }
} catch { /* Browser preferences are optional. */ }
function renderSearch() {
    if (!search.value.trim()) {
        closeSearch();
        if (recentServices.length) {
            results.replaceChildren();
            appendResults('Recent services', recentServices.map(id => catalog.get(id)));
            results.hidden = false;
            search.setAttribute("aria-expanded", "true");
        }
        return;
    }
    closePanel();
    results.replaceChildren();
    resultLinks = [];
    selected = -1;
    const matches = searchEntries(services, search.value).slice(0, 6);
    appendResults("Services", matches);
    appendResults("Resources", searchEntries(resources, search.value).slice(0, 6));
    appendResults("Navigation", searchEntries(destinations, search.value));
    appendResults("Documentation (external)", matches.map(item => ({
        Name: item.Name + " — Microsoft Learn", Route: item.Documentation
    })));
    if (!resultLinks.length) results.textContent = "No matching services or documentation.";
    results.hidden = false;
    search.setAttribute("aria-expanded", "true");
}
function handleSearchKey(event) {
    if (results.hidden) return;
    if (event.key === "Enter" && event.target === search && resultLinks.length) {
        event.preventDefault();
        resultLinks[Math.max(0, selected)].click();
    }
    if (!["ArrowUp", "ArrowDown"].includes(event.key) || !resultLinks.length) return;
    event.preventDefault();
    selected = resultLinks.indexOf(document.activeElement);
    const move = event.key === "ArrowDown" ? 1 : -1;
    if (selected < 0) selected = move > 0 ? -1 : 0;
    selected = (selected + move + resultLinks.length) % resultLinks.length;
    resultLinks[selected].focus();
}
search.addEventListener("input", renderSearch);
search.addEventListener("focus", renderSearch);
search.addEventListener("keydown", handleSearchKey);
document.addEventListener("keydown", event => {
    if (event.key !== "Escape") return;
    if (!results.hidden) {
        search.focus();
        closeSearch();
    } else closePanel(true);
});
document.addEventListener("click", event => {
    if (!event.target.closest("#global-search")) closeSearch();
    if (activeButton && !event.target.closest("[data-panel]") &&
        !event.composedPath().includes(byId(activeButton.dataset.panel))) closePanel();
});
setDocked();

const filter = byId("service-filter");
if (filter) {
    let category = "";
    const buttons = [...document.querySelectorAll("[data-category]")];
    function filterServices() {
        const matches = new Set((filter.value.trim() ? searchEntries(services, filter.value) : services).map(item => item.Id));
        let shown = 0;
        for (const group of document.querySelectorAll("[data-service-group]")) {
            let count = 0;
            for (const row of group.querySelectorAll("[data-service-row]")) {
                const service = catalog.get(row.dataset.serviceRow);
                row.hidden = !matches.has(service.Id) || Boolean(category && service.Category !== category);
                if (!row.hidden) count++;
            }
            group.hidden = count === 0;
            shown += count;
        }
        byId("no-services").hidden = shown > 0;
    }
    filter.addEventListener("input", filterServices);
    for (const button of buttons) {
        button.addEventListener("click", () => {
            category = button.dataset.category;
            buttons.forEach(item => item.setAttribute("aria-pressed", item === button));
            filterServices();
        });
    }
}
initializeResourceViews();

const home = byId("home-resources");
if (home) {
    const tabs = [...home.querySelectorAll('[role="tab"]')];
    function selectTab(selected, focus = false) {
        for (const tab of tabs) {
            const active = tab === selected;
            tab.setAttribute("aria-selected", String(active));
            tab.tabIndex = active ? 0 : -1;
            byId(tab.getAttribute("aria-controls")).hidden = !active;
        }
        if (focus) selected.focus();
    }
    for (const [index, tab] of tabs.entries()) {
        tab.addEventListener("click", () => selectTab(tab));
        tab.addEventListener("keydown", event => {
            const target = { ArrowLeft: 1 - index, ArrowRight: 1 - index, Home: 0, End: 1 }[event.key];
            if (target === undefined) return;
            event.preventDefault();
            selectTab(tabs[target], true);
        });
    }
    const valid = new Set(resources.map(resource => resource.Route.split("/").at(-1)));
    const favorites = new Set(prefs.resourceFavorites().filter(id => valid.has(id)));
    const buttons = [...home.querySelectorAll("[data-resource-favorite]")];
    const rows = [...home.querySelectorAll("[data-favorite-resource-row]")];
    function renderResourceFavorites() {
        for (const button of buttons)
            button.setAttribute("aria-pressed", String(favorites.has(button.dataset.resourceFavorite)));
        for (const row of rows) row.hidden = !favorites.has(row.dataset.favoriteResourceRow);
        byId("no-favorite-resources").hidden = favorites.size > 0;
    }
    for (const button of buttons) {
        button.addEventListener("click", () => {
            const id = button.dataset.resourceFavorite;
            if (!favorites.delete(id)) favorites.add(id);
            prefs.writeResourceFavorites(favorites);
            renderResourceFavorites();
            if (button.closest("tr").hidden) byId("favorite-tab").focus();
        });
    }
    renderResourceFavorites();
}

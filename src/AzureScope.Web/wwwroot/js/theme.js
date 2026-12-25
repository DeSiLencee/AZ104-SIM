try {
    if (localStorage.getItem("azurescope.theme") === "dark")
        document.documentElement.dataset.theme = "dark";
} catch {
    // The light theme remains available when storage is restricted.
}

window.addEventListener("pageshow", event => { if (event.persisted) location.reload(); });

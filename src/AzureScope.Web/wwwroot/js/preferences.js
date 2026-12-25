export function preferences(storage, defaultFavorites = []) {
    function read(key, fallback) {
        try { return storage.getItem("azurescope." + key) ?? fallback; }
        catch { return fallback; }
    }

    function write(key, value) {
        try { storage.setItem("azurescope." + key, value); }
        catch { /* Keep preferences in memory when persistence is unavailable. */ }
    }

    let favorites;
    try {
        const saved = JSON.parse(read("favorites", JSON.stringify(defaultFavorites)));
        favorites = new Set(Array.isArray(saved) ? saved.filter(id => typeof id === "string") : []);
    } catch { favorites = new Set(); }

    let theme = read("theme", "light") === "dark" ? "dark" : "light";
    let menuOpen = read("menu", "true") === "true";

    return {
        favorites: () => [...favorites],
        restoreTrainingFavorites() {
            favorites = new Set(defaultFavorites);
            write("favorites", JSON.stringify([...favorites]));
        },
        resourceFavorites() {
            try {
                const saved = JSON.parse(read("resource-favorites", "[]"));
                return Array.isArray(saved) ? saved.filter(id => typeof id === "string") : [];
            } catch { return []; }
        },
        writeResourceFavorites(ids) {
            write("resource-favorites", JSON.stringify([...ids]));
        },
        toggleFavorite(id) {
            if (!favorites.delete(id)) favorites.add(id);
            write("favorites", JSON.stringify([...favorites]));
        },
        get theme() { return theme; },
        set theme(value) {
            theme = value === "dark" ? "dark" : "light";
            write("theme", theme);
        },
        get menuOpen() { return menuOpen; },
        set menuOpen(value) {
            menuOpen = Boolean(value);
            write("menu", String(menuOpen));
        }
    };
}

export function searchEntries(entries, query) {
    const term = query.trim().toLowerCase();
    if (!term) return [];
    return entries.map(entry => {
        const name = entry.Name.toLowerCase();
        const aliases = entry.Aliases ?? [];
        const rank = name === term ? 0 : aliases.includes(term) ? 1 :
            name.startsWith(term) ? 2 : name.includes(term) ? 3 :
            aliases.some(alias => alias.includes(term)) ? 4 : 5;
        return { entry, rank };
    }).filter(result => result.rank < 5)
        .sort((a, b) => a.rank - b.rank || a.entry.Name.localeCompare(b.entry.Name))
        .map(result => result.entry);
}

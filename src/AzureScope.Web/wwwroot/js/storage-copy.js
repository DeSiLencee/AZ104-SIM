for (const button of document.querySelectorAll("[data-copy-local]")) {
    button.addEventListener("click", async () => {
        const field = button.previousElementSibling;
        try {
            await navigator.clipboard.writeText(field.value);
            button.textContent = "Copied";
        } catch {
            field.select();
            button.textContent = "Use Ctrl+C or Command+C";
        }
    });
}

document.querySelector(".training-search")?.addEventListener("submit", (event) => {
  event.currentTarget.querySelector("output").textContent = "Searching…";
});

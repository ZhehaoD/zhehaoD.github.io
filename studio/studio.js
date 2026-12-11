const studio = document.querySelector(".studio");
const hotspots = studio.querySelector(".hotspots");
const panes = new Map(Array.from(studio.querySelectorAll("[data-pane]"), (pane) => [pane.dataset.pane, pane]));
const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
let player;
let playerLoad;

function applyUnityView(view, animate) {
  player?.SendMessage("Studio Camera", "SetView", `${view}:${animate && !reducedMotion.matches ? "move" : "snap"}`);
}

function loadUnity() {
  const build = window.unityStudioBuild;
  if (!build || playerLoad) return;

  const loader = document.createElement("script");
  loader.src = build.loaderUrl;
  playerLoad = new Promise((resolve, reject) => {
    loader.addEventListener("load", resolve, { once: true });
    loader.addEventListener("error", reject, { once: true });
    document.head.append(loader);
  })
    .then(() => createUnityInstance(document.querySelector("#unity-canvas"), build.config))
    .then((instance) => {
      player = instance;
      applyUnityView(studio.dataset.view, false);
      studio.classList.add("has-unity");
    })
    .catch(() => {
      loader.remove();
      playerLoad = undefined;
    });
}

function selectView(view) {
  const pane = panes.get(view);
  if (!pane) return;

  studio.dataset.view = view;
  for (const item of panes.values()) item.hidden = item !== pane;
  hotspots.hidden = view !== "room";
  applyUnityView(view, true);
  if (view === "room") loadUnity();

  const heading = pane.querySelector("h1, h2");
  heading.tabIndex = -1;
  heading.focus({ preventScroll: true });
}

document.addEventListener("click", (event) => {
  const viewButton = event.target.closest("button[data-view-target]");
  if (viewButton) {
    selectView(viewButton.dataset.viewTarget);
    return;
  }

  const demo = event.target.closest(".demo-button");
  if (demo) {
    const result = document.getElementById(demo.getAttribute("aria-controls"));
    result.hidden = !result.hidden;
    demo.setAttribute("aria-expanded", String(!result.hidden));
  }
});

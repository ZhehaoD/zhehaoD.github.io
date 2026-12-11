const studio = document.querySelector(".studio");
const intro = studio.querySelector(".intro");
const enter = intro.querySelector(".action");
const status = intro.querySelector(".status");
const canvas = document.querySelector("#unity-canvas");
const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");

async function enterStudio() {
  enter.disabled = true;
  status.textContent = "Loading the studio…";

  const build = window.unityStudioBuild;
  const loader = document.createElement("script");
  const events = new AbortController();
  let player;
  let timeout;

  try {
    if (!build) throw new Error("Studio build not found");
    const ready = new Promise((resolve) => {
      document.addEventListener("studio-player-ready", resolve, { once: true, signal: events.signal });
    });

    loader.src = build.loaderUrl;
    const loaded = new Promise((resolve, reject) => {
      loader.addEventListener("load", resolve, { once: true });
      loader.addEventListener("error", reject, { once: true });
      document.head.append(loader);
    }).then(() => createUnityInstance(canvas, build.config, (progress) => {
      if (!events.signal.aborted) status.textContent = `Loading the studio… ${Math.round(progress * 100)}%`;
    })).then((instance) => {
      if (events.signal.aborted) {
        return instance.Quit();
      }
      player = instance;
    });

    const deadline = new Promise((_, reject) => {
      timeout = setTimeout(() => reject(new Error("Studio startup timed out")), 60000);
    });
    await Promise.race([Promise.all([ready, loaded]), deadline]);

    const updateMotion = () => player.SendMessage("Studio Portfolio", "SetMotion", reducedMotion.matches ? "off" : "on");
    updateMotion();
    reducedMotion.addEventListener("change", updateMotion);
    studio.classList.add("has-unity");
    intro.hidden = true;
    canvas.inert = false;
    canvas.focus({ preventScroll: true });
  } catch {
    loader.remove();
    player?.Quit().catch(() => {});
    enter.disabled = false;
    status.textContent = "The studio could not start. Try again.";
  } finally {
    clearTimeout(timeout);
    events.abort();
  }
}

enter.addEventListener("click", enterStudio);

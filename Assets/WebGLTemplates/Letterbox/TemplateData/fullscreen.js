// Page-side fullscreen for the Letterbox template: keeps the canvas at the build's aspect ratio, toggles fullscreen
// with a key of the page's own (the game uses Esc) and, with DISABLE_ESC_EXIT, keeps Esc for the game while fullscreen.
(function () {
  const config = window.webBuild;
  const container = document.getElementById("unity-container");

  // "16:9", "1.6" or "free"; null fills the whole page
  function parseAspect(text) {
    const [width, height = 1] = text.split(":").map(Number);
    return text === "free" || !(width / height > 0) ? null : width / height;
  }

  const aspect = parseAspect(config.aspect);
  if (aspect) {
    container.classList.add("letterbox");
    container.style.setProperty("--aspect", aspect);
  }

  // Fullscreens the container rather than the canvas (unityInstance.SetFullscreen), so the CSS letterbox still applies.
  function toggleFullscreen() {
    if (document.fullscreenElement) document.exitFullscreen();
    else container.requestFullscreen().catch((error) => console.warn("[webBuild] Fullscreen refused:", error.message));
  }

  // The browser leaves fullscreen on Esc before the page sees the key. The Keyboard Lock API hands Esc to the page
  // instead, and the browser then leaves fullscreen on a long Esc press. Chromium only, and only in a top-level page.
  document.addEventListener("fullscreenchange", () => {
    if (!config.disableEscExit || !navigator.keyboard) return;
    if (document.fullscreenElement) {
      navigator.keyboard.lock(["Escape"]).catch((error) => console.warn("[webBuild] Esc stays the browser's:", error.message));
    } else {
      navigator.keyboard.unlock();
    }
  });

  // The physical key left of 1, on any layout (` on US, º on Spanish, ^ on German keyboards): event.key would miss it
  // where ` is a dead key. With Ctrl, Alt or Cmd held it goes to the game as usual.
  function isFullscreenKey(event) {
    return event.code === "Backquote" && !event.ctrlKey && !event.altKey && !event.metaKey;
  }

  // Capture phase on window, registered before the Unity loader runs: the toggle key never reaches the game.
  for (const type of ["keydown", "keyup"]) {
    window.addEventListener(type, (event) => {
      if (!isFullscreenKey(event)) return;
      event.preventDefault();
      event.stopImmediatePropagation();
      if (type === "keydown" && !event.repeat) toggleFullscreen();
    }, true);
  }

  config.toggleFullscreen = toggleFullscreen;
})();

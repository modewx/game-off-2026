// localStorage for SaveStore: written at once, and kept when a new upload moves the build's URL
addToLibrary({
  SaveStoreRead__deps: ["$UTF8ToString", "$stringToNewUTF8"],
  SaveStoreRead: (key) => {
    let text = null;
    try { text = localStorage.getItem(UTF8ToString(key)); } catch (e) {}
    return text === null ? 0 : stringToNewUTF8(text);
  },

  SaveStoreWrite__deps: ["$UTF8ToString"],
  SaveStoreWrite: (key, text) => {
    try { localStorage.setItem(UTF8ToString(key), UTF8ToString(text)); } catch (e) { console.warn("save failed", e); }
  },

  SaveStoreDelete__deps: ["$UTF8ToString"],
  SaveStoreDelete: (key) => {
    try { localStorage.removeItem(UTF8ToString(key)); } catch (e) {}
  },

  // a hidden page stops Unity's frame loop, so this calls in: SendMessage runs the C# method before the handler returns
  SaveStoreWhenHidden__deps: ["$UTF8ToString"],
  SaveStoreWhenHidden: (objectName, method) => {
    const name = UTF8ToString(objectName), call = UTF8ToString(method);
    const send = () => SendMessage(name, call);
    document.addEventListener("visibilitychange", () => { if (document.visibilityState === "hidden") send(); });
    window.addEventListener("pagehide", send);
  },
});

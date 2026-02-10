window.rdfFullscreen = {
  async enter() {
    const el = document.documentElement;
    if (!el || document.fullscreenElement) return;

    try {
      if (el.requestFullscreen) await el.requestFullscreen();
    } catch {
      // ignored
    }
  },
  async exit() {
    if (!document.fullscreenElement) return;
    try {
      if (document.exitFullscreen) await document.exitFullscreen();
    } catch {
      // ignored
    }
  }
};

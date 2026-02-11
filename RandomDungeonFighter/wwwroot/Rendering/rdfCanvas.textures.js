window.rdfCanvasTextures = window.rdfCanvasTextures || (() => {
  function ensureTextures(state) {
    // rock
    if (!state.textures.rock) {
      const img = new Image();
      state.textures.rock = img;
      state.textures.rockReady = true;
      img.onload = () => {
        state.textures.rockReady = true;
        try { console.log('[rdfCanvas] Rock texture loaded:', img.src); } catch { }
      };
      img.onerror = () => {
        state.textures.rockReady = true;
        try { console.warn('[rdfCanvas] Rock texture failed to load:', img.src); } catch { }
      };
      img.src = new URL('images/SingleRock.png?v=' + Date.now(), document.baseURI).toString();
      try { console.log('[rdfCanvas] Rock texture loading:', img.src); } catch { }
    }

    // wall band
    if (!state.textures.wallBand) {
      const img = new Image();
      state.textures.wallBand = img;
      state.textures.wallBandReady = true;
      img.onload = () => {
        try { console.log('[rdfCanvas] Wall band texture loaded:', img.src); } catch { }
      };
      img.onerror = () => {
        try { console.warn('[rdfCanvas] Wall band texture failed to load:', img.src); } catch { }
      };
      img.src = new URL('images/Wall.png?v=' + Date.now(), document.baseURI).toString();
      try { console.log('[rdfCanvas] Wall band texture loading:', img.src); } catch { }
    }

    // floor
    if (!state.textures.floor) {
      const img = new Image();
      state.textures.floor = img;
      state.textures.floorReady = true;
      img.onload = () => {
        try { console.log('[rdfCanvas] Floor texture loaded:', img.src); } catch { }
      };
      img.onerror = () => {
        try { console.warn('[rdfCanvas] Floor texture failed to load:', img.src); } catch { }
      };
      img.src = new URL('images/SingleTile.png?v=' + Date.now(), document.baseURI).toString();
      try { console.log('[rdfCanvas] Floor texture loading:', img.src); } catch { }
    }

    // player
    if (!state.textures.player) {
      const img = new Image();
      state.textures.player = img;
      state.textures.playerReady = true;
      img.onload = () => {
        try { console.log('[rdfCanvas] Player sprite loaded:', img.src); } catch { }
      };
      img.onerror = () => {
        try { console.warn('[rdfCanvas] Player sprite failed to load:', img.src); } catch { }
      };
      img.src = new URL('images/Wizard_transparent.png?v=' + Date.now(), document.baseURI).toString();
      try { console.log('[rdfCanvas] Player sprite loading:', img.src); } catch { }
    }
  }

  return { ensureTextures };
})();

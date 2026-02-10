window.rdfMovement = {
  start(dotNetRef) {
    let last = performance.now();

    function frame(now) {
      const dt = Math.max(0, (now - last) / 1000);
      last = now;

      try {
        dotNetRef.invokeMethodAsync('Tick', dt);
      } catch {
        return; // circuit likely closed
      }
      requestAnimationFrame(frame);
    }

    requestAnimationFrame(frame);
  }
};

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

// Canvas renderer
const __rdfCanvasState = new Map();

function __rdfGetCanvas(canvasId) {
  return typeof canvasId === 'string' ? document.getElementById(canvasId) : canvasId;
}

function __rdfResizeCanvasToDisplaySize(canvas) {
  const dpr = window.devicePixelRatio || 1;
  const rect = canvas.getBoundingClientRect();
  const displayWidth = Math.max(1, Math.floor(rect.width * dpr));
  const displayHeight = Math.max(1, Math.floor(rect.height * dpr));

  if (canvas.width !== displayWidth || canvas.height !== displayHeight) {
    canvas.width = displayWidth;
    canvas.height = displayHeight;
    return true;
  }

  return false;
}

function __rdfGetState(canvasId) {
  let state = __rdfCanvasState.get(canvasId);
  if (!state) {
    state = {
      ctx: null,
      map: null,
      logged: false,
      textures: {
        rock: null,
        rockReady: false,
        floor: null,
        floorReady: false,
        player: null,
        playerReady: false
      },
      debug: {
        rockDrawCount: 0,
        rockFallbackCount: 0,
        lastRockLogMs: 0
      },
      // camera in map pixel coords
      camX: 0,
      camY: 0,
      // fixed tile size in CSS px (scaled by DPR via backing buffer)
      tileSize: 24,
      // camera dead-zone margin in px
      scrollMargin: 480
    };
    __rdfCanvasState.set(canvasId, state);
  }
  return state;
}

function __rdfClamp(v, min, max) {
  return Math.max(min, Math.min(max, v));
}

window.rdfCanvas = {
  hasCanvas(canvasId) {
    try {
      const canvas = __rdfGetCanvas(canvasId);
      return !!(canvas && typeof canvas.getContext === 'function');
    } catch {
      return false;
    }
  },
  setScrollMargin(canvasId, scrollMargin) {
    const state = __rdfGetState(canvasId);
    const v = Number(scrollMargin);
    if (!Number.isFinite(v)) return;
    state.scrollMargin = Math.max(0, Math.floor(v));
  },
    init(canvasId) {
        console.log('Start Canvase Init');
    const canvas = __rdfGetCanvas(canvasId);
        if (!canvas || typeof canvas.getContext !== 'function') {
            try { console.warn('[rdfCanvas] init aborted: canvas missing or no getContext', { canvasId, canvasFound: !!canvas }); } catch { }
            return;
        }
        console.log('Canvas exists');
    try { console.log('[rdfCanvas] init called:', canvasId); } catch { }
    const state = __rdfGetState(canvasId);
    state.ctx = canvas.getContext('2d');
    __rdfResizeCanvasToDisplaySize(canvas);

    // Lazy-load textures
    try {
      // if rock is null, always (re)attempt to load
      if (!state.textures.rock) {
        const img = new Image();
        // Store immediately so render() can see a non-null object even before onload.
        state.textures.rock = img;
        // Mark that we've begun the load attempt.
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

      // floor texture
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

      // player sprite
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
    } catch {
      // ignored
    }
  },
  setMap(canvasId, mapW, mapH, tiles, doors, tileSize) {
    const state = __rdfGetState(canvasId);
    state.tileSize = tileSize || state.tileSize;
    state.map = { w: mapW, h: mapH, tiles, doors: doors || [] };
    state.camX = 0;
    state.camY = 0;
    state.logged = false;
    if (state.debug) {
      state.debug.rockDrawCount = 0;
      state.debug.rockFallbackCount = 0;
      state.debug.lastRockLogMs = 0;
    }
  },
  render(canvasId, x01, y01, name) {
    const canvas = __rdfGetCanvas(canvasId);
    if (!canvas || typeof canvas.getContext !== 'function') return;
    const state = __rdfGetState(canvasId);

    __rdfResizeCanvasToDisplaySize(canvas);
    const ctx = state.ctx || canvas.getContext('2d');
    if (!ctx) return;
    state.ctx = ctx;

    const w = canvas.width;
    const h = canvas.height;

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#e5e7eb';
    ctx.fillRect(0, 0, w, h);

    const map = state.map;
    if (!map || !map.tiles || !map.tiles.length) {
      return;
    }

    const cell = state.tileSize;
    const mapPxW = cell * map.w;
    const mapPxH = cell * map.h;
    const playerPxX = __rdfClamp(x01, 0, 1) * mapPxW;
    const playerPxY = __rdfClamp(y01, 0, 1) * mapPxH;

    const maxCamX = Math.max(0, mapPxW - w);
    const maxCamY = Math.max(0, mapPxH - h);

    // Dead-zone edge scrolling. Only move camera when player is near the edges.
    const margin = Math.min(state.scrollMargin, Math.floor(Math.min(w, h) * 0.35));
    const playerScreenX = playerPxX - state.camX;
    const playerScreenY = playerPxY - state.camY;

    if (playerScreenX < margin) state.camX = Math.floor(playerPxX - margin);
    else if (playerScreenX > w - margin) state.camX = Math.floor(playerPxX - (w - margin));

    if (playerScreenY < margin) state.camY = Math.floor(playerPxY - margin);
    else if (playerScreenY > h - margin) state.camY = Math.floor(playerPxY - (h - margin));

    state.camX = __rdfClamp(state.camX, 0, maxCamX);
    state.camY = __rdfClamp(state.camY, 0, maxCamY);

    const startX = Math.max(0, Math.floor(state.camX / cell));
    const startY = Math.max(0, Math.floor(state.camY / cell));
    const endX = Math.min(map.w, startX + Math.ceil(w / cell) + 2);
    const endY = Math.min(map.h, startY + Math.ceil(h / cell) + 2);

    // Draw visible tiles.
    for (let y = startY; y < endY; y++) {
      const rowBase = y * map.w;
      for (let x = startX; x < endX; x++) {
        const t = map.tiles[rowBase + x] | 0;
        const dx = x * cell - state.camX;
        const dy = y * cell - state.camY;

        // Walls
        if (t === 0) {
          const rock = state.textures && state.textures.rock;
          if (!state.logged) {
            state.logged = true;
            try {
              console.log('[rdfCanvas] wall branch state snapshot', {
                canvasId,
                hasMap: !!state.map,
                tileSize: state.tileSize,
                textures: {
                  rock: !!(state.textures && state.textures.rock),
                  rockReady: !!(state.textures && state.textures.rockReady),
                  rockComplete: !!(state.textures && state.textures.rock && state.textures.rock.complete),
                  rockSrc: (state.textures && state.textures.rock && state.textures.rock.src) || null
                },
                debug: state.debug
              });
            } catch {
              // ignored
            }
          }
          if (!rock) {
            if (state.debug) state.debug.rockFallbackCount++;
          } else if (rock && rock.complete) {
            ctx.drawImage(rock, dx, dy, cell, cell);
            if (state.debug) {
              state.debug.rockDrawCount++;
              const now = performance.now();
              if (now - state.debug.lastRockLogMs > 1000) {
                state.debug.lastRockLogMs = now;
                try {
                  console.log('[rdfCanvas] drew rock texture', {
                    canvasId,
                    rockSrc: rock.src,
                    rockComplete: rock.complete,
                    draws: state.debug.rockDrawCount,
                    fallbacks: state.debug.rockFallbackCount
                  });
                } catch {
                  // ignored
                }
              }
            }
          } else {
            ctx.fillStyle = '#6b7280';
            ctx.fillRect(dx, dy, cell, cell);
            if (state.debug) state.debug.rockFallbackCount++;
          }
        }
        // Floors / passageways
        else {
          const floor = state.textures && state.textures.floor;
          if (floor && floor.complete) {
            ctx.drawImage(floor, dx, dy, cell, cell);
          } else {
            ctx.fillStyle = '#f3f4f6';
            ctx.fillRect(dx, dy, cell, cell);
          }
        }
      }
    }

    // Doors (visible only)
    if (map.doors && map.doors.length) {
      ctx.fillStyle = '#f59e0b';
      for (const d of map.doors) {
        const x = d[0];
        const y = d[1];
        if (x < startX || x >= endX || y < startY || y >= endY) continue;
        ctx.fillRect(x * cell - state.camX + cell * 0.25, y * cell - state.camY + cell * 0.25, cell * 0.5, cell * 0.5);
      }
    }

    // Player
    const px = playerPxX - state.camX;
    const py = playerPxY - state.camY;
    const playerImg = state.textures && state.textures.player;
    if (playerImg && playerImg.complete) {
      const size = Math.max(32, Math.floor(cell * 4));
      ctx.drawImage(playerImg, px - size / 2, py - size / 2, size, size);
    } else {
      ctx.fillStyle = '#2563eb';
      ctx.beginPath();
      ctx.arc(px, py, Math.max(12, Math.floor(cell * 2)), 0, Math.PI * 2);
      ctx.fill();
    }

    const label = (name && name.length ? name[0] : '@').toUpperCase();
    ctx.fillStyle = '#ffffff';
    ctx.font = 'bold 12px system-ui, -apple-system, Segoe UI, Roboto, Arial';
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(label, px, py + 0.5);
  }
};

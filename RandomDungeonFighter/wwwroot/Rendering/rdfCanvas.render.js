// Canvas renderer core (state + draw loop)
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
      camX: 0,
      camY: 0,
      tileSize: 24,
      scrollMargin: 480,
      cameraMode: 'deadzone'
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
  setCameraMode(canvasId, mode) {
    const state = __rdfGetState(canvasId);
    state.cameraMode = mode === 'centered' ? 'centered' : 'deadzone';
  },
  init(canvasId) {
    console.log('Start Canvase Init');
    const canvas = __rdfGetCanvas(canvasId);
    if (!canvas || typeof canvas.getContext !== 'function') {
      try {
        console.warn('[rdfCanvas] init aborted: canvas missing or no getContext', { canvasId, canvasFound: !!canvas });
      } catch {
        // ignored
      }
      return;
    }
    console.log('Canvas exists');
    try {
      console.log('[rdfCanvas] init called:', canvasId);
    } catch {
      // ignored
    }

    const state = __rdfGetState(canvasId);
    state.ctx = canvas.getContext('2d');
    __rdfResizeCanvasToDisplaySize(canvas);

    try {
      if (window.rdfCanvasTextures && window.rdfCanvasTextures.ensureTextures) {
        window.rdfCanvasTextures.ensureTextures(state);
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

    // Camera
    try {
      if (window.rdfCanvasCamera) {
        if (state.cameraMode === 'centered' && window.rdfCanvasCamera.updateCameraCentered)
          window.rdfCanvasCamera.updateCameraCentered(state, playerPxX, playerPxY, w, h, mapPxW, mapPxH);
        else if (window.rdfCanvasCamera.updateCameraDeadZone)
          window.rdfCanvasCamera.updateCameraDeadZone(state, playerPxX, playerPxY, w, h, mapPxW, mapPxH);
      }
    } catch {
      // ignored
    }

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
          } else {
            ctx.fillStyle = '#6b7280';
            ctx.fillRect(dx, dy, cell, cell);
            if (state.debug) state.debug.rockFallbackCount++;
          }
        } else {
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

    if (map.doors && map.doors.length) {
      ctx.fillStyle = '#f59e0b';
      for (const d of map.doors) {
        const x = d[0];
        const y = d[1];
        if (x < startX || x >= endX || y < startY || y >= endY) continue;
        ctx.fillRect(x * cell - state.camX + cell * 0.25, y * cell - state.camY + cell * 0.25, cell * 0.5, cell * 0.5);
      }
    }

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

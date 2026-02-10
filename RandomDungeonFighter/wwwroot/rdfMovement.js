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
      // camera in map pixel coords
      camX: 0,
      camY: 0,
      // fixed tile size in CSS px (scaled by DPR via backing buffer)
      tileSize: 24,
      // camera dead-zone margin in px
      scrollMargin: 160
    };
    __rdfCanvasState.set(canvasId, state);
  }
  return state;
}

function __rdfClamp(v, min, max) {
  return Math.max(min, Math.min(max, v));
}

window.rdfCanvas = {
  init(canvasId) {
    const canvas = __rdfGetCanvas(canvasId);
    if (!canvas || typeof canvas.getContext !== 'function') return;
    const state = __rdfGetState(canvasId);
    state.ctx = canvas.getContext('2d');
    __rdfResizeCanvasToDisplaySize(canvas);
  },
  setMap(canvasId, mapW, mapH, tiles, doors, tileSize) {
    const state = __rdfGetState(canvasId);
    state.tileSize = tileSize || state.tileSize;
    state.map = { w: mapW, h: mapH, tiles, doors: doors || [] };
    state.camX = 0;
    state.camY = 0;
    state.logged = false;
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
        ctx.fillStyle = (t === 0) ? '#6b7280' : '#f3f4f6';
        ctx.fillRect(x * cell - state.camX, y * cell - state.camY, cell, cell);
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
    ctx.fillStyle = '#2563eb';
    ctx.beginPath();
    ctx.arc(px, py, 10, 0, Math.PI * 2);
    ctx.fill();

    const label = (name && name.length ? name[0] : '@').toUpperCase();
    ctx.fillStyle = '#ffffff';
    ctx.font = 'bold 12px system-ui, -apple-system, Segoe UI, Roboto, Arial';
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(label, px, py + 0.5);
  }
};

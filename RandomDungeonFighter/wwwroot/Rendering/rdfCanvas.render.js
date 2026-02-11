// Canvas renderer core (state + draw loop)
const __rdfCanvasState = new Map();

function __rdfGetCanvas(canvasId) {
  return typeof canvasId === 'string' ? document.getElementById(canvasId) : canvasId;
}

function __rdfDrawDensityBandTexture(state, ctx, map, startX, startY, endX, endY, cell, camX, camY, iso, thicknessPx, img) {
  if (!img || !img.complete) return;

  // Build the contour path.
  const E = {
    top: [0.5, 0],
    right: [1, 0.5],
    bottom: [0.5, 1],
    left: [0, 0.5]
  };

  const segs = {
    0: [],
    1: [['left', 'bottom']],
    2: [['bottom', 'right']],
    3: [['left', 'right']],
    4: [['top', 'right']],
    5: [['top', 'left'], ['bottom', 'right']],
    6: [['top', 'bottom']],
    7: [['top', 'left']],
    8: [['top', 'left']],
    9: [['top', 'bottom']],
    10: [['top', 'right'], ['bottom', 'left']],
    11: [['top', 'right']],
    12: [['left', 'right']],
    13: [['bottom', 'right']],
    14: [['left', 'bottom']],
    15: []
  };

  const path = new Path2D();
  const maxCellX = Math.min(map.w - 1, endX);
  const maxCellY = Math.min(map.h - 1, endY);

  for (let y = startY; y < maxCellY; y++) {
    for (let x = startX; x < maxCellX; x++) {
      const d0 = __rdfDensityAt(map, x, y);
      const d1 = __rdfDensityAt(map, x + 1, y);
      const d2 = __rdfDensityAt(map, x + 1, y + 1);
      const d3 = __rdfDensityAt(map, x, y + 1);

      let idx = 0;
      if (d0 < iso) idx |= 8;
      if (d1 < iso) idx |= 4;
      if (d2 < iso) idx |= 2;
      if (d3 < iso) idx |= 1;

      const s = segs[idx];
      if (!s || s.length === 0) continue;

      const baseX = x * cell - camX;
      const baseY = y * cell - camY;

      for (const [a, b] of s) {
        const [ax, ay] = E[a];
        const [bx, by] = E[b];
        path.moveTo(baseX + ax * cell, baseY + ay * cell);
        path.lineTo(baseX + bx * cell, baseY + by * cell);
      }
    }
  }

  // Use a cached mask canvas to avoid allocating a new (Offscreen)Canvas every frame.
  // Repeated per-frame allocation can destabilize the browser / GPU process.
  const cw = ctx.canvas.width;
  const ch = ctx.canvas.height;

  let mask = state && state._bandMask;
  let m = state && state._bandMaskCtx;
  if (!mask || !m || mask.width !== cw || mask.height !== ch) {
    mask = document.createElement('canvas');
    mask.width = cw;
    mask.height = ch;
    m = mask.getContext('2d');
    if (!m) return;
    if (state) {
      state._bandMask = mask;
      state._bandMaskCtx = m;
    }
  }

  // Ensure a clean state (some canvases can retain non-default composite modes between uses).
  m.setTransform(1, 0, 0, 1, 0, 0);
  m.globalAlpha = 1;
  m.globalCompositeOperation = 'source-over';

  // 1) Draw the band mask (white stroke on transparent background)
  m.clearRect(0, 0, cw, ch);
  m.lineWidth = thicknessPx;
  m.lineCap = 'round';
  m.lineJoin = 'round';
  m.strokeStyle = '#ffffff';
  m.beginPath();
  m.stroke(path);

  // 2) Fill pattern into mask using source-in
  const pat = m.createPattern(img, 'repeat');
  if (!pat) return;
  // Match the main canvas behavior: reset any pattern transform then apply world anchoring.
  __rdfApplyPatternTransform(pat, camX, camY);
  m.globalCompositeOperation = 'source-in';
  m.fillStyle = pat;
  m.fillRect(0, 0, cw, ch);
  m.globalCompositeOperation = 'source-over';

  // 3) Blit onto the main canvas
  ctx.save();
  __rdfResetTransform(ctx);
  ctx.drawImage(mask, 0, 0);
  ctx.restore();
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
      _bandMask: null,
      _bandMaskCtx: null,
      textures: {
        rock: null,
        rockReady: false,
        floor: null,
        floorReady: false,
        wallBand: null,
        wallBandReady: false,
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

function __rdfDensityAt(map, x, y) {
  if (x < 0 || y < 0 || x >= map.w || y >= map.h) return 1;
  return +map.density[(y * map.w) + x];
}

function __rdfLerp(a, b, t) {
  return a + (b - a) * t;
}

function __rdfIsoEdgeT(a, b, iso) {
  const den = (b - a);
  if (!den) return 0.5;
  const t = (iso - a) / den;
  return __rdfClamp(t, 0, 1);
}

function __rdfResetTransform(ctx) {
  // Avoid accumulating translations/scale across frames.
  if (typeof ctx.resetTransform === 'function') ctx.resetTransform();
  else ctx.setTransform(1, 0, 0, 1, 0, 0);
}

function __rdfApplyPatternTransform(pat, camX, camY) {
  // Best-effort: lock pattern to world space so it doesn't "swim" when the camera moves.
  // CanvasPattern.setTransform is supported on modern browsers.
  try {
    if (pat && typeof pat.setTransform === 'function') {
      pat.setTransform(new DOMMatrix().translateSelf(-camX, -camY));
    }
  } catch {
    // ignored
  }
}

function __rdfFillDensityIsosurface(ctx, map, startX, startY, endX, endY, cell, camX, camY, iso, insideIsDensityLessThanIso) {
  // Build a filled path of the chosen isosurface region using Marching Squares.
  // We triangulate each cell into up to 2 triangles (rendered as a polygon path).
  // This avoids segment stitching and is fast enough at our modest resolutions.

  const maxCellX = Math.min(map.w - 1, endX);
  const maxCellY = Math.min(map.h - 1, endY);

  const inside = (d) => insideIsDensityLessThanIso ? (d < iso) : (d > iso);

  for (let y = startY; y < maxCellY; y++) {
    for (let x = startX; x < maxCellX; x++) {
      const d0 = __rdfDensityAt(map, x, y);
      const d1 = __rdfDensityAt(map, x + 1, y);
      const d2 = __rdfDensityAt(map, x + 1, y + 1);
      const d3 = __rdfDensityAt(map, x, y + 1);

      const i0 = inside(d0) ? 1 : 0; // top-left
      const i1 = inside(d1) ? 1 : 0; // top-right
      const i2 = inside(d2) ? 1 : 0; // bottom-right
      const i3 = inside(d3) ? 1 : 0; // bottom-left
      const count = i0 + i1 + i2 + i3;
      if (count === 0) continue;

      const baseX = x * cell - camX;
      const baseY = y * cell - camY;

      // Corner points (local)
      const p0 = [baseX, baseY];
      const p1 = [baseX + cell, baseY];
      const p2 = [baseX + cell, baseY + cell];
      const p3 = [baseX, baseY + cell];

      // Edge intersection points (local), using interpolation.
      // top: p0-p1, right: p1-p2, bottom: p3-p2, left: p0-p3
      const tt = __rdfIsoEdgeT(d0, d1, iso);
      const tr = __rdfIsoEdgeT(d1, d2, iso);
      const tb = __rdfIsoEdgeT(d3, d2, iso);
      const tl = __rdfIsoEdgeT(d0, d3, iso);

      const eTop = [__rdfLerp(p0[0], p1[0], tt), __rdfLerp(p0[1], p1[1], tt)];
      const eRight = [__rdfLerp(p1[0], p2[0], tr), __rdfLerp(p1[1], p2[1], tr)];
      const eBottom = [__rdfLerp(p3[0], p2[0], tb), __rdfLerp(p3[1], p2[1], tb)];
      const eLeft = [__rdfLerp(p0[0], p3[0], tl), __rdfLerp(p0[1], p3[1], tl)];

      // Case index uses same bit layout as contour code:
      // top-left=8, top-right=4, bottom-right=2, bottom-left=1 (inside => bit set).
      const idx = (i0 ? 8 : 0) | (i1 ? 4 : 0) | (i2 ? 2 : 0) | (i3 ? 1 : 0);

      // For each case, add one or two polygons for the inside region.
      // Polygons are expressed as an array of points; we add them to the current path.
      // Ambiguous cases (5,10) choose a split based on average density at cell center.
      let polys = null;

      switch (idx) {
        case 0:
          break;
        case 15:
          polys = [[p0, p1, p2, p3]];
          break;

        case 1: // bl
          polys = [[p3, eBottom, eLeft]];
          break;
        case 2: // br
          polys = [[p2, eRight, eBottom]];
          break;
        case 3: // bl+br
          polys = [[p3, p2, eRight, eLeft]];
          break;
        case 4: // tr
          polys = [[p1, eTop, eRight]];
          break;
        case 6: // tr+br
          polys = [[p1, p2, eBottom, eTop]];
          break;
        case 7: // all but tl
          polys = [[p3, p2, p1, eTop, eLeft]];
          break;
        case 8: // tl
          polys = [[p0, eLeft, eTop]];
          break;
        case 9: // tl+bl
          polys = [[p0, p3, eBottom, eTop]];
          break;
        case 11: // all but tr
          polys = [[p0, p3, p2, eRight, eTop]];
          break;
        case 12: // tl+tr
          polys = [[p0, p1, eRight, eLeft]];
          break;
        case 13: // all but br
          polys = [[p0, p1, p3, eBottom, eRight]];
          break;
        case 14: // all but bl
          polys = [[p0, p1, p2, eBottom, eLeft]];
          break;

        case 5: // tl+br (ambiguous)
        {
          const center = (d0 + d1 + d2 + d3) * 0.25;
          const cInside = inside(center);
          polys = cInside
            ? [[p0, eLeft, eTop], [p2, eRight, eBottom], [eTop, p1, eRight, eBottom, p3, eLeft]]
            : [[p0, eLeft, eTop], [p2, eRight, eBottom]];
          break;
        }
        case 10: // tr+bl (ambiguous)
        {
          const center = (d0 + d1 + d2 + d3) * 0.25;
          const cInside = inside(center);
          polys = cInside
            ? [[p1, eTop, eRight], [p3, eBottom, eLeft], [eTop, p0, eLeft, eBottom, p2, eRight]]
            : [[p1, eTop, eRight], [p3, eBottom, eLeft]];
          break;
        }
      }

      if (!polys) continue;
      for (const poly of polys) {
        if (!poly || poly.length < 3) continue;
        ctx.moveTo(poly[0][0], poly[0][1]);
        for (let i = 1; i < poly.length; i++) ctx.lineTo(poly[i][0], poly[i][1]);
        ctx.closePath();
      }
    }
  }
}

function __rdfDrawDensityContours(ctx, map, startX, startY, endX, endY, cell, camX, camY) {
  // Marching Squares (line contour) at iso=0.
  // For each cell, determine which of the 4 corners are inside (density < 0).
  // Then draw the corresponding line segment(s) along cell edges.
  const iso = 0;

  // Edge midpoints (in local cell coords)
  const E = {
    top: [0.5, 0],
    right: [1, 0.5],
    bottom: [0.5, 1],
    left: [0, 0.5]
  };

  // Segment table: each entry is an array of [edgeA, edgeB] pairs.
  // Ambiguous cases (5, 10) draw two segments.
  const segs = {
    0: [],
    1: [['left', 'bottom']],
    2: [['bottom', 'right']],
    3: [['left', 'right']],
    4: [['top', 'right']],
    5: [['top', 'left'], ['bottom', 'right']],
    6: [['top', 'bottom']],
    7: [['top', 'left']],
    8: [['top', 'left']],
    9: [['top', 'bottom']],
    10: [['top', 'right'], ['bottom', 'left']],
    11: [['top', 'right']],
    12: [['left', 'right']],
    13: [['bottom', 'right']],
    14: [['left', 'bottom']],
    15: []
  };

  ctx.beginPath();

  // We iterate cells, not points, so stop at w-1/h-1.
  const maxCellX = Math.min(map.w - 1, endX);
  const maxCellY = Math.min(map.h - 1, endY);

  for (let y = startY; y < maxCellY; y++) {
    for (let x = startX; x < maxCellX; x++) {
      const d0 = __rdfDensityAt(map, x, y);
      const d1 = __rdfDensityAt(map, x + 1, y);
      const d2 = __rdfDensityAt(map, x + 1, y + 1);
      const d3 = __rdfDensityAt(map, x, y + 1);

      // bit order: top-left=8, top-right=4, bottom-right=2, bottom-left=1
      let idx = 0;
      if (d0 < iso) idx |= 8;
      if (d1 < iso) idx |= 4;
      if (d2 < iso) idx |= 2;
      if (d3 < iso) idx |= 1;

      const s = segs[idx];
      if (!s || s.length === 0) continue;

      const baseX = x * cell - camX;
      const baseY = y * cell - camY;

      for (const [a, b] of s) {
        const [ax, ay] = E[a];
        const [bx, by] = E[b];
        ctx.moveTo(baseX + ax * cell, baseY + ay * cell);
        ctx.lineTo(baseX + bx * cell, baseY + by * cell);
      }
    }
  }

  ctx.strokeStyle = 'rgba(17, 24, 39, 0.65)';
  ctx.lineWidth = Math.max(1, Math.floor(cell * 0.12));
  ctx.stroke();
}

function __rdfDrawDensityBandStroke(ctx, map, startX, startY, endX, endY, cell, camX, camY, iso, thicknessPx) {
  // Quick, stable "wall band": draw a thick isocontour stroke.
  // This avoids boolean clip artifacts (random triangles).
  const oldStroke = ctx.strokeStyle;
  const oldWidth = ctx.lineWidth;

  // Build the contour path (same as contours, but we want a thicker stroke).
  const E = {
    top: [0.5, 0],
    right: [1, 0.5],
    bottom: [0.5, 1],
    left: [0, 0.5]
  };

  const segs = {
    0: [],
    1: [['left', 'bottom']],
    2: [['bottom', 'right']],
    3: [['left', 'right']],
    4: [['top', 'right']],
    5: [['top', 'left'], ['bottom', 'right']],
    6: [['top', 'bottom']],
    7: [['top', 'left']],
    8: [['top', 'left']],
    9: [['top', 'bottom']],
    10: [['top', 'right'], ['bottom', 'left']],
    11: [['top', 'right']],
    12: [['left', 'right']],
    13: [['bottom', 'right']],
    14: [['left', 'bottom']],
    15: []
  };

  ctx.beginPath();

  const maxCellX = Math.min(map.w - 1, endX);
  const maxCellY = Math.min(map.h - 1, endY);

  for (let y = startY; y < maxCellY; y++) {
    for (let x = startX; x < maxCellX; x++) {
      const d0 = __rdfDensityAt(map, x, y);
      const d1 = __rdfDensityAt(map, x + 1, y);
      const d2 = __rdfDensityAt(map, x + 1, y + 1);
      const d3 = __rdfDensityAt(map, x, y + 1);

      let idx = 0;
      if (d0 < iso) idx |= 8;
      if (d1 < iso) idx |= 4;
      if (d2 < iso) idx |= 2;
      if (d3 < iso) idx |= 1;

      const s = segs[idx];
      if (!s || s.length === 0) continue;

      const baseX = x * cell - camX;
      const baseY = y * cell - camY;

      for (const [a, b] of s) {
        const [ax, ay] = E[a];
        const [bx, by] = E[b];
        ctx.moveTo(baseX + ax * cell, baseY + ay * cell);
        ctx.lineTo(baseX + bx * cell, baseY + by * cell);
      }
    }
  }

  ctx.strokeStyle = 'rgba(17, 24, 39, 0.35)';
  ctx.lineWidth = thicknessPx;
  ctx.stroke();

  ctx.strokeStyle = oldStroke;
  ctx.lineWidth = oldWidth;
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
  setDensityMap(canvasId, mapW, mapH, density, tileSize) {
    const state = __rdfGetState(canvasId);
    state.tileSize = tileSize || state.tileSize;
    state.map = { w: mapW, h: mapH, density };
    state.camX = 0;
    state.camY = 0;
    state.cameraMode = 'centered';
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
    const hasTiles = !!(map && map.tiles && map.tiles.length);
    const hasDensity = !!(map && map.density && map.density.length);
    if (!hasTiles && !hasDensity) return;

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

    if (hasDensity) {
      // Density renderer (smooth polygons):
      // 1) Draw repeating rock as the background.
      // 2) Clip a smooth floor isosurface and draw repeating floor texture into it.
      // 3) Add an optional band near the boundary for a distinct wall edge.
      // 4) Keep the contour stroke as an accent.

      const rock = state.textures && state.textures.rock;
      const floor = state.textures && state.textures.floor;

      const viewX = 0;
      const viewY = 0;
      const viewW = w;
      const viewH = h;

      // Background (rock)
      if (rock && rock.complete) {
        const pat = ctx.createPattern(rock, 'repeat');
        if (pat) {
          ctx.save();
          __rdfResetTransform(ctx);
          __rdfApplyPatternTransform(pat, state.camX, state.camY);
          ctx.fillStyle = pat;
          ctx.fillRect(viewX - cell, viewY - cell, viewW + cell * 2, viewH + cell * 2);
          ctx.restore();
        }
      } else {
        ctx.fillStyle = '#6b7280';
        ctx.fillRect(viewX, viewY, viewW, viewH);
      }

      // Floor (smooth) via clip
      if (floor && floor.complete) {
        const iso = 0;
        ctx.save();
        ctx.beginPath();
        __rdfFillDensityIsosurface(ctx, map, startX, startY, endX, endY, cell, state.camX, state.camY, iso, true);
        ctx.clip();
        const pat = ctx.createPattern(floor, 'repeat');
        if (pat) {
          __rdfResetTransform(ctx);
          __rdfApplyPatternTransform(pat, state.camX, state.camY);
          ctx.fillStyle = pat;
          ctx.fillRect(viewX - cell, viewY - cell, viewW + cell * 2, viewH + cell * 2);
        } else {
          ctx.fillStyle = '#f3f4f6';
          ctx.fillRect(viewX, viewY, viewW, viewH);
        }
        ctx.restore();
      } else {
        // Fallback: keep old per-cell fill if textures aren't ready.
        for (let y = startY; y < endY; y++) {
          const rowBase = y * map.w;
          for (let x = startX; x < endX; x++) {
            const d = +map.density[rowBase + x];
            const dx = x * cell - state.camX;
            const dy = y * cell - state.camY;
            if (d < 0) {
              ctx.fillStyle = '#f3f4f6';
              ctx.fillRect(dx, dy, cell, cell);
            }
          }
        }
      }

      // Wall band: optionally texture it. For now we reuse the rock texture as the band texture.
      // If you add a dedicated band texture later, swap this to that image.
      const bandPx = Math.max(10, Math.floor(cell * 0.75));
      const bandImg = (state.textures && state.textures.wallBand && state.textures.wallBand.complete)
        ? state.textures.wallBand
        : rock;
      if (bandImg && bandImg.complete) {
        __rdfDrawDensityBandTexture(state, ctx, map, startX, startY, endX, endY, cell, state.camX, state.camY, 0, bandPx, bandImg);
      } else {
        __rdfDrawDensityBandStroke(ctx, map, startX, startY, endX, endY, cell, state.camX, state.camY, 0, bandPx);
      }

      // Contour accent (thin)
      __rdfDrawDensityContours(ctx, map, startX, startY, endX, endY, cell, state.camX, state.camY);
    } else {
      // Existing tile renderer.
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

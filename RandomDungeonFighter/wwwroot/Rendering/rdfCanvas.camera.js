window.rdfCanvasCamera = window.rdfCanvasCamera || (() => {
  function clamp(v, min, max) {
    return Math.max(min, Math.min(max, v));
  }

  function updateCameraDeadZone(state, playerPxX, playerPxY, canvasW, canvasH, mapPxW, mapPxH) {
    const maxCamX = Math.max(0, mapPxW - canvasW);
    const maxCamY = Math.max(0, mapPxH - canvasH);

    const margin = Math.min(state.scrollMargin, Math.floor(Math.min(canvasW, canvasH) * 0.35));
    const playerScreenX = playerPxX - state.camX;
    const playerScreenY = playerPxY - state.camY;

    if (playerScreenX < margin) state.camX = Math.floor(playerPxX - margin);
    else if (playerScreenX > canvasW - margin) state.camX = Math.floor(playerPxX - (canvasW - margin));

    if (playerScreenY < margin) state.camY = Math.floor(playerPxY - margin);
    else if (playerScreenY > canvasH - margin) state.camY = Math.floor(playerPxY - (canvasH - margin));

    state.camX = clamp(state.camX, 0, maxCamX);
    state.camY = clamp(state.camY, 0, maxCamY);
  }

  function updateCameraCentered(state, playerPxX, playerPxY, canvasW, canvasH, mapPxW, mapPxH) {
    const maxCamX = Math.max(0, mapPxW - canvasW);
    const maxCamY = Math.max(0, mapPxH - canvasH);

    state.camX = Math.floor(playerPxX - canvasW / 2);
    state.camY = Math.floor(playerPxY - canvasH / 2);

    state.camX = clamp(state.camX, 0, maxCamX);
    state.camY = clamp(state.camY, 0, maxCamY);
  }

  return {
    updateCameraDeadZone,
    updateCameraCentered
  };
})();

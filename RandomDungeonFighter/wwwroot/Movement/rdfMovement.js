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

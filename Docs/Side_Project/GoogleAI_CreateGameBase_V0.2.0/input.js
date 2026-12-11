(function () {
  const keysDown = {};
  const keysPressed = {};

  window.Input = {
    pointer: { sx: 0, sy: 0, wx: 0, wy: 0, isDown: false, justClicked: false },

    isDown(code) {
      return !!keysDown[code];
    },

    justPressed(code) {
      return !!keysPressed[code];
    },

    _endFrame() {
      for (const k in keysPressed) delete keysPressed[k];
      this.pointer.justClicked = false;
    }
  };

  window.addEventListener('keydown', (e) => {
    if (!keysDown[e.code]) keysPressed[e.code] = true;
    keysDown[e.code] = true;
  });

  window.addEventListener('keyup', (e) => {
    keysDown[e.code] = false;
  });

  function updatePointer(sx, sy) {
    Input.pointer.sx = sx;
    Input.pointer.sy = sy;
    if (window.Renderer) {
      const w = Renderer.screenToWorld(sx, sy);
      Input.pointer.wx = w.x;
      Input.pointer.wy = w.y;
    }
  }

  window.addEventListener('mousemove', (e) => updatePointer(e.clientX, e.clientY));
  window.addEventListener('mousedown', (e) => {
    if (e.target.id !== 'game-canvas') return;
    updatePointer(e.clientX, e.clientY);
    Input.pointer.isDown = true;
    Input.pointer.justClicked = true;
  });
  window.addEventListener('mouseup', () => {
    Input.pointer.isDown = false;
  });
})();

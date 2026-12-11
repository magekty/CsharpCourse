(function () {
  const listeners = {};
  const modules = [];
  const systems = [];
  let nextEntityId = 1;
  let lastTime = performance.now();
  let fps = 0;
  let frameCount = 0;
  let fpsTimer = 0;

  window.Engine = {
    state: 'PLAY', // 'TITLE' | 'PLAY' | 'PAUSE' | 'GAMEOVER'
    timeScale: 1.0,
    entities: [],
    saveData: {},

    events: {
      on(ev, fn) {
        if (!listeners[ev]) listeners[ev] = [];
        listeners[ev].push(fn);
      },
      off(ev, fn) {
        if (!listeners[ev]) return;
        listeners[ev] = listeners[ev].filter(f => f !== fn);
      },
      emit(ev, data) {
        if (!listeners[ev]) return;
        listeners[ev].forEach(fn => {
          try { fn(data); } catch (e) { console.error(`[Event:${ev}]`, e); }
        });
      }
    },

    createEntity(opts = {}) {
      const ent = {
        id: nextEntityId++,
        tags: opts.tags || [],
        pos: Object.assign({ x: 0, y: 0, z: 0 }, opts.pos),
        vel: Object.assign({ vx: 0, vy: 0, vz: 0 }, opts.vel),
        size: Object.assign({ w: 32, h: 32, d: 32 }, opts.size),
        color: opts.color || '#4af',
        emoji: opts.emoji || null,
        active: opts.active !== undefined ? opts.active : true,
        state: Object.assign({}, opts.state),
        _dead: false
      };
      this.entities.push(ent);
      return ent;
    },

    removeEntity(entOrId) {
      const id = typeof entOrId === 'object' ? entOrId.id : entOrId;
      const target = this.entities.find(e => e.id === id);
      if (target) target._dead = true;
    },

    clearEntitiesByTag(tag) {
      this.entities.forEach(e => {
        if (e.tags.includes(tag)) e._dead = true;
      });
    },

    getEntitiesByTag(tag) {
      return this.entities.filter(e => !e._dead && e.active && e.tags.includes(tag));
    },

    getEntitiesInRange(x, y, radius, tag = null) {
      const rSq = radius * radius;
      return this.entities.filter(e => {
        if (e._dead || !e.active) return false;
        if (tag && !e.tags.includes(tag)) return false;
        const dx = e.pos.x - x;
        const dy = e.pos.y - y;
        return (dx * dx + dy * dy) <= rSq;
      });
    },

    registerModule(name, lifecycle) {
      modules.push({ name, lifecycle });
    },

    addSystem(updateFn) {
      systems.push(updateFn);
    },

    save(slot = 'default') {
      try {
        localStorage.setItem(`univ_engine_save_${slot}`, JSON.stringify(this.saveData));
        this.events.emit('ON_SAVE', slot);
      } catch (e) { console.error('Save failed:', e); }
    },

    load(slot = 'default') {
      try {
        const raw = localStorage.getItem(`univ_engine_save_${slot}`);
        if (raw) this.saveData = JSON.parse(raw);
        this.events.emit('ON_LOAD', this.saveData);
      } catch (e) { console.error('Load failed:', e); }
      return this.saveData;
    },

    resetSave(slot = 'default') {
      localStorage.removeItem(`univ_engine_save_${slot}`);
      this.saveData = {};
      alert('세이브 데이터가 초기화되었습니다.');
    },

    _boot() {
      this.load();
      modules.forEach(m => {
        if (m.lifecycle && typeof m.lifecycle.init === 'function') {
          m.lifecycle.init();
        }
      });
      modules.forEach(m => {
        if (m.lifecycle && typeof m.lifecycle.start === 'function') {
          m.lifecycle.start();
        }
      });
      requestAnimationFrame(loop);
    }
  };

  function loop(now) {
    const realDt = Math.min((now - lastTime) / 1000, 0.1);
    lastTime = now;

    frameCount++;
    fpsTimer += realDt;
    if (fpsTimer >= 0.5) {
      fps = Math.round(frameCount / fpsTimer);
      frameCount = 0;
      fpsTimer = 0;
      const dbg = document.getElementById('debug-info');
      if (dbg) dbg.textContent = `FPS: ${fps} | Entities: ${Engine.entities.length} | State: ${Engine.state} | Mode: ${Renderer.mode}`;
    }

    const dt = (Engine.state === 'PLAY') ? realDt * Engine.timeScale : 0;

    // 시스템 업데이트 시 게임 시간(dt)과 실제 경과 시간(realDt) 모두 전달 (타이머 데드락 방지)
    systems.forEach(sys => sys(dt, realDt));

    if (dt > 0) {
      Engine.entities.forEach(e => {
        if (!e.active || e._dead) return;
        e.pos.x += e.vel.vx * dt;
        e.pos.y += e.vel.vy * dt;
        e.pos.z += e.vel.vz * dt;
      });
    }
    Engine.entities = Engine.entities.filter(e => !e._dead);

    if (window.Renderer) Renderer._render(realDt);
    if (window.Input) Input._endFrame();

    requestAnimationFrame(loop);
  }

  window.addEventListener('keydown', (e) => {
    if (e.code === 'F2' || e.code === 'Backquote') {
      const panel = document.getElementById('debug-panel');
      if (panel) panel.style.display = (panel.style.display === 'none' || !panel.style.display) ? 'block' : 'none';
    }
  });
})();

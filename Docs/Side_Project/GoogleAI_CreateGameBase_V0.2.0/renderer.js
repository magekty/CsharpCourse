(function () {
  const canvas = document.getElementById('game-canvas');
  const ctx = canvas.getContext('2d');

  function resize() {
    canvas.width = window.innerWidth;
    canvas.height = window.innerHeight;
  }
  window.addEventListener('resize', resize);
  resize();

  window.Renderer = {
    mode: 'TOPDOWN', // 'TOPDOWN' | 'SIDE' | 'ISO'
    bgColor: '#1a1d24',
    camera: { x: 0, y: 0, zoom: 1.0, shake: 0 },

    setMode(newMode) {
      if (['TOPDOWN', 'SIDE', 'ISO'].includes(newMode)) {
        this.mode = newMode;
        Engine.events.emit('ON_VIEW_MODE_CHANGE', newMode);
      }
    },

    worldToScreen(wx, wy, wz = 0) {
      let sx = 0, sy = 0;
      if (this.mode === 'TOPDOWN') {
        sx = wx;
        sy = wy - wz;
      } else if (this.mode === 'SIDE') {
        sx = wx;
        sy = -wz;
      } else if (this.mode === 'ISO') {
        sx = (wx - wy) * 0.866;
        sy = (wx + wy) * 0.5 - wz;
      }
      const cx = canvas.width / 2;
      const cy = canvas.height / 2;
      return {
        x: (sx - this.camera.x) * this.camera.zoom + cx,
        y: (sy - this.camera.y) * this.camera.zoom + cy
      };
    },

    screenToWorld(sx, sy) {
      const cx = canvas.width / 2;
      const cy = canvas.height / 2;
      const vx = (sx - cx) / this.camera.zoom + this.camera.x;
      const vy = (sy - cy) / this.camera.zoom + this.camera.y;

      if (this.mode === 'TOPDOWN') {
        return { x: vx, y: vy };
      } else if (this.mode === 'SIDE') {
        return { x: vx, y: 0 };
      } else if (this.mode === 'ISO') {
        const a = vx / 0.866;
        const b = vy / 0.5;
        return { x: (a + b) / 2, y: (b - a) / 2 };
      }
      return { x: vx, y: vy };
    },

    _render(realDt) {
      ctx.fillStyle = this.bgColor;
      ctx.fillRect(0, 0, canvas.width, canvas.height);

      ctx.save();
      const shakeX = this.camera.shake > 0 ? (Math.random() - 0.5) * this.camera.shake : 0;
      const shakeY = this.camera.shake > 0 ? (Math.random() - 0.5) * this.camera.shake : 0;
      if (this.camera.shake > 0) this.camera.shake = Math.max(0, this.camera.shake - 60 * realDt);

      const cx = canvas.width / 2 + shakeX;
      const cy = canvas.height / 2 + shakeY;

      ctx.translate(cx, cy);
      ctx.scale(this.camera.zoom, this.camera.zoom);
      ctx.translate(-this.camera.x, -this.camera.y);

      // 엔티티 그리기 전 배경 레이어 훅 (타일맵, 시차 배경 등)
      Engine.events.emit('ON_RENDER_BG', ctx);

      // 활성 엔티티 깊이 정렬 (y + z 기준)
      const visible = Engine.entities.filter(e => e.active && !e._dead);
      const sorted = visible.sort((a, b) => (a.pos.y + a.pos.z * 0.1) - (b.pos.y + b.pos.z * 0.1));

      sorted.forEach(e => {
        let drawX = 0, drawY = 0;
        if (this.mode === 'TOPDOWN') {
          drawX = e.pos.x;
          drawY = e.pos.y - e.pos.z;
        } else if (this.mode === 'SIDE') {
          drawX = e.pos.x;
          drawY = -e.pos.z;
        } else if (this.mode === 'ISO') {
          drawX = (e.pos.x - e.pos.y) * 0.866;
          drawY = (e.pos.x + e.pos.y) * 0.5 - e.pos.z;
        }

        // 바닥 그림자 (높이 z가 있을 때)
        if (e.pos.z > 0 && this.mode !== 'SIDE') {
          const shadowY = this.mode === 'ISO' ? (e.pos.x + e.pos.y) * 0.5 : e.pos.y;
          ctx.fillStyle = 'rgba(0,0,0,0.35)';
          ctx.beginPath();
          ctx.ellipse(drawX, shadowY, e.size.w * 0.4, e.size.h * 0.2, 0, 0, Math.PI * 2);
          ctx.fill();
        }

        if (e.emoji) {
          ctx.font = `${Math.max(e.size.w, e.size.h)}px sans-serif`;
          ctx.textAlign = 'center';
          ctx.textBaseline = 'middle';
          ctx.fillText(e.emoji, drawX, drawY);
        } else {
          ctx.fillStyle = e.color;
          ctx.fillRect(drawX - e.size.w / 2, drawY - e.size.h / 2, e.size.w, e.size.h);
        }
      });

      // 엔티티 위 월드 이펙트 훅 (파티클, 공격 범위, 타격 이펙트 등)
      Engine.events.emit('ON_RENDER_WORLD', ctx);

      ctx.restore();

      // 화면 전체 오버레이 훅 (페이드 암전, 플래시, 화면 틴트 등)
      Engine.events.emit('ON_RENDER_SCREEN', { ctx, width: canvas.width, height: canvas.height, realDt });
    }
  };
})();

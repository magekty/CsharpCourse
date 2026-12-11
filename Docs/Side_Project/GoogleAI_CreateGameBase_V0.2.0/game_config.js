(function () {
  // 1. 초기 게임 설정
  const CONFIG = {
    viewMode: 'TOPDOWN', // 'TOPDOWN' | 'SIDE' | 'ISO'
    bgColor: '#1a1d24',
    // 2. AI가 생성한 모듈 파일명을 순서대로 추가하세요. (권장: 연출/데이터 -> 플레이 -> UI/흐름)
    modules: [
      'mod_td_fx.js',
      'mod_td_stage.js',
      'mod_td_flow.js'
    ]

  };

  Renderer.setMode(CONFIG.viewMode);
  Renderer.bgColor = CONFIG.bgColor;

  function loadModules(list, index = 0) {
    if (index >= list.length) {
      Engine._boot();
      return;
    }
    const script = document.createElement('script');
    script.src = list[index];
    script.onload = () => loadModules(list, index + 1);
    script.onerror = () => {
      console.error(`모듈 로드 실패: ${list[index]}`);
      loadModules(list, index + 1);
    };
    document.body.appendChild(script);
  }

  window.addEventListener('DOMContentLoaded', () => {
    loadModules(CONFIG.modules);
  });
})();

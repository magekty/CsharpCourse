# STARFORGE: ASCII SIEGE (v2 - 깜빡임 개선판)

화면 깜빡임을 줄이기 위해 `Screen`에 차분(Dirty-Cell) 렌더링과 연속 셀 배치(`FlushBatch`),
줄바꿈(`\n`) 제거 및 Windows 콘솔 창/버퍼 크기 맞춤(`TryConfigureConsole`)을 적용한 수정본입니다.

## 주요 변경 사항
- `Screen.cs`: 직전 프레임(`_prevCells`)과 달라진 연속 셀만 커서를 이동해 출력하고, 행 끝 줄바꿈(`
`)으로 인한 스크롤·줄 밀림을 방지했습니다.
- `Program.cs`: Windows 환경에서 콘솔 창과 버퍼 크기를 게임 해상도(`120x38`)에 맞춰 자동 조절하도록 보완했습니다.
- `GameScenes.cs`: 기본 프레임을 `18` FPS로 조정해 콘솔 출력 안정성을 높였습니다.

## 사용 안내
- 기존 엔진의 `Screen.cs`를 이 패키지의 `Screen.cs`로 교체하거나 같은 `ConsoleEngine` 네임스페이스 프로젝트에 포함해 빌드하세요.

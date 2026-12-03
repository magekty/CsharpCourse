# 게임 분석: 침묵의 안내자 (The Silent Guide)

| 항목 | 내용 |
| --- | --- |
| 게임 제목 | 침묵의 안내자 (The Silent Guide) |
| 출시 연도 · 개발 | 2026 · 자체 제작 프로토타입 (HTML5 Canvas / JavaScript) |
| 장르 | 음향 반향 추리 퍼즐 · 미로 탈출 (Acoustic Echo Maze Puzzle) |
| 분석한 판 (버전 · 플랫폼) | Final Campaign Edition (12-Stage & Difficulty Unlock) · Web Browser (HTML5 Canvas) |
| 분석한 사람 | 작성자 |
| 분석 날짜 | 2026-12-03 |

> **한 줄 요약:** 시각이 완전히 차단된 어두운 미로 속에서 플레이어가 음향 파장(Pulse)을 방출하고, 벽의 반사·흡수·투과 및 다중 파동 간섭과 근접 펄스 감응 이동체를 이용해 탈출 공명점을 찾아 탈출하는 게임이다.

---

## 1. 실제 게임 분석

### 1-1. 게임 화면

![게임 화면](images/game-screen.png)

*그림 1. 어두운 미로 속에서 수동 음향 파장(Space)을 방출해 반사벽(하늘색), 흡수체(붉은색), 투과 장애물(보라색), 감응형 이동체(주황색)의 윤곽과 위상 간섭을 관측하며 탈출 공명점(초록색)을 탐색하는 장면 · 출처: 직접 캡처*

### 1-2. 화면에서 찾은 요소

| 화면 요소 | 하는 일 | 바뀌는 값 (상태) | 맡을 클래스 |
| --- | --- | --- | --- |
| 플레이어 (음향 탐사자) | 미로 내부를 이동하고 수동 음향 펄스를 방출하며 탈출 공명점 도달 여부를 판정한다 | 위치(`x, y`), 바라보는 방향(`angle`), 공명 에너지(`energy`), 펄스/충돌 쿨다운, 음파 약화 타이머(`deafenedTimer`), 이동 궤적(`trail`) | `Player` |
| 미로 격자 및 타일 | 반사벽(1), 흡수체(2), 투과 장애물(3), 감응형 이동체(4), 탈출 공명점(9)의 공간 배치를 유지한다 | 타일 유형 배열(`map[16][24]`), 실시간 잔상 밝기(`revealGrid`), 장기 관측 기억(`memoryGrid`) | `AcousticMaze` |
| 음향 파장 & 원형 파면 | 플레이어 위치에서 방사형으로 퍼져나가며 벽에 반사되거나 흡수·투과되고 서로 간섭한다 | 입자 위치(`x, y`), 속도 벡터(`vx, vy`), 진폭(`amp`), 위상(`phase: +1/-1`), 반사 횟수(`bounces`), 보강 간섭 증폭치(`interferenceBoost`), 수명(`life`) | `WaveRay`, `WaveRipple` |
| 감응형 이동체 | 플레이어가 근접 반경(72px) 내에서 수동 펄스를 방출할 때 탈출 경로가 안전할 경우 인접 칸으로 이동했다가 복귀한다 | 기준 좌표(`homeR, homeC`), 현재 좌표(`r, c`), 목표 좌표(`targetR, targetC`), 이동 상태(`shifted`), 복귀 타이머(`returnTimer`) | `ShiftingBlock` |
| 스파크 & 간섭 이펙트 | 파장 충돌·흡수·이동체 작동 시 시각적 피드백을 제공하고 디버그 모드에서 보강/상쇄 지점을 표시한다 | 입자 좌표(`x, y`), 속도(`vx, vy`), 잔여 수명(`life`), 색상/간섭 종류(`BOOST`/`CANCEL`) | `EffectParticle` |
| 캠페인 & 난이도 관제 UI | 3개 난이도(EASY/NORMAL/HARD)와 각 12개 스테이지의 등급(C~S+) 및 다음 난이도 해금 조건을 관리한다 | 선택 난이도(`activeDifficulty`), 현재 스테이지(`currentStage`), 스테이지별 최고 등급·점수(`progress`) | `CampaignManager` |
| 상단 HUD & 디버그 오버레이 | 경과 시간, 펄스 수, 충돌 횟수, 에너지 게이지, 파동 간섭 상태 및 AABB/CIRCLE/SAT·WAVE/BFS/SHIFT 디버그 뷰를 표시한다 | `stageTime`, `pulseCount`, `bumpCount`, `interferenceCount`, 디버그 모드(`collMode`, `algoViews`) | `GameHUD`, `DebugRenderer` |

### 1-3. 관찰한 규칙

- **음향 파장 방출 및 에너지 규칙:** 플레이어가 `Space` 키를 누르면 `energy >= 22`이고 쿨다운이 0일 때 에너지를 22 소모하고 원형 파면 1개와 160개의 방사형 파동 입자(`WaveRay`)를 생성한다. (흡수체와 충돌해 `deafenedTimer > 0`인 상태에서는 파장 출력과 반경이 55%로 약화된다.)
- **재질별 파동 상호작용 규칙:**
  - **반사벽(1):** 파동 입자가 부딪히면 타일 윤곽을 밝히고 입사각에 따라 속도 벡터를 반전시키며 최대 2회까지 반사된다(반사 시 진폭 0.68배 감쇠).
  - **흡수체(2):** 파동 입자가 닿는 즉시 진폭이 소멸하며 반사파를 만들지 않는다.
  - **투과 장애물(3) / 감응형 이동체(4):** 플레이어의 물리적 이동은 막지만 파동 입자는 진폭이 0.95배로 소폭 감쇠된 채 통과하여 너머의 구조를 비춘다.
  - **탈출 공명점(9):** 파동이 닿으면 강한 초록색 공명 윤곽과 고주파 핑 사운드를 발생시키며, 플레이어가 접촉하면 스테이지를 클리어한다.
- **다중 파장 위상 간섭 규칙:** 서로 다른 파동(`waveId`)에서 나온 입자가 15px 이내로 교차할 때, 위상(`phase`)이 같으면 **보강 간섭(`BOOST +`)**이 일어나 밝기와 수명이 증폭되고, 위상이 반대면 **상쇄 간섭(`CANCEL -`)**이 일어나 진폭이 감쇠한다.
- **근접 펄스 감응 & 외통수 방지 규칙:** 감응형 이동체는 플레이어가 **72px 이내에서 수동 펄스**를 사용할 때만 반응하며, 이동 후 현재 플레이어 위치에서 탈출 공명점까지 **BFS 경로가 존재할 때만** 이동하고 9초 뒤 원위치로 복귀한다.
- **벽 충돌 및 슬라이딩 규칙:** 플레이어 원형 히트박스가 장애물 타일과 겹치면 침투 깊이(`overlap`)만큼 법선 벡터 방향으로 밀어내어 벽을 따라 부드럽게 미끄러지며, 쿨다운이 0일 때 충돌 횟수(`bumpCount`)가 증가하고 약한 넉백이 적용된다.
- **12 스테이지 & A등급 난이도 개방 규칙:** 각 난이도는 12개 스테이지로 구성되며, 이전 스테이지를 클리어해야 다음 스테이지가 열리고, **A등급(1,320점) 이상을 일정 개수 달성**(EASY → NORMAL: 6개, NORMAL → HARD: 8개)해야 다음 난이도가 개방된다.

---

## 2. 클래스 설계

### 2-1. 클래스 다이어그램

![클래스 다이어그램](images/class-diagram.svg)

*그림 2. 침묵의 안내자 (The Silent Guide) 클래스 다이어그램 · 그린 도구: draw.io*

### 2-2. 클래스 설명

| 클래스 | 종류 | 가진 것 (필드) | 하는 것 (메서드) | 이렇게 나눈 이유 |
| --- | --- | --- | --- | --- |
| `GameEngine` | 클래스 | `- gameState: GameState`<br>`- maze: AcousticMaze`<br>`- player: Player`<br>`- campaign: CampaignManager`<br>`- waves: List<WaveRay>`<br>`- ripples: List<WaveRipple>`<br>`- audio: SoundSystem`<br>`- debugger: DebugRenderer` | `+ update(dt: float): void`<br>`+ render(): void`<br>`+ handleInput(key: KeyCode): void`<br>`+ completeStage(): void` | 게임 루프(`update`/`render`), 상태 전환(타이틀·캠페인·플레이·일시정지·클리어), 입력 처리를 총괄하는 최상위 컨트롤러가 필요하기 때문이다. |
| `AcousticEntity` | 추상 클래스 | `# x: float`<br>`# y: float`<br>`# active: bool` | `+ update(dt: float): void` *(추상)*<br>`+ render(ctx: Context): void` *(추상)* | 플레이어, 파동 입자, 원형 파면, 스파크 이펙트가 공통으로 좌표와 활성 상태를 가지므로 이동·수명 갱신과 렌더링 규약을 통일하기 위함이다. |
| `ICollidable` | 인터페이스 | *(없음)* | `+ getBounds(): AABB`<br>`+ getCircle(): Circle`<br>`+ getPolygon(): Vector2[]` | 디버그 모드와 물리 판정에서 플레이어(원/팔각형)와 타일(사각형)이 AABB·CIRCLE·SAT 세 가지 충돌 모델을 일관된 방식으로 제공하도록 약속하기 위함이다. |
| `Player` | 클래스 (`AcousticEntity` 상속, `ICollidable` 구현) | `- radius: float`<br>`- speed: float`<br>`- energy: float`<br>`- maxEnergy: float`<br>`- knockback: Vector2`<br>`- deafenedTimer: float`<br>`- trail: Queue<TrailPoint>` | `+ move(dir: Vector2, dt: float, maze: AcousticMaze): void`<br>`+ emitPulse(): WaveRipple`<br>`+ applyBump(normal: Vector2, tileType: TileType): void`<br>`+ regenerateEnergy(rate: float, dt: float): void` | 플레이어 고유의 에너지 관리, 넉백 감쇠, 흡수체 충돌 디버프, 잔상 궤적 처리를 미로나 파동 로직과 분리하기 위함이다. |
| `AcousticMaze` | 클래스 | `- rows: int = 16`<br>`- cols: int = 24`<br>`- tileSize: int = 40`<br>`- grid: TileType[][]`<br>`- revealGrid: RevealCell[][]`<br>`- memoryGrid: MemoryCell[][]`<br>`- shiftingBlocks: List<ShiftingBlock>` | `+ generateProceduralMaze(stage: int, diff: DifficultyConfig): void`<br>`+ findBFSPath(start: GridPos): PathResult`<br>`+ isPathReachable(start: GridPos): bool`<br>`+ revealTile(r: int, c: int, intensity: float): void`<br>`+ decayMemory(rate: float, dt: float): void` | 절차적 미로 생성, 타일별 실시간 조도 및 기억 잔상 감쇠, BFS 경로 안전성 검증을 한곳에서 일관되게 관리하기 위함이다. |
| `ShiftingBlock` | 클래스 (`ICollidable` 구현) | `- homePos: GridPos`<br>`- currentPos: GridPos`<br>`- targetPos: GridPos`<br>`- shifted: bool`<br>`- returnTimer: float` | `+ tryActivateByPulse(pulsePos: Vector2, playerPos: GridPos, maze: AcousticMaze): bool`<br>`+ updateReturn(dt: float, playerPos: GridPos, maze: AcousticMaze): void` | 근접 수동 펄스 감응 조건(72px), 이동 전후 BFS 탈출 경로 검증, 9초 후 안전 복귀라는 독립적인 상태 기계를 캡슐화하기 위함이다. |
| `WaveRay` | 클래스 (`AcousticEntity` 상속) | `- waveId: int`<br>`- velocity: Vector2`<br>`- amp: float`<br>`- phase: int`<br>`- bounces: int`<br>`- interferenceBoost: float`<br>`- life: float` | `+ update(dt: float): void`<br>`+ interactWithMaze(maze: AcousticMaze): void`<br>`+ checkInterference(other: WaveRay): InterferenceType` | 개별 음향 광선의 반사·흡수·투과 물리 거동과 타 파동 입자와의 보강/상쇄 간섭 연산을 독립 객체로 처리하기 위함이다. |
| `CampaignManager` | 클래스 | `- activeDifficulty: Difficulty`<br>`- currentStage: int`<br>`- configs: Map<Difficulty, DifficultyConfig>`<br>`- records: Map<Difficulty, StageRecord[]>` | `+ isDifficultyUnlocked(diff: Difficulty): bool`<br>`+ countAGrades(diff: Difficulty): int`<br>`+ recordStageClear(diff: Difficulty, stage: int, score: int, bumps: int): Rank`<br>`+ getTotalCampaignScore(): int` | 3개 난이도별 파라미터(에너지 재생률, 기준 시간, 장애물 밀도)와 12 스테이지 등급 기록, A등급 달성 수 기반 난이도 개방 조건을 전담하기 위함이다. |
| `DebugRenderer` | 클래스 | `- enabled: bool`<br>`- collMode: CollisionMode`<br>`- algoViews: Set<AlgoView>`<br>`- xray: bool`<br>`- showVectors: bool` | `+ analyzeCollisions(player: Player, maze: AcousticMaze): Telemetry`<br>`+ renderOverlay(ctx: Context): void` | 실제 게임 로직을 오염시키지 않으면서 AABB·CIRCLE·SAT 충돌 기하학 및 WAVE·BFS·SHIFT 알고리즘 상태를 실시간 계측·시각화하기 위함이다. |

### 2-3. 관계 설명

| 관계 | 종류 | 설명 |
| --- | --- | --- |
| `Player`, `WaveRay` → `AcousticEntity` | 상속 | 공통 위치 좌표(`x, y`)와 프레임 갱신(`update`)·렌더링(`render`) 인터페이스를 물려받는다. |
| `Player`, `ShiftingBlock` → `ICollidable` | 구현 | 충돌 판정 및 디버그 시각화에 필요한 경계 상자(`AABB`), 경계 원(`Circle`), 다각형 정점(`SAT`) 추출 규약을 구현한다. |
| `GameEngine` → `AcousticMaze`, `Player`, `CampaignManager` | 포함 | `GameEngine`이 생성될 때 미로, 플레이어, 캠페인 관리자를 직접 생성해 소유하며 생명주기를 함께한다. |
| `AcousticMaze` → `ShiftingBlock` | 포함 | 미로 생성 시 절차적으로 배치된 감응형 이동체 목록을 미로 객체 내부에서 소유하고 갱신한다. |
| `Player` → `WaveRay` | 생성 · 사용 | 플레이어가 `emitPulse()`를 호출하면 방사형으로 퍼지는 다수의 `WaveRay` 인스턴스를 생성한다. |
| `ShiftingBlock` → `AcousticMaze` | 연관 · 사용 | 감응형 이동체가 이동하거나 복귀하기 전에 `maze.isPathReachable()`을 호출하여 탈출 경로가 차단되지 않는지 검증한다. |
| `DebugRenderer` → `Player`, `AcousticMaze` | 연관 · 사용 | 디버그 모드 활성화 시 플레이어와 주변 타일의 좌표·격자 데이터를 읽어 충돌 교차 영역과 BFS 경로를 화면에 덧그린다. |

### 2-4. 설계 판단

- **추상 클래스로 만든 것과 이유:** `AcousticEntity`는 `x, y, active` 필드와 기본 활성 판정 로직을 공통으로 가지면서, 이동 및 소멸 방식은 하위 클래스(`Player`, `WaveRay`, `WaveRipple`)마다 다르므로 공통 상태와 추상 메서드를 함께 제공하는 추상 클래스로 설계했다.
- **인터페이스로 만든 것과 이유:** `ICollidable`은 플레이어(원형/팔각형)와 감응형 이동체(사각형 타일)처럼 내부 데이터 구조가 전혀 다른 객체들이 디버그 충돌 검사기(`AABB`, `CIRCLE`, `SAT`)에 동일한 형태로 기하 정보를 제공해야 하므로 구현 없는 약속인 인터페이스로 분리했다.
- **고민했지만 따로 만들지 않은 클래스와 이유:** 반사벽(1), 흡수체(2), 투과 장애물(3), 탈출 공명점(9)을 각각 별도 타일 클래스로 상속 계층화하는 방안을 고민했으나, $24 \times 16$ 격자에서 160개 이상의 파동 입자가 매 프레임 타일을 조회하므로 객체 참조 오버헤드를 줄이고 캐시 효율과 BFS 탐색 속도를 높이기 위해 정적 타일은 정수 열거형(`TileType`) 2차원 배열로 유지하고, 동적 상태를 가진 감응형 이동체만 `ShiftingBlock` 클래스로 분리했다.

---

## 3. 자료구조와 알고리즘

### 3-1. 자료구조

#### ① 2차원 격자 배열 (`map[ROWS][COLS]`, `revealGrid`, `memoryGrid`) — 미로 공간 및 시야 잔상 관리

![자료구조 1](images/ds-1.svg)

*그림 3. 16행 24열(타일 크기 40px) 2차원 격자 구조와 실시간 조도(`revealGrid`)·장기 기억(`memoryGrid`) 레이어 매핑*

- **담는 것:** 미로의 물리적 지형 정보(`0`: 통로, `1`: 반사벽, `2`: 흡수체, `3`: 투과 장애물, `4`: 감응형 이동체, `9`: 탈출구)와 각 칸의 현재 반사 밝기(`intensity`), 플레이어가 관측·방문한 기억 투명도(`alpha`, `visited`)를 담는다.
- **쓰는 클래스:** `AcousticMaze`, `Player`, `WaveRay`, `ShiftingBlock`, `DebugRenderer`
- **고른 이유:** 연결 리스트나 그래프 인접 리스트 대신 고정 크기($16 \times 24$) 2차원 배열을 선택하면 픽셀 좌표 $(x, y)$를 `Math.floor(x / 40)` 나눗셈 한 번으로 즉시 행·열 인덱스로 변환할 수 있어, 수백 개의 파동 입자가 매 프레임 충돌과 반사를 검사할 때 가장 빠르다.
- **주요 연산과 시간 복잡도:**
  - 좌표 기반 타일 조회 및 수정 (`getTile`, `revealTile`): $O(1)$
  - 매 프레임 전체 격자 잔상 감쇠 (`decayMemory`): $O(R \times C)$ ($16 \times 24 = 384$회 고정 순회)

```javascript
// 픽셀 좌표에서 O(1) 인덱싱으로 타일 유형 및 잔상 밝기 갱신
const c = Math.floor(nextX / TILE_SIZE);
const r = Math.floor(nextY / TILE_SIZE);
const tile = map[r][c];
revealGrid[r][c].intensity = Math.min(1.6, Math.max(revealGrid[r][c].intensity, intensity));
```

#### ② 동적 객체 배열 및 FIFO 큐 (`waveParticles[]`, `queue[]`) — 음향 광선 시뮬레이션 및 BFS 경로 탐색

![자료구조 2](images/ds-2.svg)

*그림 4. 수동 펄스 방출 시 생성되는 160개 `WaveRay` 배열의 수명 주기 관리 및 BFS 탐색용 큐 구조*

- **담는 것:** `waveParticles` 배열에는 현재 미로 안을 비행 중인 모든 음향 파동 입자(`WaveRay`)를 담고, `queue` 배열에는 BFS 경로 탐색 시 방문 대기 중인 격자 좌표 `[r, c]`를 담는다.
- **쓰는 클래스:** `GameEngine`, `WaveRay`, `AcousticMaze`
- **고른 이유:** 파동 입자는 수명 종료나 흡수체 충돌로 수시로 제거되므로 역순 순회(`i--`)와 `splice`를 결합한 동적 배열로 메모리 단편화를 줄였고, BFS에서는 가장 가까운 칸부터 층별로 확장해야 최단 탈출 경로를 보장할 수 있으므로 선입선출(FIFO) 큐를 사용했다.
- **주요 연산과 시간 복잡도:**
  - 파동 입자 추가(`push`) 및 역순 제거(`splice`): 평균 $O(1)$ ~ $O(N)$
  - BFS 큐 삽입(`push`) 및 추출(`shift`): 격자 크기 $V = R \times C$ 기준 전체 탐색 $O(V)$

### 3-2. 알고리즘

#### ① BFS(너비 우선 탐색) 기반 미로 생성 검증 및 이동체 외통수 방지 알고리즘 — 탈출 경로 안전 보장

![알고리즘 1](images/algo-1.svg)

*그림 5. 감응형 이동체가 인접 칸으로 이동할 때 현재 플레이어 위치에서 탈출 공명점까지 도달 가능한지 검증하는 BFS 경로 탐색*

- **문제:** 절차적으로 미로를 생성하거나, 플레이어의 근접 펄스에 반응해 감응형 이동체(`ShiftingBlock`)가 인접 칸으로 이동·복귀할 때 탈출 공명점(`9`)으로 향하는 유일한 통로가 영구 봉쇄되는 외통수(Soft-lock) 상태를 사전에 차단해야 한다.
- **단계:**
  1. 감응형 이동체가 목표 칸 `(targetR, targetC)`으로 이동하기 직전, 미로 격자에서 기존 위치를 `0`(통로)으로, 목표 위치를 `4`(이동체)로 임시 갱신한다.
  2. 현재 플레이어가 서 있는 격자 좌표 `(pr, pc)`를 시작점으로 큐에 넣고 방문 배열(`visited`)과 부모 추적 배열(`parent`)을 초기화한다.
  3. 상·하·좌·우 4방향 인접 칸 중 통과 가능한 칸(`0` 또는 `9`)을 큐에 넣으며 너비 우선 탐색을 수행한다.
  4. 탈출 공명점(`9`)에 도달하면 `parent` 배열을 역추적해 최단 안전 경로(`path`)를 복원하고 이동을 확정하며, 도달하지 못하면 임시 변경을 즉시 롤백하고 이동을 보류한다.
- **쓰는 곳 (클래스 · 메서드):** `AcousticMaze.findBFSPathToGoal()`, `ShiftingBlock.tryActivateByPulse()`, `ShiftingBlock.updateReturn()`
- **시간 복잡도:** 격자 정점 수 $V = R \times C = 384$, 간선 수 $E \le 4V$이므로 $O(V + E) = O(R \times C)$
- **실제 게임과 다른 점:** 게임 플레이 중에는 플레이어에게 최단 경로를 직접 보여주지 않고 안전성 검증에만 사용하며, 디버그 모드(`F1` → `BFS`)를 켰을 때만 최단 탈출 경로를 초록색 점선으로 시각화한다.

```javascript
// 이동체 위치 임시 반영 후 현재 플레이어 위치에서 탈출구까지 BFS 도달 가능 여부 검증
map[sb.r][sb.c] = 0;
map[sb.targetR][sb.targetC] = 4;
const canEscape = isPathReachable(map, pr, pc);
if (!canEscape) {
  map[sb.r][sb.c] = prevTileAtCurrent;
  map[sb.targetR][sb.targetC] = prevTileAtTarget;
  return; // 외통수 발생 시 이동 취소
}
```

#### ② 다중 파장 위상 간섭 및 재귀 백트래킹 미로 생성 알고리즘 — 음향 추리 및 난이도 스케일링

![알고리즘 2](images/algo-2.svg)

*그림 6. 동일 위상 파동 교차 시 보강 간섭(`BOOST +`) 및 반대 위상 교차 시 상쇄 간섭(`CANCEL -`) 연산과 난이도별 미로 루핑 제어*

- **문제:** 어두운 미로에서 파동이 단순히 벽만 비추는 것을 넘어, 연속으로 방출한 파동이나 반사파끼리 겹칠 때 물리적인 간섭 효과를 내고, 난이도(`EASY`/`NORMAL`/`HARD`)와 스테이지 번호(`1~12`)에 따라 미로의 복잡도를 조절해야 한다.
- **단계:**
  1. **미로 생성:** 홀수 좌표 `(1, 1)`에서 시작해 무작위 2칸 방향으로 재귀 깊이 우선 탐색(DFS Backtracking)으로 기본 신장 트리 미로를 깎은 뒤, 난이도별 `extraOpenings` 비율만큼 내벽을 추가로 허물어 우회로(루핑)를 조절한다.
  2. **파동 방출:** 수동 펄스를 방출할 때마다 `waveId`를 증가시키고 홀짝에 따라 위상(`phase = +1` 또는 `-1`)을 부여한 160개의 입자를 방사한다.
  3. **간섭 판정:** 비행 중인 서로 다른 `waveId`의 입자 쌍 거리가 `15px` 미만($dx^2 + dy^2 < 225$)으로 교차하면 위상을 비교한다.
  4. 같은 위상이면 보강 간섭(`BOOST +`)으로 진폭을 `1.25배`, 수명을 `+0.25초` 증폭시켜 어두운 구역을 더 멀리 밝히고, 반대 위상이면 상쇄 간섭(`CANCEL -`)으로 진폭을 `0.93배` 감쇠시킨다.
- **쓰는 곳 (클래스 · 메서드):** `AcousticMaze.generateProceduralMaze()`, `WaveRay.checkInterference()`
- **시간 복잡도:** 미로 생성 $O(R \times C)$, 파동 간섭 검사(샘플링 스텝 `step` 적용 시 최대 $M \le 180$개 기준) $O(M^2)$

### 3-3. 한눈에 정리

| 이름 | 구분 | 쓰는 곳 | 시간 복잡도 | 한 줄 이유 |
| --- | --- | --- | --- | --- |
| 2차원 격자 배열 (`map`, `revealGrid`, `memoryGrid`) | 자료구조 | `AcousticMaze`, `WaveRay`, `Player` | 조회·갱신 $O(1)$ | 수백 개의 파동 입자가 매 프레임 충돌과 반사 밝기를 즉각 조회·갱신하기 위해 사용했다. |
| 동적 입자 배열 & FIFO 큐 (`waveParticles`, `queue`) | 자료구조 | `GameEngine`, `AcousticMaze` | 삽입·추출 $O(1)$ | 수명이 다한 파동 입자의 빠른 제거와 BFS 최단 거리 계층 탐색을 보장하기 위해 사용했다. |
| BFS 경로 탐색 & 외통수 방지 | 알고리즘 | `AcousticMaze`, `ShiftingBlock` | $O(R \times C)$ | 감응형 이동체가 움직일 때 탈출 공명점까지의 경로가 막히지 않도록 실시간 검증하기 위해 사용했다. |
| 재귀 백트래킹 미로 생성 & 위상 간섭 판정 | 알고리즘 | `AcousticMaze`, `WaveRay` | 미로 $O(R \times C)$ / 간섭 $O(M^2)$ | 12개 스테이지와 3단계 난이도별 미로 복잡도를 생성하고, 다중 음파의 보강·상쇄 물리 효과를 구현하기 위해 사용했다. |
| 원-AABB 최근접점 슬라이딩 & SAT 다각형 충돌 | 알고리즘 | `Player`, `DebugRenderer` | $O(1)$ (인접 $3 \times 3$ 타일) | 플레이어가 벽 모서리에 걸리지 않고 부드럽게 미끄러지며, 디버그 모드에서 침투 깊이(MTV)를 검증하기 위해 사용했다. |

---

## 4. 참고 자료

- 그림 1: 《침묵의 안내자 (The Silent Guide) - Final Campaign Edition》 HTML5 실행 화면 직접 캡처 (`images/game-screen.png`)
- 그림 2: 《침묵의 안내자》 객체지향 설계 구조도 직접 작성 (`images/class-diagram.svg`)
- 그림 3~6: 《침묵의 안내자》 내부 자료구조 및 BFS·파동 간섭·충돌 판정 알고리즘 도식 직접 작성 (`images/ds-1.svg` ~ `images/algo-2.svg`)
- 구현 소스 코드: `the_silent_guide_final_campaign.html` (HTML5 Canvas 2D API, Web Audio API 절차적 신디사이저, JavaScript ES6+)
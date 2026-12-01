<!--
  게임 분석 템플릿
  - ( ) 안의 안내 문장과 빈칸을 채우고, 다 쓰면 안내 문장은 지웁니다.
  - 그림은 images 폴더의 같은 이름 PNG를 바꿔 넣으면 그대로 보입니다.
  - 이런 주석은 미리보기에 보이지 않습니다. 다 쓴 뒤 지워도 됩니다.
  - 채운 예시: ../example-tetris/tetris-analysis.md
-->

# 게임 분석: (게임 제목)

| 항목 | 내용 |
| --- | --- |
| 게임 제목 | 플랫포머 |
| 출시 연도 · 개발 | 2026 |
| 장르 | 플랫포머 |
| 분석한 판 (버전 · 플랫폼) | PC |
| 분석한 사람 | 김태영 |
| 분석 날짜 | 2026-12-01 |

> **한 줄 요약:** (점프를 재밋게 플레이 할 수 있는 게임)

---

## 1. 실제 게임 분석

### 1-1. 게임 화면

![게임 화면](images/game-screen.png)

*그림 1. (몬스터를 밟고 StormpChain을 이용해 빠르게 멀리 가야하는 게임 화면) · 출처: (직접 캡처 )*

<!-- 분석할 요소가 한 화면에 다 보이는 장면을 고릅니다. 장면이 더 필요하면 game-screen-2.png처럼 파일을 추가하고 위 줄을 복사합니다. -->

### 1-2. 화면에서 찾은 요소

<!-- 화면에 보이는 것마다 한 줄씩. '바뀌는 값'은 게임이 기억해야 하는 상태입니다. 마지막 열은 2장의 클래스 이름과 맞춥니다. 화면 밖(키 입력 등)도 적어도 됩니다. -->

| 화면 요소 | 하는 일 | 바뀌는 값 (상태) | 맡을 클래스 |
| --- | --- | --- | --- |
| <-, -> | 이동 | 플레이어의 위치x | player |
| space | 점프 | 플레이어의 위치y | player |
| | | | |

### 1-3. 관찰한 규칙

<!-- 직접 플레이하며 확인한 규칙. 코드로 옮길 수 있게 "언제 → 무엇이 → 어떻게"로 씁니다. -->

- 플레이어의 발(`position.y + 1.0`)이 몬스터 상단~중단 판정 영역에 닿고 낙하 또는 수평/약상승(`velocity.y >= -3.8`) 상태일 때 → 지상/공중 몬스터(`E`, `A`, `B`)가 → 즉시 처치되며 플레이어가 위로 튀어 오르고(`velocity.y` 음수 설정) 수평 스톰프 부스트와 `stompCombo` 및 `objectChain`이 증가합니다.
- 플레이어가 몬스터의 밟기 판정 범위를 벗어나 측면/하단에서 겹치고 `invulnTimer` 및 `stompGraceTimer`가 0일 때 → 플레이어가 → `hp`를 1 잃고 `1.05`초 무적과 넉백을 받으며, `hp`가 0이 되면 `status`가 `"GAME OVER"`로 바뀝니다.
- 중력이 꺼진(`useGravity = false`, `airborne = true`) 공중 몬스터(`A`, `B`)가 스폰될 때 → 발판/벽 충돌 없이 좌측(`-x`)으로 날아가며 사인파(`Math.sin`)로 상하 출렁이고, 위에서 밟으면 지상 몬스터와 동일하게 처치와 체인 스톰프 보상이 발생합니다.
- 진행 거리(`distance`)가 `100m`를 넘어가면 → 맵 청크 생성 난이도 계수(`diff`), 구덩이 폭(`1~4`칸), 가시(`T`) 출현, 적 이동 속도 및 플레이어 러시 보너스가 → 거리에 비례해 점진적으로 증가합니다.
- 플레이어가 전진하며 경과 시간(`elapsedTime`) 대비 평균 속도(`avgSpeedMps = distance / elapsedTime`)가 높아질 때 → `paceMultiplier`(`1.00`~`3.00`)가 상승하고, 거리 이동 및 `50m` 마일스톤 도달 시 `paceMultiplier`가 곱해진 점수가 추가됩니다.
- `1.65`초 이내에 몬스터 밟기, 별 아이템(`*`) 획득, 점프 패드(`J`) 밟기를 연속으로 수행할 때 → `objectChain`이 누적되고 `paceMultiplier × (1 + chain 보너스)`가 적용된 높은 점수와 파티클 이펙트가 발생합니다.
- 플레이어가 이동하거나 점프할 때 → 카메라는 `position.y = 0`으로 수직 고정된 채 `position.x`만 우측으로 따라가며, 가시(`T`)에 닿으면 피격되고 맵 하단(`rows - 0.35`) 아래로 떨어지면 즉시 `"GAME OVER"`가 됩니다.

---

## 2. 클래스 설계

### 2-1. 클래스 다이어그램

![클래스 다이어그램](images/class-diagram.svg)

*그림 2. (게임 제목) 클래스 다이어그램 · 그린 도구: (draw.io / PowerPoint / 손그림 사진 등)*

<!--
  UML 표기법
  - 상자: 위 칸 = 클래스 이름, 가운데 칸 = 필드, 아래 칸 = 메서드
  - + public, - private, # protected
  - 추상 클래스: 이름을 기울여 쓰거나 «abstract», 인터페이스: «interface»
  - 실선 + 빈 삼각형 = 상속, 점선 + 빈 삼각형 = 인터페이스 구현
  - 검은 마름모 = 포함 (전체가 부분을 만들고 가진다)
  - 실선 화살표 = 연관 (필드로 가리킨다), 점선 화살표 = 사용 · 생성
-->

### 2-2. 클래스 설명

<!-- 종류: 클래스 / 추상 클래스 / 인터페이스 / 열거형. 상속·구현하면 "(부모 상속)"처럼 함께 씁니다. -->

| 클래스 | 종류 | 가진 것 (필드) | 하는 것 (메서드) | 이렇게 나눈 이유 |
| --- | --- | --- | --- | --- |
| `Vector2` | 클래스 | `x`, `y` | `clone()`, `add()`, `scale()` | 2차원 위치·속도·카메라 좌표를 일관되게 다루고 불필요한 원본 변형을 막기 위해 분리했습니다. |
| `Tile` | 클래스 | `symbol`, `solid`, `isGoal`, `isHazard`, `isJumpPad` | 생성자 초기화 | 타일의 충돌 성질과 특수 기믹(`#`, `T`, `J`) 여부를 명확히 표현하기 위해 분리했습니다. |
| `Map` | 클래스 | `tileSize`, `rows`, `cols`, `tiles`, `spawnPlayer`, `pendingEnemies`, `pendingItems`, `chunkIndex` | `reset()`, `appendColumns()`, `placePlatformSafely()`, `getDifficultyFactor()`, `appendStarterSection()`, `ensureAhead()`, `appendRandomChunk()`, `getTileAt()`, `isSolidAt()`, `isHazardAt()`, `isJumpPadAt()` | 초반 저위험 구간과 `100m` 이후 점진 난이도 청크 생성, 타일 조회 책임을 맵 데이터 계층에 모으기 위해 분리했습니다. |
| `Camera` | 클래스 | `viewWidth`, `viewHeight`, `mapHeight`, `position` | `follow()` | 수직 시점(`position.y = 0`) 고정과 가로 진행 추종 로직을 게임 루프와 분리해 시점 제어를 독립시키기 위해 만들었습니다. |
| `Physics` | 클래스 | `gravity`, `maxFallSpeed` | `applyGravity()`, `moveAndCollide()` | 중력 가속과 타일 충돌 해결, 공중 몬스터(`airborne`) 이동 처리를 엔티티 상태와 분리해 재사용하기 위해 만들었습니다. |
| `GameObject` | 클래스 | `position`, `velocity`, `symbol`, `useGravity`, `onGround`, `active`, `animTime` | `update()` | 모든 월드 오브젝트가 공유하는 좌표·속도·중력·활성 상태와 기본 업데이트 틀을 한곳에 정의하기 위해 부모 클래스로 두었습니다. |
| `Player` | 클래스 (`GameObject` 상속) | `baseMoveSpeed`, `jumpSpeed`, `hp`, `score`, `distance`, `elapsedTime`, `avgSpeedMps`, `paceMultiplier`, `objectChain`, `objectChainTimer`, `objectsUsed`, `lastMilestoneMeters`, `invulnTimer`, `stompGraceTimer`, `facing`, `coyoteTimeDuration`, `coyoteTimer`, `jumpBufferTimer`, `stompCombo`, `stompBoostTimer`, `stompDashVelX` | `updateTimePace()`, `registerObjectUse()`, `onStompEnemy()`, `update()`, `takeDamage()` | 코요테 타임(`70ms`)·점프 버퍼(`120ms`), 시간 대비 페이스 배율, 오브젝트 연쇄 득점, 스톰프 부스트와 피격 상태를 플레이어 전용으로 캡슐화하기 위해 분리했습니다. |
| `Enemy` | 클래스 (`GameObject` 상속) | `dir`, `scale`, `aggressive`, `airborne`, `baseY`, `patrolSpeed` | `onHorizontalWall()`, `update()` | 다양한 크기(`scale`)와 지상 순찰/추격, 공중 횡이동(`airborne`) 등 몬스터 행동을 독립적으로 확장하기 위해 분리했습니다. |
| `Item` | 클래스 (`GameObject` 상속) | `value`, `phase` | `update()` | 획득 점수와 부유 애니메이션 위상(`phase`)을 가진 수집 오브젝트를 별도 엔티티로 다루기 위해 분리했습니다. |
| `InputManager` | 클래스 | `keys`, `jumpQueued`, `restartQueued` | `isLeft()`, `isRight()`, `isJumpPressed()`, `consumeRestart()`, `endFrame()` | 키보드 입력 버퍼링과 기본 브라우저 스크롤 방지를 로직·렌더링 코드에서 떼어내기 위해 분리했습니다. |
| `ConsoleRenderer` | 클래스 | `canvas`, `ctx`, `viewTilesX`, `viewTilesY`, `tileSize`, `particles`, `time` | `spawnBurst()`, `updateParticles()`, `drawBackground()`, `drawTile()`, `drawItem()`, `drawEnemy()`, `drawPlayer()`, `drawHud()`, `render()` | 배경 패럴랙스, 크기별 몬스터/공중 날개 묘사, 파티클, 페이스/체인 HUD와 게임오버 화면 그리기를 전담시키기 위해 분리했습니다. |
| `Game` | 클래스 | `tileSize`, `viewTilesX`, `viewTilesY`, `inputManager`, `renderer`, `physics`, `map`, `enemies`, `items`, `camera`, `player`, `status` | `spawnPendingEntities()`, `loadLevel()`, `checkOverlap()`, `isStompingEnemy()`, `update()`, `render()` | 맵 생성·엔티티 스폰·후한 몬스터 밟기 판정·시간 대비 점수 가산·게임 상태 전환을 조율하는 총괄 클래스로 두었습니다. |
| `Program` | 클래스 | `game`, `lastTime`, `rafId` | `start()` | `requestAnimationFrame` 루프와 델타타임(`dt`) 계산을 담당해 `Game` 인스턴스를 구동하기 위해 분리했습니다. |

### 2-3. 관계 설명

### 2-3. 관계 설명

| 관계 | 종류 | 설명 |
| --- | --- | --- |
| `Player` → `GameObject` | 상속 | `position`, `velocity`, `useGravity`, `onGround`, `active`, `animTime`과 기본 `update()`를 물려받고, 코요테 타임(`70ms`)·점프 버퍼·페이스 배율·체인 스톰프를 확장합니다. |
| `Enemy` → `GameObject` | 상속 | `GameObject`를 상속해 크기(`scale`), 추격 여부(`aggressive`), 공중 이동(`airborne`)과 순찰/횡이동 로직을 구현합니다. |
| `Item` → `GameObject` | 상속 | `GameObject`를 상속해 수집 점수(`value`)와 상하 부유 애니메이션(`phase`) 상태를 가집니다. |
| `Program` → `Game` | 포함 | `Game` 인스턴스를 소유하며 `requestAnimationFrame` 루프에서 계산한 델타타임(`dt`)으로 `update(dt)`와 `render()`를 호출합니다. |
| `Game` → `Map` | 포함 | 지형 타일, `100m` 기준 난이도 조절 청크 생성, 대기 중인 몬스터/아이템 스폰 목록을 관리합니다. |
| `Game` → `Player` | 포함 | 플레이어 캐릭터 상태, 체력(`hp`), 경과 시간 대비 페이스 배율(`paceMultiplier`), 오브젝트 연쇄(`objectChain`)를 관리합니다. |
| `Game` → `Enemy` | 포함 | 활성 지상/공중 몬스터 배열(`enemies`)을 보유하며 이동·충돌·밟기 판정과 화면 밖 정리를 수행합니다. |
| `Game` → `Item` | 포함 | 활성 수집 아이템 배열(`items`)을 보유하며 갱신과 획득 판정을 처리합니다. |
| `Game` → `Camera` | 포함 | 수직(`y = 0`) 고정·가로 추종 카메라를 소유하며 플레이어 위치 기준으로 시점을 갱신합니다. |
| `Game` → `Physics` | 포함 | 중력 가속(`applyGravity`)과 타일/공중 이동 충돌(`moveAndCollide`)을 수행합니다. |
| `Game` → `InputManager` | 포함 | 키보드 입력 상태와 점프·재시작 큐를 관리하며 매 프레임 종료 시 `endFrame()`을 호출합니다. |
| `Game` → `ConsoleRenderer` | 포함 | 배경, 타일, 크기별·공중 몬스터, 플레이어, 파티클, HUD 및 게임오버 화면을 그립니다. |
| `Map` → `Tile` | 포함 | 2차원 격자(`tiles`)에 발판(`#`), 가시(`T`), 점프 패드(`J`), 빈 공간(` `) 타일을 보관합니다. |
| `GameObject` → `Vector2` | 포함 | `position`과 `velocity` 좌표를 `Vector2` 객체로 보유합니다. |
| `Camera` → `Vector2` | 포함 | 카메라 현재 좌표(`position`)를 `Vector2`로 관리합니다. |
| `Physics` → `Map` | 사용 | `isSolidAt()`로 발판·벽 충돌을 판정하고, `onGround` 결과를 통해 `Player`의 코요테 타이머가 지면 상태를 반영하도록 연결됩니다. |
| `Player` → `InputManager` | 사용 | 이동 방향(`isLeft`, `isRight`)과 점프 입력(`isJumpPressed`)을 읽어 `coyoteTimer` 및 `jumpBufferTimer`와 결합해 점프와 이동을 처리합니다. |
| `Player` → `Map` | 사용 | `isJumpPadAt()`으로 점프 패드 연쇄 득점(`registerObjectUse`)과 도약을 처리하고, `isHazardAt()`으로 가시 피격을 판정합니다. |
| `Player` → `ConsoleRenderer` | 사용 | 점프, 점프 패드 활용, 몬스터 밟기, `50m` 마일스톤 달성 시 `spawnBurst()`로 파티클 효과를 발생시킵니다. |
| `Enemy` → `Map` | 사용 | 지상 순찰 시 `isSolidAt()`으로 절벽 끝 방향 전환을 판정합니다. |
| `Enemy` → `Player` | 연관 | 추격형(`aggressive`) 몬스터가 플레이어와의 가로 거리(`dxToPlayer`)를 참조해 이동 방향과 속도를 조절합니다. |
| `ConsoleRenderer` → `Game` | 사용 | `render(game)` 및 `drawHud(game)`에서 카메라, 맵, 엔티티, 파티클과 함께 거리·시간·`PACE`·`OBJ` 연쇄 HUD를 그립니다. |

### 2-4. 설계 판단

- **추상 클래스로 만든 것과 이유:** (공통 구현이 있는가?)
- **인터페이스로 만든 것과 이유:** 플레이어의 점프는 재미를 추가하기 위해서 추가 기능인 코요테점프 인터페이스를 추가했다. 너무 타이트한 점프 판정이 플레이어에게 부당함을 느끼지않고 고유의 정확한 타이밍에 점프했다고 인지 할 수 있도록 유도 하기위해 도입했다.
- **고민했지만 따로 만들지 않은 클래스와 이유:** 

---

## 3. 자료구조와 알고리즘

<!-- 항목이 더 있으면 ① 블록을 통째로 복사해 번호와 그림 파일 이름(ds-3.png, algo-3.png …)을 바꿉니다. -->

### 3-1. 자료구조

### 3-2. 알고리즘

#### ① 코요테 타임(Coyote Time) & 점프 버퍼 타이머 — 발판 이탈 직후 점프 누락 방지

![알고리즘 1](images/algo-1.png)

*그림 5. 지면 이탈 후 코요테 타임(70ms) 및 점프 버퍼(120ms) 허용 구간과 후보 값(`0~500ms`) 비교*

| 후보 값 (ms) | `coyoteTimeDuration` (s) | 체감 플레이 경험 | 채택 여부 |
| --- | --- | --- | --- |
| `0` | `0.00` | 발판 끝에서 1프레임만 늦어도 점프 불발, 체인 스톰프·구덩이 통과가 지나치게 빡빡함 | 미채택 |
| `50` | `0.05` | 빠른 페이스에서는 다소 짧아 끝단 점프 실수가 발생 | 미채택 |
| **`70`** | **`0.07`** | **낙하 직후 여유와 조작 반응성의 균형이 가장 합리적(채택 기준)** | **채택** |
| `100` | `0.10` | 공중 체공 중 점프가 성립하는 체감이 커져 의도치 않은 공중 점프 발생 | 미채택 |
| `200` | `0.20` | 공중 부양·허공 점프처럼 느껴져 플랫폼 타이밍 감각이 흐려짐 | 미채택 |
| `500` | `0.50` | 2단 점프에 가까워져 지형·몬스터 밟기 설계 의도가 훼손됨 | 미채택 |

- **문제:** 고속 전진 및 몬스터 밟기 연쇄 중 발판 끝을 벗어나거나 착지 직전 점프 키를 눌렀을 때, 지면 접지(`onGround`)가 끊겼다는 이유만으로 점프가 씹히는 현상을 해결해야 합니다.
- **단계:**
  1. 물리 충돌 결과 `onGround === true`이면 `coyoteTimer`를 `coyoteTimeDuration`(`0.07`초 = `70ms`)으로 충전하고 `stompCombo`를 초기화합니다.
  2. `onGround === false`이면 매 프레임 `coyoteTimer = Math.max(0, coyoteTimer - dt)`로 남은 시간을 차감합니다.
  3. 점프 입력이 들어오면 `jumpBufferTimer = 0.12`초(`120ms`)를 설정하고, `jumpBufferTimer > 0`이면서 `coyoteTimer > 0`일 때 수직 속도(`-jumpSpeed`)를 적용한 뒤 두 타이머를 소모합니다.
- **쓰는 곳 (클래스 · 메서드):** `Player.update(dt, game)`, `Player.onStompEnemy(enemyScale, game, isAirborne)`, `Physics.moveAndCollide(obj, map, dt)`
- **시간 복잡도:** O(1) — 프레임당 상수 개 타이머(`coyoteTimer`, `jumpBufferTimer`) 산술 연산만 수행합니다.
- **실제 게임과 다른 점:** 별도 물리 서브스텝이나 경사면 법선 보정 없이 이산 프레임(`dt` 클램프 `0.05`초) 기반 타이머(`0.07`초)와 타일 `onGround` 플래그만으로 단순화해 구현했습니다.

```javascript
if (this.onGround) {
  this.coyoteTimer = this.coyoteTimeDuration; // 0.07s (70ms)
  this.stompCombo = 0;
} else {
  this.coyoteTimer = Math.max(0, this.coyoteTimer - dt);
}

if (input.isJumpPressed()) {
  this.jumpBufferTimer = 0.12;
} else {
  this.jumpBufferTimer = Math.max(0, this.jumpBufferTimer - dt);
}

if (this.jumpBufferTimer > 0 && this.coyoteTimer > 0) {
  this.velocity.y = -this.jumpSpeed;
  this.onGround = false;
  this.coyoteTimer = 0;
  this.jumpBufferTimer = 0;
}
```

#### ② 점프 입력 버퍼링(Jump Input Buffering) — 착지 직전 선입력 누락 방지

![알고리즘 2](images/algo-2.png)

*그림 6. 키보드 점프 입력 큐(`jumpQueued`) 수집부터 착지 직전 선입력 버퍼(`jumpBufferTimer = 0.12s`) 실행까지의 입력 처리 흐름*

- **문제:** 플레이어가 공중에서 바닥에 닿기 직전(착지 1~6프레임 전) 점프 키를 미리 눌렀을 때, 아직 `onGround === false`라는 이유로 입력이 버려져 조작이 씹히는 현상을 해결해야 합니다.
- **단계:**
  1. `InputManager`가 `keydown` 이벤트에서 중복 키 반복(`!this.keys.has(code)`)을 걸러내고, 점프 키(`Space`, `KeyW`, `ArrowUp`)가 처음 눌린 순간 `jumpQueued = true`로 에지 트리거(Edge Trigger)를 기록합니다.
  2. `Player.update(dt, game)`에서 `input.isJumpPressed()`가 참이면 `jumpBufferTimer = 0.12`초(`120ms`)로 선입력을 저장하고, 그렇지 않으면 매 프레임 `dt`만큼 차감하며, 착지(`onGround === true`) 또는 코요테 타임(`coyoteTimer > 0`)이 충족되는 즉시 점프를 발동하고 `jumpBufferTimer = 0` 및 `inputManager.endFrame()`으로 입력을 소비합니다.
- **쓰는 곳 (클래스 · 메서드):** `InputManager` (`constructor`, `isJumpPressed`, `endFrame`), `Player.update(dt, game)`, `Game.update(dt)`
- **시간 복잡도:** O(1) — `Set` 해시 조회 및 상수 개 불리언·타이머 변수 갱신만 수행합니다.


## 3. 참고 자료

- Google Ai로 제작이 되었다.

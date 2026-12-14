# 게임 분석: 블러디 암네시아 (Bloody Amnesia)

| 항목 | 내용 |
| --- | --- |
| 게임 제목 | 블러디 암네시아 (Bloody Amnesia) |
| 출시 연도 · 개발 | 2026년 · 자체 프로토타입 |
| 장르 | WoD 뱀파이어 세계관 기반 5분 단막 미스터리 호러 턴제 TRPG |
| 분석한 판 (버전 · 플랫폼) | 리팩토링 반영판 (`.NET 9.0` · `C# 13` · Windows 콘솔) |
| 분석한 사람 | 김태영 |
| 분석 날짜 | 2026-12-14 |

> **한 줄 요약:** 지하 영안실에서 기억을 잃은 채 깨어난 뱀파이어가 단서를 추적하고 적과 턴제 전투를 치르며 선택과 판정으로 멀티 엔딩에 도달하는 게임입니다.

---

## 1. 실제 게임 분석

### 1-1. 게임 화면

![게임 화면](images/game-screen.png)

*그림 1. 블러디 암네시아 본편(`PlayScene`) 고정 3단 레이아웃 화면 · 출처: 직접 캡처*

### 1-2. 화면에서 찾은 요소

| 화면 요소 | 하는 일 | 바뀌는 값 (상태) | 맡을 클래스 |
| --- | --- | --- | --- |
| 타이틀 메뉴 및 설정 창 | 게임 시작, 환경 설정 조절 및 저장, 게임 종료를 처리한다 | `_inSettings`, `_menuIndex`, `_settingIndex`, `_toastMessage` | `TitleScene` |
| 캐릭터 슬롯 카드 및 생성 패널 | 3개 슬롯 관리, 이름 입력, 클랜 선택, 보너스 스탯(3pt) 배분을 수행한다 | `_state`, `_slotIndex`, `_nameBuilder`, `_selectedClanIndex`, `_bonusStr/Agi/Int` | `CharacterSelectScene` |
| 상단 HUD 바 | 캐릭터 이름·클랜, HP/혈액 게이지, BFS 기반 진행 단계를 표시한다 | `CurrentHp`, `MaxHp`, `CurrentBlood`, `MaxBlood`, `CurrentNodeId` | `PlayScene`, `DataManager` |
| 중앙 뷰포트 | 장면/적 아스키 아트, D20 롤링 주사위, 트라우마 흔들림 및 파티클을 그린다 | `_currentNode`, `ShakeX`, `ShakeY`, `_particles`, `Dice.DisplayValue` | `PlayScene`, `JuiceSystem`, `DiceRoller` |
| 하단 나레이션/전투/선택 창 | 타자기 대사 출력, 선택지 이동, 전투 명령 선택 및 로그를 출력한다 | `_phase`, `_pageIndex`, `_visibleChars`, `_choiceIndex`, `_combatCmdIndex` | `PlayScene`, `BattleSystem` |
| 콘솔 백버퍼 출력 및 키 입력 | 60Hz 프레임 페이싱, Dirty Diff 렌더링, Win32 하이브리드 입력을 처리한다 | `_backBuffer`, `_frontBuffer`, `_isDown`, `_wasDown`, `_holdDuration` | `Program`, `Terminal`, `InputState` |

### 1-3. 관찰한 규칙

- 타이틀에서 `게임 시작`을 고르면 캐릭터 슬롯창으로 이동하고, `설정`에서 텍스트 속도·흔들림 강도·주사위 속도를 바꾸면 `settings.json`에 저장된다.
- 빈 슬롯을 선택하면 이름(최대 14칸) → 클랜(트레미어/노스페라투/벤트루) → 보너스 스탯 3pt 배분 순서로 캐릭터를 생성해 `saves.json`에 저장한다.
- 스토리 노드에서 스탯 판정 선택지를 고르면 `1d20 + 스탯`과 목표 `DC`를 비교하며, `20`은 대성공, `1`은 대실패로 처리하고 `Flags`, `CurrentHp`, `CurrentBlood`를 갱신한 뒤 다음 노드로 이동한다.
- 전투 노드에서는 `[1. 기본 공격]`, `[2. 클랜 스킬]`, `[3. 피 흡수]` 중 하나를 선택해 플레이어 행동과 적 반격(경직·실명 상태 반영)을 턴제로 진행한다.
- 체력이 `0`이 되거나 엔딩 노드에 도달하면 엔딩 화면이 뜨며, 확인/취소 입력 시 캐릭터 진행 상태와 플래그를 초기화하고 타이틀로 돌아간다.

---

## 2. 클래스 설계

### 2-1. 클래스 다이어그램

![클래스 다이어그램](images/class-diagram.png)

*그림 2. 블러디 암네시아 클래스 다이어그램 · 그린 도구: draw.io*

### 2-2. 클래스 설명

| 클래스 | 종류 | 가진 것 (필드/프로퍼티) | 하는 것 (메서드) | 이렇게 나눈 이유 |
| --- | --- | --- | --- | --- |
| `Program` | 정적 클래스 | `AppSceneState`, 60Hz 타이머 상수 | `Main` 진입점, 고정 틱 루프, 씬 전환 및 렌더 호출 | 엔진 루프와 씬 상태 전이를 한곳에서 제어하기 위해 분리함 |
| `GameScene` | 추상 클래스 | `Data`, `Juice` | `OnEnter`, `Render` | 타이틀·슬롯/생성·본편 씬의 공통 의존성과 렌더 계약을 통일하기 위해 도입함 |
| `TitleScene` | 클래스 (`GameScene` 상속) | `_inSettings`, `_menuIndex`, `_settingIndex`, `_toastMessage` | `OnEnter`, `Update`, `UpdateSettings`, `Render` | 시작 메뉴와 실시간 설정 저장 UI를 독립 관리하기 위해 분리함 |
| `CharacterSelectScene` | 클래스 (`GameScene` 상속) | `_state`, `_slotIndex`, `_nameBuilder`, `_selectedClanIndex`, 보너스 스탯 | `OnEnter`, `Update`, `Render`, 슬롯/생성 하위 업데이트 | 슬롯 선택·삭제와 3단계 캐릭터 생성 흐름을 격리하기 위해 분리함 |
| `PlayScene` | 클래스 (`GameScene` 상속) | `_character`, `_currentNode`, `_phase`, `_availableChoices`, `_battle` | `OnEnter`, `EnterNode`, `Update`, `Render`, 판정/전투 UI 처리 | 스토리 진행, D20 판정, 턴제 전투 연출과 화면 출력을 담당하기 위해 분리함 |
| `BattleSystem` | 클래스 | `_player`, `_clan`, `_enemy`, `EnemyCurrentHp`, 경직/실명 턴, `_logs` | `CanUseClanSkill`, `IsEnemyDying`, `ExecuteBasicAttack`, `ExecuteClanSkill`, `ExecuteBloodDrain`, `ExecuteEnemyTurn` | 전투 수치 계산과 상태이상·흡혈 규칙을 UI(`PlayScene`)에서 분리하기 위해 만듦 |
| `DataManager` | 클래스 | `Settings`, `SaveSlots`, `Clans`, `Enemies`, `Scenario`, `_nodeMap`, `_nodeDepthMap`, `MaxStoryDepth` | `InitializeAndLoadAll`, `BuildScenarioGraphIndex`, `FindNode`, `GetNodeDepth`, `SaveSettings`, `SaveSlotsToDisk` | JSON 로드/시드 생성, 세이브 저장, 노드 해시 인덱싱 및 BFS 깊이 계산을 전담하기 위해 둠 |
| `Terminal` | 클래스 (`IDisposable` 구현) | `_backBuffer`, `_frontBuffer`, `Width`, `Height`, `_frameBuilder` | `SyncSize`, `Clear`, `SetCell`, `DrawText`, `DrawBoxAscii`, `ApplyInvertFlash`, `Present`, `Dispose` | 콘솔 출력 상태와 ANSI 백버퍼 Diff 출력을 캡슐화하기 위해 분리함 |
| `TextWidth` | 정적 클래스 | 전각/반각 유니코드 범위 판정 기준 | `Of`, `TruncateVisual`, `PadRightVisual`, `CenterVisual`, `WrapLines` | 한글(2칸)과 영문/기호(1칸) 시각 폭 기준 정렬 및 줄바꿈을 일관되게 처리하기 위해 분리함 |
| `InputState` | 클래스 | `_isDown`, `_wasDown`, `_holdDuration`, `_repeatTimer`, `_typedChars`, `TextCaptureMode` | `Update`, `ConsumeTypedChars`, `IsDown`, `WasPressed`, `Repeat` | Win32 콘솔 입력과 키 홀드/반복/문자 입력 캡처를 게임 로직과 분리하기 위해 둠 |
| `JuiceSystem` | 클래스 | `_particles`(`AsciiParticle[128]`), `_trauma`, `_hitstopTimer`, `_flashTimer`, `ShakeX/Y`, `Dice` | `AddTrauma`, `TriggerHitstop`, `TriggerFlash`, `SpawnBurst`, `Update`, `RenderParticles` | 흔들림·히트스톱·플래시·파티클·주사위 연출을 묶어 재사용하기 위해 분리함 |
| `DiceRoller` | 클래스 | `_elapsed`, `_duration`, `_spinTick`, `_targetValue`, `_displayValue`, `IsRolling` | `StartRoll`, `Update` | D20 주사위 롤링 타이머와 최종값/표시값 상태를 독립 관리하기 위해 분리함 |
| `GameSettings`, `CharacterData`, `ClanDefinition`, `EnemyDefinition`, `ScenarioChoice`, `ScenarioNode`, `ScenarioRoot` | 데이터 모델 클래스 | 설정값, 캐릭터 상태, 클랜/적 스탯, 노드 및 선택지 속성 | JSON 직렬화/역직렬화 대상 데이터 보관 | 파일 입출력 포맷과 게임 상태 구조를 명확히 정의하기 위해 분리함 |

### 2-3. 관계 설명

| 관계 | 종류 | 설명 |
| --- | --- | --- |
| `TitleScene` → `GameScene` | 상속 | 타이틀 씬이 공통 `Data`, `Juice` 및 `OnEnter`/`Render` 계약을 물려받는다. |
| `CharacterSelectScene` → `GameScene` | 상속 | 캐릭터 선택/생성 씬이 `GameScene`을 상속한다. |
| `PlayScene` → `GameScene` | 상속 | 본편 플레이 씬이 `GameScene`을 상속한다. |
| `Terminal` → `IDisposable` | 구현 | 콘솔 모드 및 대체 스크린 버퍼 복구를 위해 `Dispose`를 구현한다. |
| `Program` → `DataManager`, `Terminal`, `InputState`, `JuiceSystem`, `GameScene` | 사용 / 연관 | 메인 루프에서 매 틱 입력·주스·씬 업데이트 및 렌더링을 조율한다. |
| `GameScene` → `DataManager`, `JuiceSystem` | 연관 | 파생 씬들이 데이터 조회/저장과 시각 효과·주사위 시스템을 사용한다. |
| `PlayScene` → `BattleSystem` | 포함 / 사용 | 전투 노드 진입 시 `BattleSystem` 인스턴스를 생성해 전투 턴을 진행한다. |
| `BattleSystem` → `CharacterData`, `ClanDefinition`, `EnemyDefinition`, `JuiceSystem`, `GameSettings` | 연관 | 플레이어·클랜·적 데이터와 연출/설정 객체를 참조해 전투를 계산한다. |
| `DataManager` → `ScenarioNode`, `CharacterData`, `ClanDefinition`, `EnemyDefinition`, `GameSettings` | 포함 / 연관 | JSON 역직렬화 및 `_nodeMap`·`_nodeDepthMap` 인덱스를 관리한다. |
| `JuiceSystem` → `DiceRoller`, `AsciiParticle` | 포함 | 주사위 롤러와 고정 크기 파티클 배열을 내부 상태로 가진다. |

### 2-4. 설계 판단

- **추상 클래스로 만든 것과 이유:** `GameScene`을 추상 클래스로 두어 `DataManager`와 `JuiceSystem` 보호 프로퍼티 및 `OnEnter`/`Render` 공통 인터페이스를 제공했다. 씬별 `Update` 반환 타입(`TitleNextAction`, `CharacterSelectResult`, `void`)이 달라 `Update` 시그니처까지 강제하지 않고 공통 기반만 공유하도록 했다.
- **인터페이스로 만든 것과 이유:** 별도 커스텀 인터페이스를 늘리기보다 `Terminal`의 `IDisposable` 구현 수준으로 최소화했다. 5분 단막 콘솔 프로젝트 규모에서 다중 구현체가 필요한 추상 계층을 과도하게 만들면 오히려 간접 참조만 늘어난다고 판단했다.
- **고민했지만 따로 만들지 않은 클래스와 이유:** 전투 행동을 `ICombatAction` 전략 클래스들로 쪼개는 방안도 검토했으나, 행동 수가 3가지(`기본 공격`, `클랜 스킬`, `피 흡수`)로 고정되어 있고 클랜별 스킬 분기가 `ClanDefinition` 속성과 연동되므로 `BattleSystem` 내부 메서드로 유지해 단순성을 택했다.

---

## 3. 자료구조와 알고리즘

### 3-1. 자료구조

#### ① `Dictionary<string, ScenarioNode>` / `Dictionary<string, int>` — 시나리오 노드 조회 및 BFS 깊이 저장

![자료구조 1](images/ds-1.png)

*그림 3. `NodeId` 기반 해시 맵과 BFS 깊이 맵 구조*

- **담는 것:** `_nodeMap`에는 `NodeId` 문자열 키와 해당 `ScenarioNode` 참조를, `_nodeDepthMap`에는 시작 노드로부터의 최단 단계 깊이를 담는다.
- **쓰는 클래스:** `DataManager` (`_nodeMap`, `_nodeDepthMap`), `PlayScene` (`Data.FindNode`, `Data.GetNodeDepth`)
- **고른 이유:** 기존에는 `Scenario.Nodes` 리스트를 순회하며 노드를 찾았으나, `Dictionary`를 구축하면 `NodeId`로 노드를 찾을 때 해시 기반으로 빠르게 접근할 수 있고, BFS 방문 과정에서 각 노드의 최단 깊이를 함께 기록하기 쉽다.
- **주요 연산과 시간 복잡도:** 해시 조회(`TryGetValue` / 인덱서)는 평균 $O(1)$, 그래프 인덱스 구축(`BuildScenarioGraphIndex`)은 노드 수 $V$와 전이 간선 수 $E$에 대해 $O(V + E)$이다.

```csharp
private readonly Dictionary<string, ScenarioNode> _nodeMap = new(StringComparer.OrdinalIgnoreCase);
private readonly Dictionary<string, int> _nodeDepthMap = new(StringComparer.OrdinalIgnoreCase);

public ScenarioNode? FindNode(string nodeId)
{
    if (string.IsNullOrEmpty(nodeId))
        return null;
    return _nodeMap.TryGetValue(nodeId, out ScenarioNode? node) ? node : null;
}
```

#### ② `Queue<string>` — 전투 로그 FIFO 버퍼 및 BFS 탐색 대기열

![자료구조 2](images/ds-2.png)

*그림 4. `Queue<string>` 선입선출(FIFO) 동작 구조*

- **담는 것:** `BattleSystem`에서는 최대 24개까지 유지하는 전투 로그 문자열을, `DataManager.BuildScenarioGraphIndex`에서는 BFS 탐색 대상 `NodeId`를 담는다.
- **쓰는 클래스:** `BattleSystem` (`_logs`), `DataManager` (`BuildScenarioGraphIndex` 내부 큐)
- **고른 이유:** 전투 로그가 `MaxLogCapacity`(24개)를 넘을 때 가장 오래된 로그를 제거해야 하는데, `List<string>.RemoveAt(0)`은 앞 요소를 지운 뒤 나머지 원소를 당기는 $O(N)$ 이동이 발생한다. `Queue<string>`을 쓰면 `Enqueue`와 `Dequeue`로 오래된 로그 제거와 새 로그 추가를 $O(1)$로 처리할 수 있다.
- **주요 연산과 시간 복잡도:** `Enqueue`와 `Dequeue` 모두 분할 상환 기준 $O(1)$이다.

```csharp
private const int MaxLogCapacity = 24;
private readonly Queue<string> _logs = new(MaxLogCapacity);

private void AddLog(string message)
{
    if (_logs.Count >= MaxLogCapacity)
    {
        _logs.Dequeue();
    }
    _logs.Enqueue(message);
    LastLog = message;
}
```

#### ③ `Cell[,]` 2차원 배열 및 `AsciiParticle[]` 고정 배열 — 화면 백버퍼와 파티클 풀

![자료구조 3](images/ds-3.png)

*그림 5. 콘솔 격자 버퍼(`Cell[,]`)와 고정 크기 파티클 배열(`AsciiParticle[128]`)*

- **담는 것:** `Terminal`의 `_backBuffer`/`_frontBuffer`는 `(행 y, 열 x)` 좌표별 문자·전경색·배경색·와이드 트레일 여부를, `JuiceSystem`의 `_particles`는 128개 슬롯의 활성 상태·좌표·속도·수명·글리프·색상을 담는다.
- **쓰는 클래스:** `Terminal`, `JuiceSystem`
- **고른 이유:** 콘솔 화면은 고정 격자 좌표이고 전투/판정 이펙트는 프레임마다 빈번하게 발생하므로, 힙 할당을 줄이고 예측 가능한 메모리로 동작하도록 2차원 배열과 고정 길이 배열 풀을 선택했다.
- **주요 연산과 시간 복잡도:** 좌표/인덱스 접근은 $O(1)$, 전체 버퍼 초기화나 파티클 갱신은 각각 $O(H \times W)$ 및 $O(1)$(상수 크기 128)이다.

---

### 3-2. 알고리즘

#### ① 시나리오 그래프 BFS(너비 우선 탐색) 깊이 계산 — 노드 진행도 산출

![알고리즘 1](images/algo-1.png)

*그림 6. 시작 노드에서 분기·전투 간선을 따라가는 BFS 깊이 계산 흐름*

- **문제:** 스토리 분기(`SuccessNextNodeId`, `FailNextNodeId`)와 전투 승리 전이(`WinNextNodeId`)가 존재하는 시나리오 그래프에서, 시작 노드로부터 각 노드까지의 최단 단계 수와 최대 깊이를 계산해 상단 HUD 진행도에 반영해야 한다.
- **단계:**
  1. `Scenario.Nodes`를 순회해 `_nodeMap`에 `NodeId -> ScenarioNode`를 등록하고 `_nodeDepthMap`과 `MaxStoryDepth`를 초기화한다.
  2. `StartNodeId`가 존재하면 깊이를 `0`으로 `_nodeDepthMap`에 기록하고 `Queue<string>`에 넣는다.
  3. 큐가 빌 때까지 `Dequeue`로 현재 노드를 꺼내고, `WinNextNodeId`와 각 선택지의 `SuccessNextNodeId`, `FailNextNodeId` 중 미방문 유효 노드를 `현재 깊이 + 1`로 기록한 뒤 큐에 넣는다.
  4. 방문한 노드의 깊이 중 최댓값을 `MaxStoryDepth`로 갱신한다.
- **쓰는 곳 (클래스 · 메서드):** `DataManager.BuildScenarioGraphIndex`, `DataManager.GetNodeDepth`, `PlayScene.RenderTopHud`
- **시간 복잡도:** 각 노드와 전이 간선을 최대 한 번씩 확인하므로 $O(V + E)$이다 ($V$: 노드 수, $E$: 전이 간선 수).
- **실제 게임과 다른 점:** 플레이어가 실제로 어떤 분기나 전투를 겪었는지의 히스토리가 아니라, 그래프 구조상 시작 노드에서 도달하는 최단 홉 기준 단계 수를 표시하도록 단순화했다.

```csharp
var queue = new Queue<string>();
_nodeDepthMap[Scenario.StartNodeId] = 0;
queue.Enqueue(Scenario.StartNodeId);

while (queue.Count > 0)
{
    string currentId = queue.Dequeue();
    int currentDepth = _nodeDepthMap[currentId];
    if (currentDepth > MaxStoryDepth) MaxStoryDepth = currentDepth;
    // WinNextNodeId, SuccessNextNodeId, FailNextNodeId 인접 노드 탐색
}
```

#### ② 백버퍼 행 단위 Dirty Diff 및 동기화 렌더링 — 콘솔 깜빡임 방지 출력

![알고리즘 2](images/algo-2.png)

*그림 7. `_backBuffer`와 `_frontBuffer` 비교 후 변경된 행만 ANSI 시퀀스로 출력하는 절차*

- **문제:** 60Hz 루프에서 매 프레임 전체 콘솔 화면을 다시 그리면 불필요한 출력과 깜빡임이 발생할 수 있으므로, 변경된 영역만 ANSI 이스케이프 시퀀스로 묶어 한 번에 출력해야 한다.
- **단계:**
  1. 각 씬의 `Render`가 `_backBuffer`에 문자와 색상을 기록하고, 필요 시 `ApplyInvertFlash`로 전경/배경색을 반전한다.
  2. `Present()`에서 프레임 동기화 시작 시퀀스(`\e[?2026h`)를 준비하고, 행(`y`) 단위로 `_backBuffer[y, x]`와 `_frontBuffer[y, x]`가 다른지 검사한다.
  3. 변경된 행만 커서 이동(`\e[{y+1};1H`)과 전경/배경 ANSI 색상 코드를 갱신하며 문자열을 누적하고 `_frontBuffer`를 갱신한다.
  4. 변경된 내용이 있으면 종료 시퀀스(`\e[0m\e[?2026l`)를 붙여 `Stream.Write` 1회와 `Flush` 1회로 출력한다.
- **쓰는 곳 (클래스 · 메서드):** `Terminal.Present`, `Terminal.SetCell`, `Terminal.ApplyInvertFlash`
- **시간 복잡도:** 화면 폭 $W$, 높이 $H$에 대해 버퍼 검사와 갱신은 $O(H \times W)$이다.
- **실제 게임과 다른 점:** 개별 셀 단위 랜덤 점프 대신 행(`rowDirty`) 단위로 묶어 커서 이동 시퀀스 수를 줄였다.

#### ③ 시각 폭 기반 문자열 자르기·정렬·줄바꿈 — 한글 전각/반각 정렬

![알고리즘 3](images/algo-3.png)

*그림 8. 한글(2칸)과 ASCII/기타 문자(1칸) 폭을 누적해 최대 폭에 맞춰 줄바꿈하는 흐름*

- **문제:** 고정 폭 `100 × 32` 콘솔 박스 안에서 한글과 영문/기호가 섞인 나레이션, 선택지, 이름 입력을 `string.Length` 기준으로 자르면 줄이 삐져나오거나 정렬이 어긋난다.
- **단계:**
  1. `TextWidth.Of(char)`로 제어문자는 `0`, 기본 ASCII 및 일반 문자는 `1`, 한글 완성형·자모·CJK 전각 범위는 `2`칸 폭을 반환한다.
  2. `WrapLines`에서 개행(`\n`)으로 문단을 나눈 뒤, 각 문자의 시각 폭을 누적하며 `maxWidth`를 초과하면 현재 줄을 확정하고 새 줄을 시작한다.
  3. `TruncateVisual`, `PadRightVisual`, `CenterVisual`도 누적 폭을 기준으로 자르거나 여백을 채운다.
- **쓰는 곳 (클래스 · 메서드):** `TextWidth.Of`, `TextWidth.WrapLines`, `TextWidth.CenterVisual`, `TextWidth.PadRightVisual`, `CharacterSelectScene`, `PlayScene`
- **시간 복잡도:** 문자열 길이 $N$에 대해 한 글자씩 순회하므로 $O(N)$이다.
- **실제 게임과 다른 점:** 단어 단위 공백 탐색 개행 대신 문자 단위 누적 시각 폭 기준 줄바꿈으로 구현했다.

#### ④ D20 판정 및 턴제 전투 계산 — 상태이상·치명타·흡혈 판정

![알고리즘 4](images/algo-4.png)

*그림 9. D20 주사위 결과(1/20/일반)와 전투 행동 분기 처리 흐름*

- **문제:** 스토리 선택지 스탯 판정과 턴제 전투(기본 공격, 클랜 고유 스킬, 피 흡수/빈사 흡혈, 적 반격)에서 주사위 값과 스탯·상태이상에 따라 성공/실패·피해·회복·종료 상태를 결정해야 한다.
- **단계:**
  1. `DiceRoller.StartRoll`로 목표 주사위 값(`1~20`)을 정하고 지정 시간 동안 회전 연출 후 `IsRolling`이 끝나면 판정을 진행한다.
  2. 스토리 판정에서는 `20`이면 대성공, `1`이면 대실패, `주사위 + 스탯 >= DC`면 성공으로 판정해 플래그·HP·혈액을 반영하고 다음 노드로 전이한다.
  3. 전투에서는 기본 공격(`D20 + 근력` vs `9 + 적 방어`), 클랜 스킬(`트레미어` 피해+흡혈, `노스페라투` 피해+실명 1턴, `벤트루` 피해+경직 1턴), 피 흡수(적 HP 30% 이하 시 빈사 흡혈로 HP·혈액 회복, 아니면 혈액 소모 후 HP 회복)를 처리한 뒤 적 턴을 실행한다.
- **쓰는 곳 (클래스 · 메서드):** `DiceRoller.Update`, `PlayScene.UpdateDiceRolling`, `PlayScene.ApplyPendingChoiceOutcome`, `BattleSystem.ExecuteBasicAttack`, `BattleSystem.ExecuteClanSkill`, `BattleSystem.ExecuteBloodDrain`, `BattleSystem.ExecuteEnemyTurn`
- **시간 복잡도:** 단일 판정 및 턴 연산은 반복 탐색 없이 상수 시간 $O(1)$로 수행된다.
- **실제 게임과 다른 점:** 복잡한 TRPG 룰셋 대신 1d20 + 단일 스탯 보정, 3가지 전투 명령, 경직/실명 각 1턴 상태이상으로 단순화했다.

---

### 3-3. 한눈에 정리

| 이름 | 구분 | 쓰는 곳 | 시간 복잡도 | 한 줄 이유 |
| --- | --- | --- | --- | --- |
| `Dictionary<string, ScenarioNode>` / `Dictionary<string, int>` | 자료구조 | `DataManager`, `PlayScene` | 평균 $O(1)$ 조회 / $O(V + E)$ 구축 | `NodeId`로 노드를 빠르게 찾고 BFS 깊이를 저장하기 위해 사용함 |
| `Queue<string>` | 자료구조 | `BattleSystem`, `DataManager` | $O(1)$ (`Enqueue`/`Dequeue`) | 로그 최대 개수 초과 시 앞 요소 삭제 비용을 줄이기 위해 사용함 |
| `Cell[,]` / `AsciiParticle[128]` | 자료구조 | `Terminal`, `JuiceSystem` | $O(1)$ 접근 / $O(H \times W)$ 렌더 | 고정 콘솔 격자와 반복 파티클 연출에 적합하기 때문임 |
| 시나리오 그래프 BFS 깊이 계산 | 알고리즘 | `DataManager`, `PlayScene` | $O(V + E)$ | 분기·전투 노드가 있는 시나리오의 최단 단계 깊이를 구하기 위함임 |
| 백버퍼 행 단위 Dirty Diff 출력 | 알고리즘 | `Terminal` | $O(H \times W)$ | 변경된 행만 ANSI 시퀀스로 출력해 화면 갱신 부담을 줄이기 위함임 |
| 시각 폭 기반 문자열 줄바꿈·정렬 | 알고리즘 | `TextWidth`, `CharacterSelectScene`, `PlayScene` | $O(N)$ | 한글 전각(2칸)과 영문/기호(1칸) 폭 차이를 정확히 맞추기 위함임 |
| D20 판정 및 턴제 전투 계산 | 알고리즘 | `DiceRoller`, `PlayScene`, `BattleSystem` | $O(1)$ | 판정·스킬·흡혈·반격 규칙을 명확한 조건 분기로 처리하기 위함임 |

---

## 4. 참고 자료

- 그림 1: 직접 캡처 (`PlayScene` 콘솔 실행 화면)
- 그림 2~9: 리팩토링된 `BloodyAmnesia` C# 소스 코드 및 분석 템플릿 구조 기반 작성
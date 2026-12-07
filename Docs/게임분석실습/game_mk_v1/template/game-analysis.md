# 게임 분석: Jelly Sling Pro v3

| 항목 | 내용 |
| --- | --- |
| 게임 제목 | Jelly Sling Pro v3 |
| 출시 연도 · 개발 | 2026 · 개인 개발 (HTML5 Canvas) |
| 장르 | 물리 기반 아케이드 / 슬링샷 액션 |
| 분석한 판 (버전 · 플랫폼) | v3 · 웹 브라우저 (HTML/JS) |
| 분석한 사람 | 김태영 |
| 분석 날짜 | 2026-12-07 |

> **한 줄 요약:** 플레이어가 젤리를 당겨 조준·발사하고, 벽에 붙어 반동 도약하거나 아이템을 흡수하며 가시 장애물을 피해 최대 거리(DISTANCE)를 갱신하는 게임이다.

---

## 1. 실제 게임 분석

### 1-1. 게임 화면

![게임 화면](images/game-screen.png)

*그림 1. 젤리 슬링 프로(Jelly Sling Pro v3) 플레이 및 상태 머신 동작 화면 · 출처: 직접 캡처*

### 1-2. 화면에서 찾은 요소

| 화면 요소 | 하는 일 | 바뀌는 값 (상태) | 맡을 클래스 |
| --- | --- | --- | --- |
| 젤리 본체 및 꼬리 방울 | 다중 관절 소프트바디로 늘어나고 흔들리며 이동 | 위치, 속도, 관절 좌표 배열, 8단계 상태(FSM) | `JellyBody` |
| 상태 표시기 (HUD) | 현재 젤리의 8단계 행동 상태를 실시간 텍스트로 표시 | `IDLE`, `CHARGE`, `OVERCHARGE`, `LAUNCH`, `WOBBLE`, `WALL_STICK`, `SWALLOW`, `SPLAT` | `JellyStateMachine` |
| 거리 계기판 (DISTANCE) | 젤리가 올라간 최고 높이를 미터(m) 단위로 표시 | 현재 높이, 최고 기록(`0m`~) | `GameManager` |
| 상단 아이템 슬롯 | 삼킨 아이템을 흡수해 보관하고 효과를 발동 | 슬롯 내 아이템 목록, 개수 | `InventorySlot` |
| 벽 및 가시 장애물 | 벽은 젤리를 부착·미끄러지게 하고, 가시는 젤리를 파괴 | 장애물 위치, 크기, 충돌 판정 타입(벽/가시) | `Obstacle` |
| 입력 컨트롤러 (마우스/터치) | 드래그 방향과 길이를 계산해 발사 각도와 힘 전달 | 드래그 시작점, 현재 좌표, 충전 시간(과충전 여부) | `InputHandler` |

### 1-3. 관찰한 규칙

- **충전 및 과충전:** 플레이어가 화면을 길게 당기면 `CHARGE` 상태가 되며, 일정 시간 이상 유지하면 `OVERCHARGE`로 전이되어 붉게 달아오르고 진동한다.
- **발사 및 소프트바디 추적:** 손을 떼면 `LAUNCH` 상태로 궤적을 따라 본체가 늘어나며 발사되고, 꼬리 방울 노드들이 스프링 물리 연산으로 본체를 추적(`WOBBLE`)한다.
- **벽 부착 및 반동:** 이동 중 벽에 닿으면 `WALL_STICK` 상태로 전환되어 벽에 찰싹 붙어 천천히 미끄러지며, 재입력 시 반동 도약한다.
- **아이템 흡수:** 아이템과 충돌하면 `SWALLOW` 상태로 전환되어 젤리 내부로 삼킨 뒤 상단 슬롯(`SLOT`)으로 이동시킨다.
- **게임 오버:** 젤리가 가시 장애물에 닿으면 `SPLAT` 상태가 되며 산산조각 나고, 최종 기록과 `다시 도전하기` 버튼이 표시된다.

---

## 2. 클래스 설계

### 2-1. 클래스 다이어그램

![클래스 다이어그램](images/class-diagram.svg)

*그림 2. Jelly Sling Pro v3 클래스 다이어그램 · 그린 도구: SVG 코드 생성*

### 2-2. 클래스 설명

| 클래스 | 종류 | 가진 것 (필드) | 하는 것 (메서드) | 이렇게 나눈 이유 |
| --- | --- | --- | --- | --- |
| `GameManager` | 클래스 | `- state`, `- distance`, `- obstacles`, `- jelly`, `- slot` | `+ startGame()`, `+ update()`, `+ render()`, `+ gameOver()` | 게임 전체 루프, 점수(거리) 계산, 시작/종료 흐름을 총괄하기 위해 |
| `JellyBody` | 클래스 | `- nodes`, `- velocity`, `- radius`, `- fsm` | `+ applyForce()`, `+ updatePhysics()`, `+ stickToWall()`, `+ draw()` | 다중 관절 소프트바디의 물리 연산과 렌더링을 독립적으로 처리하기 위해 |
| `SoftNode` | 클래스 | `+ x`, `+ y`, `+ vx`, `+ vy`, `+ targetRadius` | `+ followTarget()` | 젤리 본체와 꼬리 방울 각각의 위치·속도 관절 데이터를 표현하기 위해 |
| `JellyStateMachine` | 클래스 | `- currentState`, `- chargeTimer` | `+ changeState()`, `+ updateState()`, `+ canLaunch()` | 8단계 상태 전이 조건과 상태별 제한 규칙을 한곳에서 관리하기 위해 |
| `JellyState` | 열거형 | `IDLE`, `CHARGE`, `OVERCHARGE`, `LAUNCH`, `WOBBLE`, `WALL_STICK`, `SWALLOW`, `SPLAT` | 없음 | 8가지 상태 이름을 문자열 오타 없이 명확하게 구분하기 위해 |
| `Entity` | 추상 클래스 | `# x`, `# y`, `# width`, `# height` | `+ update()`, `+ render()`, `+ checkCollision()` | 벽, 가시, 아이템 등 화면 내 오브젝트의 공통 좌표와 충돌 판정을 묶기 위해 |
| `Obstacle` | 클래스 (`Entity` 상속) | `- type` (Wall / Spike) | `+ onCollide(jelly)` | 벽 부착과 가시 파괴라는 서로 다른 충돌 반응을 처리하기 위해 |
| `Item` | 클래스 (`Entity` 상속) | `- itemType`, `- isSwallowed` | `+ absorbToSlot(slot)` | 젤리에게 삼켜져 상단 슬롯으로 흡수되는 고유 동작을 분리하기 위해 |
| `InventorySlot` | 클래스 | `- items`, `- maxCapacity` | `+ addItem()`, `+ useItem()`, `+ renderSlot()` | 흡수한 아이템의 보관 개수와 UI 슬롯 출력을 전담하기 위해 |

### 2-3. 관계 설명

| 관계 | 종류 | 설명 |
| --- | --- | --- |
| `Obstacle` → `Entity` | 상속 | `Obstacle`이 `Entity`의 좌표와 기본 충돌 검사 기능을 물려받는다. |
| `Item` → `Entity` | 상속 | `Item`이 `Entity`의 좌표와 렌더링 구조를 물려받는다. |
| `GameManager` → `JellyBody` | 포함 | `GameManager`가 플레이어 객체인 `JellyBody`를 생성하고 생명주기를 관리한다. |
| `JellyBody` → `SoftNode` | 포함 | `JellyBody`가 본체와 꼬리 방울을 구성하는 여러 개의 `SoftNode`를 가진다. |
| `JellyBody` → `JellyStateMachine` | 포함 | `JellyBody`가 자신의 행동 상태를 제어하기 위해 상태 머신을 가진다. |
| `JellyStateMachine` → `JellyState` | 연관 | `JellyStateMachine`이 현재 상태를 `JellyState` 열거형 값으로 참조한다. |
| `GameManager` → `Entity` | 포함 | `GameManager`가 맵에 배치된 장애물과 아이템 목록을 관리한다. |
| `Item` → `InventorySlot` | 사용 | 아이템이 흡수될 때 `InventorySlot`의 메서드를 호출해 슬롯에 등록한다. |

### 2-4. 설계 판단

- **추상 클래스로 만든 것과 이유:** `Entity`를 추상 클래스로 만들었다. 맵에 등장하는 벽, 가시, 아이템 모두 위치(`x`, `y`)와 충돌 판정 로직을 공통으로 가지므로 중복 코드를 줄일 수 있기 때문이다.
- **인터페이스로 만든 것과 이유:** 별도 인터페이스는 두지 않았다. 모든 맵 오브젝트가 `Entity`라는 단일 상속 계층 안에서 공통 속성을 공유하므로 추상 클래스만으로 충분했다.
- **고민했지만 따로 만들지 않은 클래스와 이유:** `Spike`와 `Wall`을 별도 클래스로 나눌지 고민했으나, 움직임 없이 충돌 시 결과(부착 vs 파괴)만 다르므로 `Obstacle` 내부의 `type` 구분으로 통합해 클래스 수를 줄였다.

---

## 3. 자료구조와 알고리즘

### 3-1. 자료구조

#### ① 배열 / 리스트 (`SoftNode[]`) — 다중 관절 소프트바디 표현

![자료구조 1](images/ds-1.svg)

*그림 3. 머리 관절과 꼬리 방울 관절이 인덱스 순서대로 연결된 배열 구조*

- **담는 것:** 젤리 머리와 뒤따르는 꼬리 방울들의 좌표(`x, y`), 속도(`vx, vy`), 반지름 정보(`SoftNode` 객체)
- **쓰는 클래스:** `JellyBody`
- **고른 이유:** 머리 노드(0번)부터 마지막 꼬리 노드(N-1번)까지 순서대로 순회하며 앞 노드의 위치를 추적해야 하므로, 인덱스 접근과 순차 순회가 빠른 배열(리스트)이 가장 적합하다.
- **주요 연산과 시간 복잡도:** 전체 관절 물리 갱신 순회 $O(N)$ ($N$은 관절 수, 보통 5~10개로 상수 시간에 가까움)

```csharp
// 다중 관절 소프트바디 노드 구조 및 순차 추적
class SoftNode {
    public float x, y, vx, vy, radius;
}

List<SoftNode> nodes = new List<SoftNode>();
```

#### ② 큐 / 고정 크기 리스트 (`Item[]`) — 상단 아이템 슬롯 관리

![자료구조 2](images/ds-2.svg)

*그림 4. 삼킨 아이템이 상단 슬롯에 순서대로 적재되는 구조*

- **담는 것:** `SWALLOW` 상태에서 젤리가 삼켜 흡수한 `Item` 객체
- **쓰는 클래스:** `InventorySlot`
- **고른 이유:** 화면 상단 슬롯의 제한된 칸 수만큼 아이템을 순서대로 채워 넣고, UI 렌더링 시 왼쪽부터 차례로 그리기 위해 선형 리스트(또는 큐) 구조를 선택했다.
- **주요 연산과 시간 복잡도:** 아이템 삽입 $O(1)$, 슬롯 UI 전체 렌더링 순회 $O(K)$ ($K$는 최대 슬롯 수)

```csharp
// 상단 슬롯 아이템 추가
public bool AddItem(Item item) {
    if (items.Count >= maxCapacity) return false;
    items.Add(item);
    return true;
}
```

### 3-2. 알고리즘

#### ① 유한 상태 머신 (FSM) 전이 알고리즘 — 8단계 젤리 행동 제어

![알고리즘 1](images/algo-1.svg)

*그림 5. 사용자 입력과 물리 충돌 조건에 따른 8단계 상태 전이 흐름도*

- **문제:** 드래그 시간, 공중 체공, 벽 접촉, 아이템 접촉, 가시 충돌 등 복합적인 상황에서 젤리의 물리 반응과 시각 효과(진동, 늘어남, 흡수, 파편화)가 충돌하지 않도록 제어해야 한다.
- **단계:**
  1. 매 프레임 `updateState()`에서 현재 `currentState`를 확인한다.
  2. `CHARGE` 상태에서 누른 시간이 임계값(`overchargeThreshold`)을 넘으면 `OVERCHARGE`로 전이하고 진동 오프셋을 적용한다.
  3. 포인터를 떼면 `LAUNCH`로 전이해 발사 벡터를 부여하고, 직후 꼬리 관절이 흔들리는 `WOBBLE` 상태로 전환한다.
  4. 이동 중 충돌 이벤트가 발생하면 대상에 따라 `WALL_STICK`(벽), `SWALLOW`(아이템), `SPLAT`(가시)으로 즉시 상태를 전이한다.
- **쓰는 곳 (클래스 · 메서드):** `JellyStateMachine.updateState()`, `JellyStateMachine.changeState()`
- **시간 복잡도:** $O(1)$ (현재 상태에 따른 조건 분기만 수행)
- **실제 게임과 다른 점:** 실제 게임에서는 `SWALLOW` 애니메이션이 끝난 뒤 이전 상태(`WOBBLE` 또는 `IDLE`)로 복귀하는 타이머가 함께 동작한다.

```csharp
public void UpdateState(float dt, bool isDragging, CollisionType hit) {
    if (hit == CollisionType.Spike) {
        ChangeState(JellyState.SPLAT);
        return;
    }
    if (currentState == JellyState.CHARGE && isDragging) {
        chargeTimer += dt;
        if (chargeTimer >= OVERCHARGE_TIME) ChangeState(JellyState.OVERCHARGE);
    }
}
```

#### ② 스프링 감쇠 추적 알고리즘 (Spring-Damper Chain) — 꼬리 방울 물리 연출

![알고리즘 2](images/algo-2.svg)

*그림 6. 앞선 관절의 좌표를 목표점으로 삼아 탄성 계수와 감쇠를 적용해 따라가는 계산 과정*

- **문제:** 젤리가 발사되거나 벽에 부딪힐 때 딱딱한 원이 아니라 말랑말랑하게 늘어나고 출렁이는 다중 관절 움직임을 만들어야 한다.
- **단계:**
  1. 0번 노드(머리)의 위치를 중력과 발사 속도에 따라 먼저 갱신한다.
  2. 1번 노드부터 마지막 노드까지 반복문을 돌며 바로 앞 노드(`nodes[i - 1]`)와의 거리 차이(`dx, dy`)를 구한다.
  3. 거리 차이에 탄성 계수(`stiffness`)를 곱해 가속도를 더하고, 감쇠 계수(`damping`)를 곱해 속도를 줄인 뒤 좌표를 갱신한다.
- **쓰는 곳 (클래스 · 메서드):** `JellyBody.updatePhysics()`
- **시간 복잡도:** $O(N)$ ($N$은 관절 개수)
- **실제 게임과 다른 점:** 실제 구현에서는 젤리가 너무 길게 찢어지지 않도록 관절 간 최대 거리 제한(Distance Constraint) 보정이 추가될 수 있다.

```csharp
for (int i = 1; i < nodes.Count; i++) {
    float dx = nodes[i - 1].x - nodes[i].x;
    float dy = nodes[i - 1].y - nodes[i].y;
    nodes[i].vx = (nodes[i].vx + dx * stiffness) * damping;
    nodes[i].vy = (nodes[i].vy + dy * stiffness) * damping;
    nodes[i].x += nodes[i].vx;
    nodes[i].y += nodes[i].vy;
}
```

### 3-3. 한눈에 정리

| 이름 | 구분 | 쓰는 곳 | 시간 복잡도 | 한 줄 이유 |
| --- | --- | --- | --- | --- |
| 관절 배열 (`SoftNode[]`) | 자료구조 | `JellyBody` | $O(N)$ | 머리부터 꼬리까지 순서대로 위치를 추적하기 위해 |
| 슬롯 리스트 (`Item[]`) | 자료구조 | `InventorySlot` | $O(1)$ | 흡수한 아이템을 상단 슬롯에 순서대로 적재하기 위해 |
| 8단계 상태 머신 (FSM) | 알고리즘 | `JellyStateMachine` | $O(1)$ | 충전·발사·벽부착·흡수·파괴 상태를 명확히 분리 제어하기 위해 |
| 스프링 감쇠 추적 | 알고리즘 | `JellyBody` | $O(N)$ | 꼬리 방울이 탄성 있게 따라오는 소프트바디 물리를 구현하기 위해 |

---

## 4. 참고 자료

- 그림 1: 직접 제작한 `Jelly Sling Pro v3` 실행 화면 캡처
- 그림 2~6: 분석 내용을 바탕으로 직접 작성한 UML 및 자료구조·알고리즘 도식 (SVG)

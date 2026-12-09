PROJECT_SPEC.md
C# Console Game Prototype — Project Specification
1. 프로젝트 개요
프로젝트 목적

Windows 명령 프롬프트에서 실행 가능한 C# 콘솔 게임 프로토타입을 제작한다.

상용화 목적이 아닌 게임 시스템, 데이터 관리, 게임 진행 구조 및 플레이 경험을 검증하기 위한 프로젝트다.

핵심 콘셉트

게임의 시각적 차원 확장:

Point → Line → Plane → Volume

Point: 플레이어의 시작 형태
Line: 횡스크롤 게임 세계
Plane: 탑다운 게임 세계
Volume: 콘솔 문자와 기호를 이용한 입체적 표현

콘솔 환경의 한계를 고려해 ASCII 문자, 색상, 좌표 및 기호를 활용한다.

2. 개발 환경
항목	설정
언어	C#
프레임워크	.NET 9.0
실행 환경	Windows
프로젝트 유형	Console Application
데이터 형식	JSON
JSON 라이브러리	Newtonsoft.Json
IDE	Visual Studio 또는 VS Code
배포 형식	ZIP 압축파일

외부 게임 엔진은 사용하지 않는다.

필요한 NuGet 패키지는 Newtonsoft.Json 하나를 기본으로 한다.

3. 개발 원칙
단순하고 빠르게 구현한다.
과도한 추상화와 복잡한 디자인 패턴을 피한다.
기능별 C# 클래스를 구분한다.
게임 데이터는 JSON 파일로 관리한다.
게임 로직과 데이터 설정을 분리한다.
모든 게임 기능은 기존 구조에 확장하는 방식으로 추가한다.
기존 JSON 필드와 클래스 이름을 임의로 삭제하거나 변경하지 않는다.
기존 데이터와 호환되는 기본값을 제공한다.
게임은 별도 서버 없이 로컬에서 실행 가능해야 한다.
최종 프로젝트는 ZIP으로 전달할 수 있어야 한다.
4. 기본 프로젝트 구조
text
ConsoleGame/
│
├── ConsoleGame.csproj
├── Program.cs
│
├── Core/
│   ├── Game.cs
│   ├── GameLoop.cs
│   ├── SceneManager.cs
│   └── GameState.cs
│
├── Scenes/
│   ├── TitleScene.cs
│   ├── SettingsScene.cs
│   ├── SideScrollScene.cs
│   ├── TopDownScene.cs
│   └── ResultScene.cs
│
├── Entities/
│   ├── Player.cs
│   └── GameObject.cs
│
├── Systems/
│   ├── InputSystem.cs
│   ├── PhysicsSystem.cs
│   ├── CollisionSystem.cs
│   └── RenderSystem.cs
│
├── Data/
│   ├── JsonDataManager.cs
│   ├── GameData.cs
│   └── Models.cs
│
├── DataFiles/
│   ├── game.json
│   ├── player.json
│   ├── stages.json
│   ├── objects.json
│   ├── dialogue.json
│   ├── balance.json
│   └── settings.json
│
├── README.md
└── .gitignore


위 구조는 기본 권장안이다.

구현을 위해 불필요한 파일이나 클래스를 추가하지 않는다.

5. 게임 장면 구성
TITLE
게임 시작
설정
게임 종료
SETTINGS
난이도 설정
사운드 설정값 저장
화면 표시 설정
설정값 JSON 저장
SIDE SCROLL

첫 번째 플레이 구간이다.

플레이어는 점(Point)으로 표시한다.
지형은 선(Line)으로 표시한다.
좌우 이동
점프
중력
바닥 충돌
장애물
스테이지 진행

콘솔에서는 문자와 좌표를 이용해 화면을 표현한다.

TOP DOWN

두 번째 플레이 구간이다.

플레이어 상하좌우 이동
2차원 좌표 기반 이동
벽 및 장애물 충돌
오브젝트 상호작용
스테이지 진행
VOLUME 표현

실제 3D 엔진을 사용하지 않는다.

문자, 색상, 높이 표시, 그림자 기호 등을 이용해 입체감을 표현한다.

예시:

text
       ______
      /     /|
     /_____/ |
     |     | |
     |     | /
     |_____|/

RESULT
CLEAR
FAIL
재시작
타이틀 복귀
종료
6. 기본 게임 루프

게임은 다음 구조를 사용한다.

text
Initialize
    ↓
Load JSON Data
    ↓
Start Game
    ↓
Game Loop
    ├── Process Input
    ├── Update Game State
    ├── Update Player
    ├── Update Collision
    ├── Update Scene
    └── Render Console
    ↓
Check Game State
    ├── Continue
    ├── Clear
    ├── Fail
    └── Exit

게임 루프 요구사항
입력 처리와 게임 업데이트를 분리한다.
화면 출력과 게임 로직을 분리한다.
Delta Time을 적용할 수 있도록 설계한다.
콘솔 환경에 적합한 간단한 업데이트 주기를 사용한다.
입력이 없는 상황에서 불필요한 CPU 사용을 방지한다.
게임 종료 시 정상적으로 루프를 종료한다.

프로토타입에서는 복잡한 멀티스레딩이나 실시간 렌더링 엔진을 만들지 않는다.

7. JSON 데이터 관리

모든 밸런스와 콘텐츠 데이터는 JSON으로 관리한다.

game.json

게임의 기본 설정을 저장한다.

json
{
  "gameName": "Dimension",
  "version": "0.1.0",
  "startScene": "Title",
  "defaultDifficulty": "Normal"
}

player.json
json
{
  "player": {
    "name": "Player",
    "maxHealth": 100,
    "moveSpeed": 5,
    "jumpPower": 8,
    "gravity": 20
  }
}

stages.json
json
{
  "stages": [
    {
      "id": "stage_001",
      "name": "Line World",
      "sceneType": "SideScroll",
      "width": 100,
      "height": 20,
      "nextStage": "stage_002"
    },
    {
      "id": "stage_002",
      "name": "Plane World",
      "sceneType": "TopDown",
      "width": 30,
      "height": 20,
      "nextStage": null
    }
  ]
}

objects.json
json
{
  "objects": [
    {
      "id": "obstacle_001",
      "name": "Wall",
      "type": "Obstacle",
      "symbol": "#",
      "blocking": true
    },
    {
      "id": "object_002",
      "name": "Goal",
      "type": "Goal",
      "symbol": "G",
      "blocking": false
    }
  ]
}

dialogue.json
json
{
  "dialogues": [
    {
      "id": "intro_001",
      "speaker": "System",
      "text": "A new dimension begins."
    },
    {
      "id": "intro_002",
      "speaker": "System",
      "text": "Move forward."
    }
  ]
}

balance.json
json
{
  "difficulty": {
    "Easy": {
      "playerHealthMultiplier": 1.5,
      "damageMultiplier": 0.5
    },
    "Normal": {
      "playerHealthMultiplier": 1.0,
      "damageMultiplier": 1.0
    },
    "Hard": {
      "playerHealthMultiplier": 0.7,
      "damageMultiplier": 1.5
    }
  }
}

settings.json
json
{
  "difficulty": "Normal",
  "showDebug": false,
  "screenWidth": 80,
  "screenHeight": 25,
  "useColor": true
}

8. JSON 처리 규칙

Newtonsoft.Json을 이용한다.

필수 기능:

JSON 파일 읽기
JSON 데이터를 C# 객체로 변환
C# 객체를 JSON으로 저장
설정값 변경 및 저장
파일이 없는 경우 기본 데이터 생성
JSON 파싱 오류 처리

JSON 파일의 경로는 실행 위치에 종속되지 않도록 관리한다.

개발 및 실행 환경에서 DataFiles 폴더를 찾을 수 있도록 프로젝트 출력 폴더에 데이터 파일을 복사한다.

기존 JSON에 신규 필드를 추가할 경우 기존 데이터가 없어도 기본값으로 실행되도록 한다.

9. 클래스 역할
클래스	책임
Game	전체 게임 초기화 및 실행
GameLoop	게임 반복 처리
SceneManager	장면 전환
Player	플레이어 상태 및 이동
GameObject	게임 오브젝트 데이터
InputSystem	키보드 입력
PhysicsSystem	간단한 이동 및 중력
CollisionSystem	충돌 판정
RenderSystem	콘솔 화면 출력
JsonDataManager	JSON 읽기 및 저장

기능이 단순한 경우 여러 기능을 하나의 클래스에 포함해도 된다.

불필요한 클래스 증가는 피한다.

10. 콘솔 화면 표현
Console.Clear() 호출을 남발하지 않는다.
가능한 경우 화면을 버퍼에 구성한 뒤 출력한다.
플레이어와 오브젝트를 문자로 표시한다.
Console.ForegroundColor를 활용한다.
터미널 크기에 맞게 화면을 구성한다.
지원하지 않는 콘솔 환경에서는 기본 문자 출력으로 대체한다.

입력은 기본적으로 Console.ReadKey(true)를 활용한다.

실시간 이동과 입력 처리가 필요한 구간은 입력 처리 방식을 단순하게 유지하고, 필요하면 입력 전용 처리와 업데이트 주기를 분리한다.

11. 최종 완료 기준

다음 기능이 실제로 작동해야 한다.

게임 실행
타이틀 메뉴
설정 변경 및 저장
횡스크롤 플레이
탑다운 플레이
기본 충돌 및 이동
장면 전환
대사 출력
클리어 및 실패
타이틀 복귀
JSON 데이터 읽기
JSON 데이터 저장
12. 최종 결과물

다음 항목을 제공한다.

전체 C# 소스 코드
ConsoleGame.csproj
모든 JSON 데이터
README.md
실행 방법
빌드 및 테스트 방법
완성된 ZIP 압축파일

ZIP 파일을 압축 해제한 뒤 .NET 9.0 SDK가 설치된 Windows 환경에서 빌드 및 실행할 수 있어야 한다.

실행 방법:

powershell
dotnet restore
dotnet build
dotnet run


완성되지 않은 기능은 완료된 것처럼 표시하지 않는다.
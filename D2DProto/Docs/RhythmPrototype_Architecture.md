# Rhythm Prototype 구조 문서

이 문서는 지금까지 만든 Unity 리듬 프로토타입 코드를 쉽게 이해하기 위한 설명서입니다.
중학생 코더가 읽어도 흐름을 따라갈 수 있도록, 어려운 말은 최대한 풀어서 적었습니다.

## 한 줄 요약

노래의 BPM을 기준으로 적을 박자에 맞춰 생성하고, 적이 플레이어에게 도착하는 순간 방향키 입력으로 맞추는 리듬 액션 프로토타입입니다.

## 폴더 구조

```text
Assets/Scripts
├─ Game
│  ├─ Core
│  │  └─ BeatPrototypeController.cs
│  ├─ Combat
│  │  ├─ BeatDirection.cs
│  │  ├─ BeatEnemy.cs
│  │  ├─ BeatHitbox.cs
│  │  ├─ BeatLaneCatalog.cs
│  │  └─ BeatSpawnPatternCatalog.cs
│  └─ Effects
│     ├─ BeatCameraShake.cs
│     ├─ BeatImageAsset.cs
│     ├─ BeatImpactBurst.cs
│     ├─ BeatPunchScale.cs
│     ├─ BeatScreenLight.cs
│     └─ BeatVisualUtility.cs
├─ Song
│  ├─ BeatSceneBootstrap.cs
│  ├─ BeatScenes.cs
│  ├─ LevelInfo.cs
│  ├─ LevelLibrary.cs
│  ├─ SongChoice.cs
│  ├─ SongInfo.cs
│  └─ SongLibrary.cs
└─ UI
   └─ SongSelectController.cs
```

## 클래스 다이어그램

```mermaid
classDiagram
    class BeatPrototypeController {
        +Start()
        +Update()
        +TryHitEnemy(enemy, dir) bool
        +RegisterMiss(enemy)
        +ShowApproachLight(position)
        +ShowFastApproachLight(position)
        -ReadInput()
        -SpawnPhrase(beat)
        -BeatToDsp(beat) double
    }

    class BeatEnemy {
        +Direction
        +ArrivalDsp
        +TravelBeats
        +CurrentColor
        +Initialize(...)
        +CanBeHit(dspNow, window) bool
        +Consume()
        -EvaluateBeatStepPosition(dspNow)
    }

    class BeatHitbox {
        +Initialize(owner, direction, hold)
        +Fire() bool
        -CheckOverlaps() bool
        -TryHit(collider) bool
    }

    class BeatDirection {
        <<enum>>
        Left
        Right
        Up
        UpLeft
        UpRight
    }

    class BeatLane {
        +Direction
        +DirectionVector
    }

    class BeatLaneCatalog {
        +All
        +Get(direction) BeatLane
    }

    class BeatSpawnPatternCatalog {
        +GetRandomPattern(allowMultiPattern) BeatDirection[]
    }

    class SongInfo {
        +Id
        +Title
        +ResourceName
        +AssetPath
        +Bpm
        +SpawnEvery
        +TravelBeats
        +ChainChance
    }

    class SongLibrary {
        +DefaultSong
        +SampleSceneSong
        +GetSongs() List~SongInfo~
    }

    class LevelInfo {
        +Id
        +Title
        +ChainScale
        +OffbeatChance
        +OffbeatStep
        +AllowMultiPatterns
    }

    class LevelLibrary {
        +Single
        +Chain
        +Offbeat
        +DefaultLevel
    }

    class SongChoice {
        +Select(song, level)
        +GetForScene(sceneName) SongInfo
        +GetLevelForScene(sceneName) LevelInfo
    }

    class SongSelectController {
        +Start()
        -BuildUi()
        -SelectSong(song, level)
    }

    class BeatSceneBootstrap {
        +HookSceneLoads()
    }

    class BeatImageAsset {
        +LoadSprite(resourcePath, editorAssetPath, ppu) Sprite
    }

    class BeatScreenLight {
        +FlashVertical(sprite, position, duration, alpha, widthScale)
    }

    class BeatImpactBurst {
        +Spawn(position, color, strength)
    }

    class BeatCameraShake {
        +Shake(time, power)
    }

    class BeatPunchScale {
        +Punch(time, scale)
    }

    BeatPrototypeController --> SongInfo : 선택한 곡 사용
    BeatPrototypeController --> LevelInfo : 선택한 레벨 사용
    BeatPrototypeController --> BeatEnemy : 적 생성/관리
    BeatPrototypeController --> BeatHitbox : 방향별 히트박스 관리
    BeatPrototypeController --> BeatSpawnPatternCatalog : 스폰 방향 조합 요청
    BeatPrototypeController --> BeatLaneCatalog : 방향 벡터 요청
    BeatPrototypeController --> BeatImageAsset : 빛 이미지 로드
    BeatPrototypeController --> BeatScreenLight : 노란/빨간 빛 표시
    BeatPrototypeController --> BeatImpactBurst : 타격 파편 표시
    BeatPrototypeController --> BeatCameraShake : 카메라 흔들기
    BeatPrototypeController --> BeatPunchScale : 플레이어 타격감
    BeatEnemy --> BeatPrototypeController : 히트/미스/빛 요청
    BeatHitbox --> BeatPrototypeController : 적 히트 판정 요청
    SongSelectController --> SongLibrary : 곡 목록 표시
    SongSelectController --> LevelLibrary : 레벨 버튼 표시
    SongSelectController --> SongChoice : 선택 저장
    BeatSceneBootstrap --> SongSelectController : 시작 씬에 설치
    BeatSceneBootstrap --> BeatPrototypeController : 게임 씬에 설치
```

## 핵심 클래스 설명

### BeatPrototypeController

게임의 중심 관리자입니다.

주요 역할은 다음과 같습니다.

- 노래를 시작합니다.
- BPM으로 박자 길이를 계산합니다.
- 적을 박자에 맞춰 생성합니다.
- 방향키 입력을 읽습니다.
- 히트, 미스, 콤보, 헛침을 계산합니다.
- 타격음, 카메라 흔들림, 빛 효과를 실행합니다.
- 노래가 끝나면 시작 씬으로 돌아갑니다.

중요한 계산:

```csharp
BeatSec = 60 / BPM
```

예를 들어 BPM이 120이면:

```text
60 / 120 = 0.5초
```

즉 한 박자가 0.5초입니다.

### BeatEnemy

적 한 마리를 담당합니다.

적은 그냥 계속 일정하게 움직이는 것이 아니라, 박자 지점마다 이동합니다.
예를 들어 3박자 적이면:

```text
시작점 -> 1박자 지점 -> 2박자 지점 -> 플레이어 앞
```

그리고 마지막 박자로 갈수록 더 많이 움직이도록 `Mathf.Pow`를 사용합니다.
그래서 초반에는 조금 다가오고, 마지막에 확 다가오는 느낌이 납니다.

빛 효과도 여기서 요청합니다.

- 2박자 적: 첫 번째 이동 도착 때 빨간 빛
- 3박자 이상 적: 두 번째 이동 도착 때 노란 빛

### BeatHitbox

플레이어가 공격할 때 잠깐 켜지는 콜라이더입니다.

방향키를 누르면 해당 방향 히트박스가 켜지고, 적과 겹쳤는지 검사합니다.

검사 방법은 두 가지를 같이 씁니다.

- Unity Trigger 이벤트
- `Physics.OverlapBox`

`OverlapBox`를 같이 쓰는 이유는, 같은 프레임에 충돌이 지나가서 Trigger 이벤트가 빠질 수도 있기 때문입니다.

### BeatDirection

공격과 적 방향을 나타내는 enum입니다.

```text
Left
Right
Up
UpLeft
UpRight
```

### BeatLaneCatalog

방향마다 적이 어디서 날아와야 하는지 벡터를 알려줍니다.

예:

```text
Left    -> Vector3.left
Right   -> Vector3.right
Up      -> Vector3.up
UpLeft  -> (-1, 1)
UpRight -> (1, 1)
```

### BeatSpawnPatternCatalog

적이 한 번에 어떤 방향 조합으로 나올지 정합니다.

레벨에 따라 다르게 동작합니다.

- Single 레벨: 한 번에 적 1마리
- Chain, Offbeat 레벨: 동시에 나오는 패턴도 허용

### SongInfo

곡 하나의 정보를 담는 데이터 클래스입니다.

담고 있는 값:

- 곡 이름
- 오디오 파일 경로
- BPM
- 몇 초마다 적을 만들지
- 적이 2박자로 올지, 3박자로 올지
- 연속 패턴 확률

### LevelInfo

레벨 하나의 정보를 담는 데이터 클래스입니다.

현재 레벨:

| 레벨 | 설명 |
|---|---|
| Single | 적이 한 마리씩 나옵니다. 연속 패턴 없음 |
| Chain | 정박 기준으로 연속해서 나옵니다 |
| Offbeat | 정박 연속 + 반 박자 엇박도 섞입니다 |

### SongSelectController

시작 화면 UI를 코드로 직접 만듭니다.

곡마다 버튼이 3개씩 생깁니다.

```text
Single / Chain / Offbeat
```

버튼을 누르면 `SongChoice`에 선택한 곡과 레벨을 저장하고 `GameScene`으로 이동합니다.

### SongChoice

씬이 바뀌어도 선택한 곡과 레벨을 기억하는 클래스입니다.

예:

```text
StartScene에서 Kanden + Chain 선택
-> SongChoice가 저장
-> GameScene에서 BeatPrototypeController가 꺼내 씀
```

### BeatSceneBootstrap

씬이 로드될 때 필요한 오브젝트를 자동으로 만듭니다.

- StartScene이면 `SongSelectController` 생성
- 게임 씬이면 `BeatPrototypeController` 생성

즉 씬에 직접 오브젝트를 배치하지 않아도 코드가 알아서 시작됩니다.

## 입력 처리 구조

방향키 입력은 단순히 한 키만 보는 것이 아닙니다.

현재 규칙:

| 입력 | 켜지는 히트박스 |
|---|---|
| 왼쪽 | Left |
| 오른쪽 | Right |
| 위 | Up |
| 위 + 오른쪽 | Up, Right, UpRight |
| 위 + 왼쪽 | Up, Left, UpLeft |
| 왼쪽 + 오른쪽 | Left, Right |

대각선 입력은 사람이 완전히 같은 프레임에 누르기 어렵습니다.
그래서 아주 짧은 입력 버퍼를 둡니다.

```text
chordWait = 0.035초
```

즉 `위`를 누르고 아주 짧게 뒤에 `오른쪽`을 누르면, 두 입력을 하나로 묶어서 처리합니다.

## 콤보와 헛침 규칙

성공하면 콤보가 오릅니다.

적을 놓치면 미스가 되고 콤보가 끊깁니다.

키를 눌렀는데 적과 아무 충돌도 없으면 헛침입니다.

```text
헛침 2번 연속 -> 콤보 끊김
```

중요한 점:

대각선 입력처럼 히트박스가 여러 개 켜져도, 하나의 입력 묶음으로 봅니다.
그래서 한 번 눌렀는데 헛침이 3번 올라가지 않습니다.

## 스폰 구조

스폰은 초 단위 하드코딩이 아니라 박자 단위로 계산합니다.

중심 공식:

```csharp
BeatToDsp(beat) = songDsp + song.Offset + beat * BeatSec
```

뜻:

- `songDsp`: 노래가 실제로 시작된 오디오 시간
- `Offset`: 곡마다 첫 박자가 살짝 밀릴 때 보정하는 값
- `beat`: 몇 번째 박자인지
- `BeatSec`: 한 박자의 길이

그래서 BPM이 바뀌어도 적 스폰과 이동 타이밍이 같이 바뀝니다.

## 레벨별 스폰 차이

### Single

```text
한 번에 적 1마리
연속 스폰 없음
엇박 없음
```

가장 단순한 연습용 레벨입니다.

### Chain

```text
연속 스폰 있음
정박 간격으로 따닥 들어옴
엇박 없음
```

예:

```text
1박, 2박, 3박
```

### Offbeat

```text
연속 스폰 있음
정박도 나오고 반 박자 엇박도 섞임
```

예:

```text
1박, 1.5박, 2박
```

## 적 이동 방식

적은 시작 위치에서 플레이어 위치까지 바로 직선으로 한 번에 오지 않습니다.

먼저 박자별 지점을 만듭니다.

```text
시작점
1박자 지점
2박자 지점
도착점
```

그리고 현재 오디오 시간이 어느 박자 구간인지 보고 위치를 계산합니다.

기술적으로는 `Vector3.Lerp`를 사용합니다.

```csharp
Vector3.Lerp(이전지점, 다음지점, 비율)
```

`Lerp`는 두 점 사이를 부드럽게 이동할 때 많이 쓰는 함수입니다.

## 타이밍을 맞추는 핵심 기술

이 프로젝트는 `Time.time`만 믿지 않습니다.

음악 타이밍에는 Unity의 오디오 시간인 `AudioSettings.dspTime`을 씁니다.

이유:

```text
프레임은 컴퓨터 상태에 따라 흔들릴 수 있음
오디오 DSP 시간은 음악 재생 기준이라 더 정확함
```

그래서 적 도착 판정도 이렇게 봅니다.

```text
현재 dspTime이 적의 ArrivalDsp 근처인가?
```

`hit.window` 안에 들어오면 성공입니다.

## 이미지 빛 효과

사용 이미지:

```text
Assets/Resource/img/yellowLight.png
Assets/Resource/img/redLight.png
```

담당 클래스:

- `BeatImageAsset`
- `BeatScreenLight`

`BeatImageAsset`은 이미지 파일을 Sprite로 읽고 캐싱합니다.
캐싱은 같은 이미지를 여러 번 새로 만들지 않기 위해 저장해두는 것입니다.

`BeatScreenLight`는 Sprite를 화면 위아래에 닿게 크게 보여줍니다.
빛의 중심은 적 위치에 맞춥니다.

## 타격감 효과

적을 맞추면 여러 효과가 동시에 나옵니다.

| 효과 | 담당 클래스 |
|---|---|
| 타격음 | AudioSource |
| 카메라 흔들림 | BeatCameraShake |
| 플레이어 크기 펀치 | BeatPunchScale |
| 큐브 파편 | BeatImpactBurst |
| 적 제거 | BeatEnemy.Consume |

2박자 적은 더 빠르게 다가오기 때문에 타격 피드백이 조금 더 강하게 들어갑니다.

## 사용한 주요 기술

### Unity MonoBehaviour

`Start`, `Update`, `OnTriggerEnter` 같은 Unity 생명주기를 사용합니다.

### C# 클래스 분리

한 클래스가 모든 일을 하지 않게 역할별로 나눴습니다.

예:

- 게임 전체: `BeatPrototypeController`
- 적: `BeatEnemy`
- 공격 판정: `BeatHitbox`
- 곡 데이터: `SongInfo`
- 레벨 데이터: `LevelInfo`
- 이펙트: `Effects` 폴더

### BPM 기반 타이밍

노래의 BPM으로 한 박자 길이를 계산합니다.

```text
한 박자 길이 = 60 / BPM
```

### AudioSettings.dspTime

음악과 정확히 맞추기 위해 오디오 시간을 사용합니다.

### Vector3.Lerp

적을 한 점에서 다른 점으로 이동시키는 보간 기술입니다.

### Collider와 Trigger

공격 판정과 적 충돌에 사용합니다.

### Physics.OverlapBox

Trigger 이벤트가 놓칠 수 있는 충돌을 직접 검사합니다.

### SceneManager

시작 화면에서 게임 화면으로 이동하고, 게임이 끝나면 다시 시작 화면으로 돌아갑니다.

### Runtime UI

Unity 에디터에서 UI를 미리 만들지 않고, `SongSelectController`가 코드로 Canvas와 Button을 생성합니다.

### Resources와 AssetDatabase

이미지와 음악을 불러오는 데 사용합니다.

- `Resources.Load`: 빌드에서도 쓸 수 있는 방식
- `AssetDatabase.LoadAssetAtPath`: Unity 에디터에서 파일 경로로 직접 읽는 방식

### MaterialPropertyBlock

적 색을 바꿀 때 머티리얼을 계속 새로 만들지 않기 위해 사용합니다.

## 값을 바꾸고 싶을 때

### 곡 BPM 바꾸기

파일:

```text
Assets/Scripts/Song/SongLibrary.cs
```

예:

```csharp
new SongInfo("zzz", "zzz", "zzz", "Assets/Resource/zzz.mp3", 120f, ...)
```

여기서 `120f`가 BPM입니다.

### 레벨 설정 바꾸기

파일:

```text
Assets/Scripts/Song/LevelLibrary.cs
```

예:

```csharp
public static readonly LevelInfo Offbeat =
    new LevelInfo("offbeat", "Offbeat", 1f, 0.45f, 0.5f, true);
```

뜻:

```text
1f     -> 연속 패턴 사용
0.45f  -> 45% 확률로 엇박 사용
0.5f   -> 반 박자 엇박
true   -> 동시 패턴 허용
```

### 판정 난이도 바꾸기

파일:

```text
Assets/Scripts/Game/Core/BeatPrototypeController.cs
```

`HitCfg` 안의 값:

```text
window    -> 성공 판정 시간
hold      -> 히트박스가 켜져 있는 시간
chordWait -> 동시 입력으로 묶어주는 짧은 대기 시간
```

## 게임 전체 흐름

```mermaid
flowchart TD
    A[StartScene 시작] --> B[SongSelectController가 UI 생성]
    B --> C[곡과 레벨 선택]
    C --> D[SongChoice에 선택 저장]
    D --> E[GameScene 로드]
    E --> F[BeatPrototypeController 시작]
    F --> G[노래 재생 예약]
    G --> H[박자에 맞춰 적 스폰]
    H --> I[적이 플레이어 쪽으로 이동]
    I --> J[플레이어가 방향키 입력]
    J --> K{타이밍과 방향이 맞나?}
    K -->|맞음| L[히트, 콤보 증가, 이펙트]
    K -->|놓침| M[미스 또는 헛침 처리]
    L --> H
    M --> H
    H --> N{노래 끝 + 남은 적 없음?}
    N -->|아니오| H
    N -->|예| O[StartScene으로 복귀]
```

## 앞으로 확장하기 좋은 지점

### 곡별 패턴 파일 만들기

지금은 랜덤 스폰입니다.
나중에는 곡마다 직접 만든 패턴 데이터를 읽게 만들 수 있습니다.

예:

```text
1박 Left
2박 UpRight
2.5박 Right
4박 Left+Right
```

### 실제 캐릭터 애니메이션 연결

현재는 큐브와 간단한 이펙트로 되어 있습니다.
나중에 플레이어 모델이나 몬스터 스프라이트를 붙일 수 있습니다.

### 판정 등급 추가

지금은 성공/실패 중심입니다.
나중에는 이런 식으로 나눌 수 있습니다.

```text
Perfect
Good
Bad
Miss
```

## 정리

이 프로젝트에서 가장 중요한 생각은 이것입니다.

```text
게임 시간 기준이 아니라 음악 시간 기준으로 움직이고 판정한다.
```

그래서 BPM이 바뀌어도 적 스폰, 이동, 도착, 입력 판정이 노래 박자에 맞춰 같이 움직입니다.

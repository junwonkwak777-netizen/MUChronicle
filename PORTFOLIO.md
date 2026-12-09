# MUChronicle | Unity 클라이언트 개발 포트폴리오

> 타이밍 입력을 결합한 3인 파티 턴제 전투 프로토타입
>
> 전투 규칙, 입력 처리, 런타임 진행, 화면 표현을 분리하고 방어 성공을 약점 노출과 합동기로 연결한 Unity 프로젝트입니다.

## 1. 프로젝트 소개

MUChronicle은 흑기사·흑마법사·요정으로 구성된 파티가 보스와 전투하는 프로토타입입니다. 플레이어는 캐릭터의 행동 순서를 선택하고, 보스 공격에 맞춰 가드·회피·패링을 수행합니다. 방어 결과는 피해 감소에 그치지 않고 약점 노출, 브레이크, 카오스 게이지, 합동기로 이어집니다.

이 문서는 `Assets/MUPrototype/Scripts/Battle`의 구현을 중심으로 작성했습니다. 단일 전투용 `BattleSession` 계열과 파티 전투용 `PartyBattleController` 계열이 함께 존재하며, 핵심 소개 대상은 파티 전투입니다. 외부 아트 에셋과 샘플 스크립트는 직접 개발한 기능의 근거에 포함하지 않았습니다.

| 항목 | 내용 |
| --- | --- |
| 프로젝트 | MUChronicle / MUPrototype |
| 형태 | 3인 파티 기반 턴제 전투 프로토타입 |
| 엔진 | Unity 6000.3.10f1 |
| 언어 | C# |
| 주요 기술 | Assembly Definition, ScriptableObject, Unity Input System, uGUI, TextMeshPro, DOTween, NUnit / Unity Test Framework |
| 렌더링 패키지 | Universal RP 17.3.0 — 프로젝트 패키지 기준 |
| 입력 | 마우스 클릭 및 터치 |
| 대표 씬 | [BattlePrototype.unity](Assets/MUPrototype/Scenes/BattlePrototype.unity) |
| 코드 범위 | 전투 스크립트 76개: Core 27개, Runtime 14개, Input 1개, Presentation 34개 |

<!-- 제출 전 실제 정보로 채우세요. 코드만으로 개발 기간, 인원, 개인 기여율은 확인할 수 없습니다. -->
- 개발 기간: [입력 필요]
- 개발 인원 및 담당 범위: [입력 필요]
- 저장소 / 플레이 영상 / 실행 빌드: [링크 입력 필요]

## 2. 핵심 개발 역량

| 역량 | 구현 근거 |
| --- | --- |
| 테스트 가능한 전투 규칙 설계 | Unity 엔진 참조를 차단한 Core 어셈블리, 피해·타이밍·브레이크 판정 분리 |
| 상태 기반 게임 진행 | 행동 선택, 준비, 타이밍 입력, 타격, 결과, 회복을 명시적인 전투 상태로 관리 |
| 입력 안정성 | 활성 소유자에게만 입력 전달, 입력 가능 상태 확인, 최초 입력 잠금, 결과 중복 적용 방지 |
| 데이터 기반 밸런싱 | 스킬·캐릭터·공격 패턴·연출 대기를 ScriptableObject로 설정 |
| 전투 피드백 구현 | 약점 표시, 피해 숫자, HP 보간, 카메라 연출, 순차 알림 |
| 검증 및 분석 기반 마련 | EditMode·PlayMode 테스트와 전투 요약 로그 구현 |

## 3. 전투 아키텍처

코드를 네 개의 어셈블리로 구분했습니다. Core는 게임 규칙을 담당하고, Runtime은 Unity 생명주기와 전투 진행을 연결합니다. Input은 공통 입력을 전달하며 Presentation은 상태와 이벤트를 화면으로 표현합니다.

```mermaid
flowchart LR
    P[Presentation] -->|어셈블리 참조| R[Runtime]
    P -->|어셈블리 참조| C[Core]
    R -->|어셈블리 참조| C
    R -->|어셈블리 참조| I[Input]
```

| 계층 | 주요 클래스 | 책임 |
| --- | --- | --- |
| Core | `BattleSession`, `BattleUnitRuntime`, `EnemyReactionResolver`, `TeamSkillExecutor` | 전투 데이터, 피해 및 방어 결과, 합동기 실행 규칙 |
| Runtime | `PartyBattleController`, `TraumaCombatState`, `CombatPacingProfile` | 상태 전환, 라운드 진행, 입력 연결, 데이터 설정 |
| Input | `ReactionInputController` | 클릭·터치 입력의 단일 진입점과 소유권 관리 |
| Presentation | `BattleHUDView`, `PartyBattlePresentation`, `CombatNumberView` | HUD, 캐릭터·카메라 연출, 전투 결과 시각화 |

Core의 asmdef에는 `noEngineReferences: true`가 설정되어 있습니다. 전투 규칙이 `MonoBehaviour`나 씬 오브젝트 없이 동작하도록 구성해 규칙 단위 검증이 가능한 경계를 만들었습니다. Runtime에서 발생시키는 `PhaseChanged`, `DamageApplied`, `WeakPointExposed` 등의 이벤트는 HUD와 연출의 연결 지점으로 사용합니다.

관련 코드: [Core 어셈블리](Assets/MUPrototype/Scripts/Battle/Core/MUPrototype.Battle.Core.asmdef), [파티 전투 규칙](Assets/MUPrototype/Scripts/Battle/Core/PartyBattleCore.cs), [파티 전투 컨트롤러](Assets/MUPrototype/Scripts/Battle/Runtime/PartyBattleController.cs)

## 4. 주요 구현 사례

### 4.1. 자유로운 행동 순서를 지원하는 파티 전투

**설계 과제**

캐릭터 선택 순서는 플레이어에게 맡기되, 같은 캐릭터가 한 라운드에 반복 행동하거나 파티 행동이 남은 상태에서 보스 턴으로 넘어가지 않도록 해야 합니다.

**구현**

- `HashSet<string> actedThisRound`에 행동을 마친 캐릭터 ID를 기록합니다.
- `CanCharacterAct()`에서 현재 단계, 생존 여부, 행동 완료 여부를 함께 검사합니다.
- 생존한 캐릭터 중 아직 행동하지 않은 수를 `RemainingPlayerActions`로 계산합니다.
- 파티 행동이 모두 끝나면 보스 턴으로 전환하고, 다음 플레이어 라운드에서 행동 기록을 초기화합니다.
- 새 라운드 시작 시 캐릭터별 스킬 쿨다운을 갱신합니다.
- 적의 대상 선택에는 `ITargetRandom`을 주입하고, 런타임에서는 시드 기반 난수를 사용합니다.

**구조적 효과**

선택 순서와 행동 횟수 제한을 분리했습니다. 대상 선택의 난수도 대체할 수 있어 고정된 대상 조건으로 규칙을 테스트할 수 있습니다.

관련 코드: [PartyBattleController.cs](Assets/MUPrototype/Scripts/Battle/Runtime/PartyBattleController.cs), [PartyBattleCore.cs](Assets/MUPrototype/Scripts/Battle/Core/PartyBattleCore.cs)

### 4.2. 방어 선택과 타이밍 입력의 분리

**설계 과제**

가드·회피·패링 버튼을 누른 동작이 타이밍 입력으로도 처리되거나, 연속 입력으로 결과가 바뀌는 상황을 제어해야 합니다.

**구현**

전투 단계를 아래처럼 구분하고 각 단계에서 허용하는 입력을 제한합니다.

```text
보스 공격 예고 → 방어 선택 → 선택 확정 → 공격 준비
→ 타이밍 입력 → 타격 적용 → 결과 표시 → 회복
```

`ReactionInputController`는 마우스와 터치를 하나의 `InputAction`으로 받습니다. `Bind(owner, handler)`로 현재 입력 수신자를 설정하고, 해당 소유자만 `Unbind(owner)`로 해제할 수 있습니다. 전투 단계 전환 시 기존 연결을 해제한 뒤 필요한 입력만 다시 연결합니다.

플레이어의 실제 포인터 입력 경로에서는 프레임과 `Time.unscaledTimeAsDouble`을 이용한 잠금 시간을 확인합니다. 첫 입력이 기록되면 추가 입력을 차단하고, `impactApplied`와 `chaosGranted`를 통해 피해와 보상이 중복 적용되지 않도록 처리합니다.

**판정 구조**

Core에는 타격 시점에 대한 상대 시간으로 판정하는 로직과 게이지 좌표 변환이 있습니다. 현재 파티 런타임은 `ReactionTimingConfig`의 정규화된 게이지 위치로 등급을 판정하고, 그 등급을 공격 패턴의 시간 값으로 변환해 결과 계산기에 전달합니다. 따라서 두 경로의 시간 표현을 구분해 설명할 수 있습니다.

관련 코드: [ReactionInputController.cs](Assets/MUPrototype/Scripts/Battle/Input/ReactionInputController.cs), [ReactionGaugeMapping.cs](Assets/MUPrototype/Scripts/Battle/Core/ReactionGaugeMapping.cs), [ReactionTimingConfig.cs](Assets/MUPrototype/Scripts/Battle/Runtime/ReactionTimingConfig.cs)

### 4.3. 방어 성공을 공격 기회로 연결하는 시스템

**설계 과제**

보스 턴에도 플레이어가 선택하고 개입할 수 있도록 방어 결과를 다음 공격의 보상과 연결합니다.

**구현**

| 시스템 | 동작 |
| --- | --- |
| 약점 노출 | 가드·회피·패링에 대응하는 팔·측면·코어 약점을 관리 |
| 약점 수명 | 남은 턴, 선택 여부, 생성 순서, 중첩 수, 소비·만료 상태를 보관 |
| 동일 약점 재노출 | 기존 약점의 남은 턴을 갱신하고 최대 중첩 수 안에서 누적 |
| 개수 제한 | 최대 개수 초과 시 가장 오래된 약점 만료 또는 신규 약점 거부 정책 적용 |
| 약점 공격 | 선택한 약점 또는 사용 가능한 약점을 적용해 피해를 1.25배로 계산하고 소비 |
| 브레이크 | 브레이크 수치와 경직 상태를 관리하고 완료 시 게이지 복구 |
| 카오스 합동기 | 게이지와 전투 단계 등 실행 조건 확인 후 자원 소비, 타격, 회복 처리 |

`TeamSkillExecutor`는 실행 중 여부와 타격 적용 여부를 따로 저장합니다. `ApplyImpact()`는 실행 중인 합동기의 첫 호출만 허용해 동일 합동기의 중복 타격을 막습니다.

현재 파티 전투의 카오스 획득량은 `GrantChaosOnce()`의 공격 패턴별 규칙이 적용됩니다. 보상 테이블 클래스가 존재한다는 이유만으로 모든 보상 규칙이 데이터화되어 있다고 설명하지는 않습니다.

관련 코드: [ActiveWeakPointExposure.cs](Assets/MUPrototype/Scripts/Battle/Runtime/ActiveWeakPointExposure.cs), [TeamSkillExecutor 구현](Assets/MUPrototype/Scripts/Battle/Core/PartyBattleCore.cs), [약점·카오스 처리](Assets/MUPrototype/Scripts/Battle/Runtime/PartyBattleController.cs)

### 4.4. 침식과 공명으로 변화하는 보스 전투

**설계 과제**

전투 중 축적되는 위험과 이를 극복하는 과정을 실제 판정과 스킬 변화에 반영합니다.

**구현**

`TraumaCombatState`는 침식 수치, 봉인의 공포·공명의 봉인 단계, 보호 선택, 일회성 판정 보너스를 관리합니다.

- 침식 60 이상에서는 타이밍 페널티 조건이 활성화됩니다.
- 침식 100에서는 카오스 합동기를 잠그고 침식 상태를 활성화합니다.
- 보호 선택과 특정 패링 성공, 또는 붕괴 대응 3회 성공으로 공명 상태에 진입할 수 있습니다.
- 공명 전환 시 일회성 판정 보너스를 제공하고 소비 여부를 기록합니다.
- `CollapseReenactmentRules`는 흑기사의 가드, 요정의 회피, 흑마법사의 패링 순서를 정의합니다.
- 붕괴 대응은 단계별 피해를 10%씩 증가시키며, 실패 후 침식 피해가 강화되는 규칙과 연결됩니다.

상태 데이터와 붕괴 순서 규칙을 별도 클래스로 분리해 단계 전환과 수치 규칙을 직접 확인할 수 있도록 구성했습니다.

관련 코드: [TraumaCombatState.cs](Assets/MUPrototype/Scripts/Battle/Runtime/TraumaCombatState.cs), [CollapseReenactmentRules.cs](Assets/MUPrototype/Scripts/Battle/Runtime/CollapseReenactmentRules.cs)

### 4.5. 데이터 설정과 전투 연출 속도의 분리

스킬과 캐릭터 정의를 ScriptableObject로 작성하고 `ToData()`를 통해 Core에서 사용하는 데이터로 변환합니다. 스킬 정의에는 피해량, 브레이크 피해, 쿨다운, 대상, 타이밍 구간, 성공 배율과 보너스가 포함됩니다.

연출 대기는 `CombatPacingProfile`로 관리합니다. Fast·Normal·Presentation 기본값을 제공하고 스킬 배너, 게이지 준비, 입력 후 정지, 결과 표시, 회복 등의 시간을 각각 조절할 수 있습니다.

동시에 발생한 브레이크·약점·카오스 알림은 `CombatPresentationQueue`에 순서대로 넣습니다. 각 알림은 최소 표시 시간을 가지며, 재시작 시 대기열과 현재 항목을 함께 초기화합니다.

이 구조는 규칙 데이터와 연출 대기 시간을 별도로 조정할 수 있게 합니다. 다만 현재 일부 진행 구간에는 컨트롤러의 고정값과 `Mathf.Max` 제한도 함께 적용됩니다.

관련 코드: [SkillDefinition.cs](Assets/MUPrototype/Scripts/Battle/Runtime/SkillDefinition.cs), [CombatPacingProfile.cs](Assets/MUPrototype/Scripts/Battle/Runtime/CombatPacingProfile.cs), [CombatPresentationQueue.cs](Assets/MUPrototype/Scripts/Battle/Runtime/CombatPresentationQueue.cs)

### 4.6. 전투 UI와 반복 사용을 고려한 생명주기 관리

- `CombatNumberView`는 피해 숫자를 큐에 보관해 재사용하고 동시 표시 수를 8개로 제한합니다. 대상의 월드 위치를 Canvas 좌표로 변환해 표시합니다.
- `ReactionPointOverlayView`는 약점 마커와 목록 카드를 각각 풀링하고 반환 시 클릭 이벤트와 표시 상태를 정리합니다.
- 캐릭터 HP 표시와 카메라 이동에는 DOTween을 사용합니다.
- `SafeAreaFitter`는 `Screen.safeArea` 변경에 맞춰 UI 앵커를 갱신합니다.
- 전투 재시작 시 입력 연결, 전투 객체, 게이지, 행동 기록, 약점, 판정 기록, 알림 큐를 초기화합니다.
- 프레젠터와 텔레메트리에는 이벤트 구독 해제 처리를 두어 객체 수명과 연결 상태를 관리합니다.

오브젝트 재사용은 코드에서 확인할 수 있는 구현이며, GC 할당량이나 프레임 시간의 개선 수치는 별도 측정이 필요합니다.

관련 코드: [CombatNumberView.cs](Assets/MUPrototype/Scripts/Battle/Presentation/CombatNumberView.cs), [ReactionPointOverlayView.cs](Assets/MUPrototype/Scripts/Battle/Presentation/ReactionPointOverlayView.cs), [SafeAreaFitter.cs](Assets/MUPrototype/Scripts/Battle/Presentation/SafeAreaFitter.cs)

## 5. 테스트와 플레이테스트 지원

전투 기능에 대응하는 EditMode 테스트 4개 파일과 PlayMode 테스트 4개 파일이 있습니다. 아래 항목은 테스트 코드가 검증하도록 작성된 내용이며, 이 문서 작성 과정에서 Unity Test Runner를 실행한 결과는 아닙니다.

| 검증 영역 | 테스트 시나리오 예시 | 근거 |
| --- | --- | --- |
| 기본 규칙 | HP 범위, 타이밍 경계, 피해 단일 적용, 승패 전환 | [BattleCoreTests.cs](Assets/MUPrototype/Tests/EditMode/BattleCoreTests.cs) |
| 파티 규칙 | 생존 목록, 회복 대상 유효성, 합동기 실행 | [PartyBattleCoreTests.cs](Assets/MUPrototype/Tests/EditMode/PartyBattleCoreTests.cs) |
| 판정 표시 | 성공·Perfect 구간, 빠름·늦음·무입력 결과 | [ReactionReadabilityTests.cs](Assets/MUPrototype/Tests/EditMode/ReactionReadabilityTests.cs) |
| 연출 대기 | 프로필별 대기값, 알림 순서, 큐 초기화 | [CombatPacingTests.cs](Assets/MUPrototype/Tests/EditMode/CombatPacingTests.cs) |
| 입력 연결 | 현재 소유자에게만 전달, 이전 핸들러 제거 | [ReactionInputPlayModeTests.cs](Assets/MUPrototype/Tests/PlayMode/ReactionInputPlayModeTests.cs) |
| 단일 전투 흐름 | 선택과 타이밍 분리, 피해 중복 방지 | [BattleFlowPlayModeTests.cs](Assets/MUPrototype/Tests/PlayMode/BattleFlowPlayModeTests.cs) |
| 파티 통합 | 자유 행동 순서, 재시작, 약점, 붕괴 대응, 합동기 | [PartyBattlePlayModeTests.cs](Assets/MUPrototype/Tests/PlayMode/PartyBattlePlayModeTests.cs) |
| 게이지 표시 | 표시 단계, 입력 마커, 재시작 후 초기화 | [ReactionReadabilityPlayModeTests.cs](Assets/MUPrototype/Tests/PlayMode/ReactionReadabilityPlayModeTests.cs) |

`BattlePlaytestTelemetry`는 승리·패배 시 전투 시간, 스킬 사용 횟수, 방어별 시도·성공 횟수, Perfect·실패 수, 약점 노출, 카오스 획득량, 파티 잔여 HP를 로그로 출력합니다. 전투 수치와 입력 난이도를 검토할 자료를 남기는 기반입니다.

관련 코드: [BattlePlaytestTelemetry.cs](Assets/MUPrototype/Scripts/Battle/Presentation/BattlePlaytestTelemetry.cs)

## 6. 현재 한계와 개선 방향

| 현재 코드에서 확인되는 부분 | 후속 개선 방향 |
| --- | --- |
| `PartyBattleController`가 라운드·판정·약점·침식·보상을 함께 조정 | 기능별 서비스와 상태 처리 객체로 분리해 변경 범위 축소 |
| 단일 전투와 파티 전투의 판정 경로 및 브레이크 흐름이 다름 | 공통 규칙과 모드별 차이를 명시하고 회귀 테스트 정리 |
| 파티 방어 입력을 등급으로 판정한 뒤 대표 시간으로 변환 | 실제 입력 시각, 화면 게이지, 최종 판정의 기준을 통일 |
| ScriptableObject와 컨트롤러 내부의 패턴·보상 상수가 공존 | 실제 사용 경로를 정리하고 데이터 정의를 단일화 |
| 피해 숫자 풀링과 코루틴 애니메이션이 함께 사용됨 | 조기 반환·재사용 시 이전 애니메이션 취소와 소유권 검증 강화 |
| 테스트 코드와 로그 수집기는 있으나 최신 실행 결과·성능 수치 미첨부 | Test Runner 결과와 Profiler 측정 자료를 포트폴리오에 추가 |

자동 전투 관련 필드와 UI 코드가 존재하지만 현재 `IsAutoBattle`은 `false`를 반환하므로, 자동 전투를 완성 기능으로 소개하지 않습니다.

## 7. 시연 구성

아래 순서로 플레이 영상을 구성하면 기능과 설계 의도를 함께 전달할 수 있습니다.

1. **파티 행동 선택** — 서로 다른 순서로 캐릭터를 선택하고 라운드당 한 번씩 행동하는 모습.
2. **타이밍 방어** — 가드·회피·패링의 성공 및 실패 피드백 비교.
3. **보상 연결** — 방어 성공으로 노출된 약점을 다음 공격에 활용하는 모습.
4. **브레이크와 합동기** — 브레이크 상태, 카오스 준비 알림, 합동기 실행.
5. **전투 변화** — 침식에 따른 제약과 붕괴 대응 이후 공명 전환.
6. **종료와 재시작** — 승패 결과 및 초기 상태로 복구되는 모습.

<!-- 실제 촬영 후 이 위치에 영상 링크와 대표 스크린샷을 삽입하세요. -->

## 8. 프로젝트 소개 문구

> Unity와 C#으로 타이밍 입력을 결합한 3인 파티 전투 프로토타입을 구현했습니다. 전투 코드를 Core·Runtime·Input·Presentation 어셈블리로 나누고, Unity에 의존하지 않는 규칙 계층을 구성했습니다. 자유로운 파티 행동 순서, 상태별 입력 제어, 약점·브레이크·카오스 합동기, 침식에서 공명으로 이어지는 전투 변화를 구현했으며, EditMode·PlayMode 테스트와 전투 요약 로그를 마련했습니다.

---

작성 근거: 저장소의 전투 스크립트, 테스트 코드, Unity 버전 및 패키지 설정. 개발 기간·개인 기여도·테스트 통과 여부·실행 성능은 확인된 자료를 추가한 뒤 기재합니다.

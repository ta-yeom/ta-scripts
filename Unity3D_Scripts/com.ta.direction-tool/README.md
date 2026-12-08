# Direction Tool (Unity Editor UPM Package)

**Animation · VFX · Sound** 연출 타이밍을 게임 플레이 없이 독립된 프리뷰 씬에서 즉시 편집·검증할 수 있는 **무종속성(Zero-Dependency) Unity Editor 툴 패키지**입니다.

---

## 제작 배경 및 해결한 문제
- 캐릭터 공격/스킬의 **애니메이션 프레임 · VFX 발생 시점 · 사운드 · 히트/피격 영역**을 맞추기 위해 매번 게임을 실행해야 하는 반복 비용을 제거하기 위해 제작했습니다.
- 원본 씬이나 프리팹을 오염시키지 않도록 `PreviewRenderUtility` 기반 격리 프리뷰 씬에서 **시각 컴포넌트만 복제**해 안전하게 시뮬레이션합니다.

## 주요 기능
- **UI Toolkit 기반 에디터 UI (`UXML` + `USS` + `CreateGUI`)**
  - 레이아웃(UXML), 스타일(USS), 바인딩 로직(C#)을 완전 분리하고 `DirectionCueDrawer` 역시 네이티브 `CreatePropertyGUI`로 구현했습니다.
- **독립 프리뷰 씬 & 결정론적 프레임 스크럽**
  - 게임플레이 `MonoBehaviour`를 제외하고 시각/콜라이더/파티클 컴포넌트만 복제해 `Awake` 부작용 없이 프레임 단위로 앞뒤 스크럽합니다.
  - 부착 위치(`Follow` 추종 / 월드 고정), 위치·회전·스케일 오프셋, 유지 시간(`Lifetime`)을 실시간 시뮬레이션합니다.
- **프리뷰 구도 및 화면 비율 제어**
  - `16:9 (FHD)`, `Free`, `18:9`, `19.5:9`, `4:3`, `1:1` 화면 비율 프리셋 + `1920×1080` 대비 실시간 표시 비율(%) 배지
  - 구도 변환 잠금(줌/회전 고정) 버튼, 공격/피격 영역 시각화(`Handles`)
- **프리팹 단위 통합 프로필 & JSON 교환**
  - 캐릭터 프리팹 1개당 모든 모션의 연출 큐를 통합 `ScriptableObject`로 관리하며, GUID + Local FileID 기반 JSON Export/Import를 지원합니다.
- **1클릭 프로시저럴 데모 샘플 내장**
  - 외부 에셋 없이 Unity 기본 도형·애니메이션·파티클로 데모 캐릭터와 프로필을 즉시 생성해 바로 체험할 수 있습니다.

---

## 설치 방법 (Unity Package Manager)
1. Unity 상단 메뉴 **Window > Package Manager** 열기
2. 좌측 상단 **`+` > Add package from disk...** (또는 **Add package from git URL...**) 선택
3. 이 패키지의 `package.json` 선택

> 지원 버전: Unity 2022.3 LTS / Unity 6 (외부 패키지 종속성 없음)

## 빠른 시작 (30초 체험)
1. 상단 메뉴 **Tools > TA > Direction Tool** 실행
2. 하단 **고급 설정 / 저장된 연출 열기** Foldout 펼치기
3. **`데모 샘플 열기`** 버튼 클릭 → `Assets/DirectionTool_Demo/`에 데모 캐릭터·애니메이션·파티클 VFX·프로필이 자동 생성되고 즉시 프리뷰가 열립니다.

---

## 패키지 구조
```text
com.ta.direction-tool/
├── package.json
├── README.md
├── LICENSE.md
├── Editor/
│   ├── TA.DirectionTool.Editor.asmdef
│   ├── DirectionToolWindow.uxml          # 선언형 UI 레이아웃
│   ├── DirectionToolWindow.uss           # Unity 표준 규격 스타일시트
│   ├── DirectionToolWindow.cs            # CreateGUI 바인딩 및 상태 제어
│   ├── DirectionCueDrawer.cs             # 네이티브 UI Toolkit PropertyDrawer
│   ├── DirectionPreview.cs               # 격리 PreviewScene & 파티클 시뮬레이터
│   ├── DirectionProfile.cs               # 멀티 모션 연출 데이터 ScriptableObject
│   ├── DirectionJson.cs                  # GUID+FileID 기반 JSON 직렬화
│   ├── DirectionCharacterCatalog.cs      # 범용 Animator 프리팹/클립 탐색
│   ├── DirectionGeometry.cs              # 범용 Hit/Hurt 콜라이더 영역 탐색
│   ├── DirectionAudio.cs                 # 에디터 오디오 프리뷰 브릿지
│   └── DirectionSampleGenerator.cs       # 무종속성 프로시저럴 데모 샘플 생성기
└── Tests/
    └── Editor/
        ├── TA.DirectionTool.Editor.Tests.asmdef
        └── DirectionToolTests.cs         # EditMode 단위 테스트
```

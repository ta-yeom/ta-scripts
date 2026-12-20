# Changelog

이 프로젝트의 모든 주요 변경 사항은 [Keep a Changelog](https://keepachangelog.com/ko/1.1.0/) 형식을 따라 기록합니다.

## [v1.3.0] - 2026-12-20

### Added & Changed
* **통합 Unity Editor GUI 툴박스 추가 (`RiggingSafeFBXWindow.cs`, 단일 메뉴 `Tools > FBX RigGuard`)**
  * 분산되어 있던 긴 서브메뉴 3개를 단일 메뉴(`Tools > FBX RigGuard`)로 통합하고 Unity 다크/라이트 테마에 자동 연동되는 컴팩트 GUI 툴박스 구현.
  * **신호등 상태 표시등**: 빨간불(`꺼짐 · OFF`) / 초록불(`켜짐 · 1회 대기` 또는 `계속 켜기`)로 현재 상태를 직관적으로 표시.
  * **계속 켜기 (iOS 스타일 슬라이드 스위치)**, **1회만 복구 후 OFF**, **선택 FBX 복구**, **프로파일 열기/생성** 버튼 및 각 기능별 쉬운 한글 설명 배치.
  * 1회 복구 완료 시 이벤트 연동(`OnStateChanged`)으로 툴박스 신호등이 실시간으로 빨간불(`OFF`)로 전환되며 하단 상태줄에 최근 실행 요약(`ms`) 표시.
* **문서 업데이트**: `docs/fbxrigguard_gui.png` 툴박스 미리보기 이미지 추가 및 `README.md` 갱신.

## [v1.2.0] - 2026-12-20

### Added & Changed
* **기본 상시 OFF + 1회 자동 복구 예약(Auto-OFF) 추가 (`RiggingSafeFBXPostprocessor.cs`)**
  * 평상시(배경·프롭·일반 작업)에는 기본 `OFF` 상태로 대기해 에디터 부하(0ms)와 불필요한 개입을 원천 차단.
  * `Tools/Rigging-Safe FBX/Arm 1-Shot Auto Sync (기본 OFF)` 예약 후 탐색기에서 FBX를 덮어쓰면 1회 복구 완료 즉시 자동으로 `OFF` 전환 및 콘솔 안내 출력 (프로젝트별 `EditorPrefs` 저장으로 Unity 재실행 시에도 예약 유지).
  * `OFF` 상태에서 이미 덮어쓴 FBX를 바로 복구할 수 있는 `Tools/Rigging-Safe FBX/Sync Selected FBX Now` 메뉴 추가.
* **2단계 GUID 고속 프리팹 탐색 (`FindDependentPrefabsFast`)**
  * 전체 프리팹에 재귀 `GetDependencies`를 돌리던 병목을 제거하고, 텍스트 YAML 프리팹에서 대상 FBX GUID(1차 베이스 프리팹)와 베이스 GUID(2차 Prefab Variant)를 고속 탐색하도록 최적화 (바이너리 프리팹 자동 폴백 포함).

## [v1.1.0] - 2026-12-20

### Changed
* **무설정(Zero-Config) 자동 동작 기본 지원 (`RiggingSafeFBXPostprocessor.cs`)**
  * `FBXImportProfile.asset`을 미리 생성하지 않아도 스크립트 복사만으로 즉시 작동하도록 개선.
  * 프로파일이 없을 때는 기존 프로젝트의 `ModelImporter` 설정(`weldVertices`, `isReadable`, `meshCompression` 등)을 일절 건드리지 않고, 탐색기에서 덮어쓴 FBX에 연결된 프리팹의 `SMR.bones`·`rootBone`·`localBounds`·`Avatar`만 안전하게 자동 동기화.
  * `FBXImportProfile.asset`은 폴더 필터링 또는 프로젝트 단위 임포트 규칙 통일이 필요할 때만 사용하는 선택 기능으로 전환.
* **베이스 프리팹 우선 동기화 정렬 (`GetPrefabVariantDepth`)**
  * 베이스 프리팹을 Prefab Variant보다 항상 먼저 갱신해, 베리언트 파일(Magica Cloth 2 등 포함)에 불필요한 `m_Bones` 오버라이드가 생기지 않도록 보장.

## [v1.0.0] - 2026-12-19

### Added
* **임포트 규칙 프로파일 (`FBXImportProfile.cs`)**
  * 코드 수정 없이 Inspector에서 파이프라인 활성화(`enableAutoSync`), 대상 폴더 필터(`targetFolderPaths`), 메시 압축(`Off`), `weldVertices`(`false`), `isReadable`(`true`), 카메라/라이트 임포트 제외, `Avatar` 동기화 및 토폴로지 경고 옵션을 제어하는 `ScriptableObject` 추가.
  * 상단 메뉴 `Tools/Rigging-Safe FBX/Select or Create Import Profile` 바로가기 추가.
* **3단계 리깅 보호 파이프라인 (`RiggingSafeFBXPostprocessor.cs`)**
  * `OnPreprocessModel`: 프로파일 기준 `ModelImporter` 설정 정규화 및 리임포트 전 메시 버텍스 수·본 목록 스냅샷 캐싱.
  * `OnPostprocessAllAssets`: 해당 FBX `Mesh`를 참조하는 프로젝트 내 `.prefab` 자동 탐색, `PrefabUtility.LoadPrefabContents` 기반 안전 로드, `SMR.bones`·`rootBone`·`localBounds` 자동 재매핑.
  * 신규 본 추가 시 FBX 계층을 기준으로 프리팹 내 동일 부모 아래 `Transform` 자동 생성 및 로컬 트랜스폼 복제.
  * `Animator.avatar`가 대상 FBX의 아바타를 참조 중인 경우 갱신된 `Avatar` 서브에셋으로 자동 동기화 (머티리얼, Magica Cloth, 콜라이더, 커스텀 컴포넌트 오버라이드 보존).
  * 누락/이름 변경/삭제된 본, 매핑 실패 본, 메시 버텍스 수(토폴로지) 변경 감지 시 Unity 콘솔 `[RiggingSafeFBX]` Diff 경고 리포트 출력.
* **문서화**
  * GitHub 포트폴리오용 `README.md` 및 실무 설계 배경 정리 문서 `docs/DESIGN_DECISIONS.md` 작성.

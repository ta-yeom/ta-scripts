# Changelog

이 프로젝트의 모든 주요 변경 사항은 [Keep a Changelog](https://keepachangelog.com/ko/1.1.0/) 형식을 따라 기록합니다.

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

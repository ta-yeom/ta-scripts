# Unity-FBX-RiggingSafe-Postprocessor

![Version](https://img.shields.io/badge/Version-v1.3.0-2c5d87?style=flat-square)
![Unity](https://img.shields.io/badge/Unity-Editor%20Tool-1e2127?style=flat-square&logo=unity)
![Author](https://img.shields.io/badge/Author-Manho%20Yeom-0f766e?style=flat-square)
![Updated](https://img.shields.io/badge/Updated-2026--12--20-464646?style=flat-square)

**FBX 리임포트 시 `SkinnedMeshRenderer` 본 인덱스 어긋남과 프리팹 리깅 파손을 원천 차단하는 Unity Editor `AssetPostprocessor` 파이프라인입니다.**

---

## Why This Tool? (문제 정의)

3ds Max 등 DCC 툴에서 캐릭터 버텍스 웨이트만 살짝 수정해 기존 FBX에 덮어씌웠는데, Unity에서 머티리얼·Magica Cloth·콜라이더까지 세팅해 둔 프리팹의 메시가 찢어지는 문제가 자주 발생합니다.

원인은 웨이트가 바뀔 때 새 메시의 영향 본 목록과 `Mesh.boneWeights` 본 인덱스가 재정렬되는 반면, 이미 언팩되었거나 오버라이드된 프리팹의 `SkinnedMeshRenderer.bones` 배열은 이전 본 순서를 그대로 들고 있기 때문입니다.

이 툴은 아티스트가 FBX를 덮어씌워 리임포트하는 순간 자동으로 임포트 규칙을 정규화하고, 해당 메시를 참조하는 프로젝트 내 모든 프리팹의 `bones`·`rootBone`·`localBounds`·`Avatar`를 기존 컴포넌트 세팅 손상 없이 즉시 동기화합니다.

---

## Core Pipeline Architecture

```text
[DCC에서 FBX 덮어쓰기 / 리임포트]
               │
               ▼
┌──────────────────────────────────────────────────────────┐
│  1. OnPreprocessModel (임포트 규칙 정규화 & 사전 스냅샷)    │
│     • FBXImportProfile 로드 및 대상 폴더 필터링            │
│     • MeshCompression / WeldVertices / ReadWrite 정규화   │
│     • 리임포트 전 기존 Mesh vertexCount & 본 목록 캐시     │
└──────────────────────────────────────────────────────────┘
               │
               ▼
┌──────────────────────────────────────────────────────────┐
│  2. OnPostprocessAllAssets (연결 프리팹 탐색 & 자동 재매핑) │
│     • 해당 FBX Mesh를 참조하는 프로젝트 내 Prefab 탐색      │
│     • PrefabUtility.LoadPrefabContents로 안전 로드         │
│     • SMR.bones / rootBone / localBounds 순서 재매핑       │
│     • 신규 추가 본은 FBX 계층 기준 동일 부모 아래 자동 생성  │
│     • Animator.avatar 갱신 (머티리얼·Cloth·콜라이더 유지)   │
└──────────────────────────────────────────────────────────┘
               │
               ▼
┌──────────────────────────────────────────────────────────┐
│  3. Diff 검증 & Unity Console 리포트 ([RiggingSafeFBX])   │
│     • 정상 동기화: 갱신 프리팹/SMR/신규 본 요약 로그 출력    │
│     • 위험 변경: 본 이름 변경·삭제 / 매핑 실패 /            │
│       버텍스 수(토폴로지) 변경 시 명확한 경고 리포트 출력    │
└──────────────────────────────────────────────────────────┘
```

---

## Features & Support Matrix

| 시나리오 | 처리 방식 | 상세 동작 |
| :--- | :---: | :--- |
| **순수 버텍스 웨이트 수정** | 자동 방어 | `Mesh.boneWeights` 인덱스 재정렬에 맞춰 프리팹 `SMR.bones`·`rootBone`·`localBounds` 자동 재매핑 |
| **영향 본(Influence Bone) 증감** | 자동 방어 | 웨이트 추가로 새 본이 스키닝 목록에 포함되거나 제외되어도 프리팹 본 배열을 즉시 동기화 |
| **신규 보조본 추가** | 자동 방어 | 프리팹에 없는 신규 본을 FBX 계층의 동일 부모 아래 `Transform`으로 자동 생성해 매핑 |
| **Avatar 갱신** | 자동 방어 | `Animator.avatar`가 해당 FBX의 아바타를 참조 중이면 새 `Avatar` 서브에셋으로 동기화 |
| **기존 프리팹 오버라이드 보존** | 자동 보존 | 머티리얼, Magica Cloth, 콜라이더, Constraint, 커스텀 컴포넌트는 일절 건드리지 않고 유지 |
| **본 이름 변경 또는 삭제** | 경고 리포트 | 억지 덮어쓰기를 방지하고 콘솔에 `[RiggingSafeFBX]` 누락/이름 변경 본 경고 출력 |
| **메시 토폴로지(버텍스 수) 변경** | 경고 리포트 | 리임포트 전후 `vertexCount` 차이를 감지해 Magica Cloth 2 Mesh Cloth 등 재빌드 필요 안내 |

---

## Project Structure

```text
fbxrigguard/
├── Assets/
│   └── Editor/
│       └── RiggingSafePostprocessor/      # 개발·포트폴리오용 경량 버전 (v1.3.0)
│           ├── FBXImportProfile.cs
│           ├── RiggingSafeFBXPostprocessor.cs
│           └── RiggingSafeFBXWindow.cs
├── AssetStore_Package/                    # Unity Asset Store 유료 배포용 패키지 (v2.0.0)
│   ├── Assets/FBXRigGuard/                # Editor .asmdef · EN/한 UI · 무손실 백업/복원 · 영문 PDF 매뉴얼
│   ├── StoreMarketing/                    # 규격 이미지 4종 & 영문/국문 스토어 등록문
│   └── SUBMISSION_CHECKLIST.md            # Publisher Portal 제출 체크리스트
├── docs/
│   ├── DESIGN_DECISIONS.md
│   └── fbxrigguard_gui.png
├── CHANGELOG.md
└── README.md
```

---

## Installation & Usage

### 1. 스크립트 설치
1. 이 저장소의 `Assets/Editor/RiggingSafePostprocessor/` 폴더를 Unity 프로젝트의 `Assets/Editor/` 하위에 복사합니다.
2. Editor 전용 스크립트이므로 별도 런타임 의존성이나 빌드 포함 부담이 없습니다.

### 2. GUI 툴박스 실행 및 사용법 (`Tools > FBX RigGuard`)

<p align="left">
  <img src="docs/fbxrigguard_gui.png" width="260" alt="FBX RigGuard Unity Editor GUI Toolbox" />
</p>

1. Unity 상단 메뉴 **`Tools > FBX RigGuard`**를 클릭하면 Unity 현재 테마(다크/라이트)에 맞춘 컴팩트 툴박스 창이 열립니다.
2. **기본 상태는 상시 `OFF`(빨간불)**이므로, 평소 배경·프롭·일반 작업에는 전혀 개입하지 않습니다(오버헤드 0ms).
3. 필요에 따라 아래 4가지 기능을 버튼 하나로 제어합니다.
   * **계속 켜기 (ON/OFF 슬라이드 스위치):** 켜 두면 탐색기에서 FBX를 덮어쓸 때마다 매번 자동으로 본 배열을 복구합니다.
   * **1회만 복구 후 OFF:** 다음 FBX 덮어쓰기 1회만 자동 복구한 뒤 안전하게 자동으로 꺼지고 콘솔에 완료 메시지를 띄웁니다. (예약 후 Unity를 껐다 켜도 유지됨)
   * **선택 FBX 복구:** `OFF` 상태에서 이미 덮어써 깨진 FBX를 Project 창에서 고른 뒤 눌러 즉시 복구합니다.
   * **프로파일 생성 / 열기 (선택 기능):** 특정 폴더만 제한하거나 임포트 규칙(`weldVertices` 등)을 프로젝트 전체에 통일하고 싶을 때만 Inspector에서 설정합니다.
4. **대형 프로젝트 고속 탐색:** 대상 FBX의 GUID가 적힌 베이스 프리팹과 그 베리언트만 2단계로 빠르게 선별하므로, 프리팹이 많은 프로젝트에서도 빠르게 동작합니다.

---

## Unity Asset Store Commercial Release Package (`v2.0.0`)

유료 Unity Asset Store 배포 시 발생할 수 있는 다중 버전 호환성·프리팹 백업·영문 문서화·저작권 심사 요건을 모두 반영한 제출용 패키지가 [`AssetStore_Package/`](./AssetStore_Package/)에 별도로 구성되어 있습니다.

* **Editor 전용 `.asmdef` 격리 (`TaYeom.FBXRigGuard`):** 런타임 빌드 포함량 0바이트
* **영문 기본 UI + `EN | 한` 실시간 전환** 및 오프라인 영문 매뉴얼([PDF](./AssetStore_Package/Assets/FBXRigGuard/Documentation/FBXRigGuard_Manual_EN.pdf) · [MD](./AssetStore_Package/Assets/FBXRigGuard/Documentation/FBXRigGuard_Manual_EN.md))
* **무손실 사전 백업 & 원클릭 롤백 (`Restore Last Backup`):** `Library/FBXRigGuard/Backups/`에 최근 10세션 자동 보존
* **영구 Diff 캐시 (`Library/FBXRigGuard/Cache/`):** Unity 2022.3+ AssetDatabase v2 및 재시작 환경에서도 토폴로지·본 누락 경고 100% 작동
* **컴파일 실검증:** Unity 2021.3 LTS, 2022.3 LTS, Unity 6 (`-warn:4 -warnaserror`, 0 errors / 0 warnings)
* **제출 가이드 및 마케팅 리소스:** [`SUBMISSION_CHECKLIST.md`](./AssetStore_Package/SUBMISSION_CHECKLIST.md) · [`StoreMarketing/`](./AssetStore_Package/StoreMarketing/)

---

## Design Background

기존 수동 복구 스크립트(`Constraint_Tool`, `RenewPrefab`) 대신 `AssetPostprocessor` 중심의 원천 차단 파이프라인을 선택하게 된 상세한 실무 배경과 설계 판단은 [docs/DESIGN_DECISIONS.md](docs/DESIGN_DECISIONS.md)에서 확인할 수 있습니다.

---

## Version & License

* **Version:** `v1.3.0` (`2026-12-20`) — 변경 이력은 [CHANGELOG.md](CHANGELOG.md) 참조
* **Author:** Manho Yeom (염만호) — Technical Artist | 3D Animation & VFX
* **Portfolio:** [https://ta-yeom.github.io](https://ta-yeom.github.io)
* **License:** MIT License (포트폴리오 및 실무 파이프라인 참고용 공개)

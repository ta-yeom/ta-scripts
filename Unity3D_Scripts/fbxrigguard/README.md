# Unity-FBX-RiggingSafe-Postprocessor

![Version](https://img.shields.io/badge/Version-v1.1.0-2c5d87?style=flat-square)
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
│       └── RiggingSafePostprocessor/
│           ├── FBXImportProfile.cs
│           └── RiggingSafeFBXPostprocessor.cs
├── docs/
│   └── DESIGN_DECISIONS.md
├── CHANGELOG.md
└── README.md
```

---

## Installation & Usage

### 1. 스크립트 설치
1. 이 저장소의 `Assets/Editor/RiggingSafePostprocessor/` 폴더를 Unity 프로젝트의 `Assets/Editor/` 하위에 복사합니다.
2. Editor 전용 스크립트이므로 별도 런타임 의존성이나 빌드 포함 부담이 없습니다.

### 2. 무설정 즉시 사용 (기본 동작)
* 스크립트를 복사하기만 하면 **별도의 `FBXImportProfile.asset`을 만들지 않아도 바로 자동 작동**합니다.
* 프로파일이 없을 때는 기존 프로젝트의 `ModelImporter` 설정(`weldVertices`, `isReadable` 등)을 **일절 건드리지 않고 그대로 유지**하며, 탐색기에서 새 FBX를 기존 FBX에 덮어씌워 리임포트하는 순간 연결된 프리팹(베이스 프리팹 우선, 베리언트 후순위)의 `SMR.bones`·`rootBone`·`localBounds`·`Avatar`만 안전하게 자동 동기화합니다.

### 3. `FBXImportProfile` 생성 및 설정 (선택 기능)
특정 폴더 하위 FBX만 대상으로 제한하거나 `ModelImporter` 규칙(`weldVertices = false` 등)까지 프로젝트 전체에 통일하고 싶을 때만 선택적으로 프로파일을 생성합니다.

1. 아래 두 가지 방법 중 하나로 프로파일 에셋을 생성합니다.
   * **Project 창 우클릭:** `Create > TA Pipeline > Rigging-Safe FBX Import Profile`
   * **상단 메뉴:** `Tools > Rigging-Safe FBX > Select or Create Import Profile`
2. 생성된 `FBXImportProfile.asset`의 Inspector에서 프로젝트 규칙에 맞게 옵션을 조정합니다.
   * `Enable Auto Sync`: 파이프라인 전체 활성화 토글 (기본값 `true`)
   * `Target Folder Paths`: 특정 폴더 하위 FBX만 제어할 때 경로 입력 (예: `Assets/Avatar/fbx`, 비워 두면 전체 적용)
   * `Mesh Compression`: 기본값 `Off`
   * `Weld Vertices`: 기본값 `false` (리임포트 시 버텍스 인덱스 변경 방지)
   * `Is Readable`: 기본값 `true`
   * `Import Cameras` / `Import Lights`: 기본값 `false`
   * `Sync Avatar On Reimport`: 기본값 `true`
   * `Warn On Topology Change`: 기본값 `true`

### 4. 일상 작업 흐름
* 아티스트는 별도의 에디터 창을 열 필요가 없습니다.
* Windows 탐색기에서 수정된 FBX `(b)`를 기존 FBX `(a)`에 같은 파일명으로 그대로 덮어쓰고 Unity로 돌아오면, 리임포트와 동시에 연결된 프리팹들이 자동 동기화되며 콘솔에 `[RiggingSafeFBX]` 결과 리포트가 표시됩니다.

---

## Design Background

기존 수동 복구 스크립트(`Constraint_Tool`, `RenewPrefab`) 대신 `AssetPostprocessor` 중심의 원천 차단 파이프라인을 선택하게 된 상세한 실무 배경과 설계 판단은 [docs/DESIGN_DECISIONS.md](docs/DESIGN_DECISIONS.md)에서 확인할 수 있습니다.

---

## Version & License

* **Version:** `v1.1.0` (`2026-12-20`) — 변경 이력은 [CHANGELOG.md](CHANGELOG.md) 참조
* **Author:** Manho Yeom (염만호) — Technical Artist | 3D Animation & VFX
* **Portfolio:** [https://ta-yeom.github.io](https://ta-yeom.github.io)
* **License:** MIT License (포트폴리오 및 실무 파이프라인 참고용 공개)

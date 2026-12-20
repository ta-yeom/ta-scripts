# Unity Asset Store Submission Checklist — FBX RigGuard v2.0.0

유료(Paid) Unity Asset Store 배포 시 발생할 수 있는 기술·저작권·심사·고객지원 리스크를 사전에 모두 대응한 제출 체크리스트입니다.

---

## 1. 유료 배포 리스크 사전 대응 완료 내역 (v2.0.0 적용됨)

| 잠재적 유료 배포 문제 | v2.0.0 구현 해결책 |
|---|---|
| **심사 반려 / 글로벌 구매자 언어 장벽** | UI 및 콘솔 기본값을 **영문(EN)**으로 설정하고 상단 `EN \| 한` 원클릭 전환 지원. 오프라인 영문 매뉴얼(`FBXRigGuard_Manual_EN.pdf` + `.md`) 동봉. |
| **구매자 프리팹 파손 시 환불·1점 리뷰 리스크** | 프리팹 저장 직전 `Library/FBXRigGuard/Backups/`에 바이트 단위 무손실 자동 백업(최근 10세션 유지) 및 GUI **`Restore Last Backup`** 원클릭 롤백 + 확인 다이얼로그 추가. |
| **Unity 2022.3+ AssetDatabase v2 스냅샷 누락** | `Library/FBXRigGuard/Cache/<guid>.json` 영구 캐시 도입으로 에디터 재시작·Parallel Import 환경에서도 토폴로지 변경·본 삭제 경고 100% 작동. |
| **프로파일 생성 시 기존 Magica Cloth/MeshCloth 파손** | `FBXImportProfile.overrideModelImporterSettings` 기본값을 `false`로 격리해 폴더 필터만 쓰고 싶은 프로젝트의 `weldVertices` 등을 건드리지 않음. |
| **타 에셋·프로젝트 코드와 네임스페이스/빌드 충돌** | 고유 네임스페이스 `TaYeom.FBXRigGuard` + Editor 전용 `FBXRigGuard.Editor.asmdef` 적용 (런타임 빌드 포함량 0바이트). |
| **Perforce 읽기 전용 / `Packages/` 프리팹 크래시** | `Assets/` 외 경로, `IsPartOfImmutablePrefab`, `FileAttributes.ReadOnly` 사전 검사로 안전하게 스킵 후 콘솔 안내. |
| **Unity 다중 버전 컴파일 경고/에러** | **Unity 2021.3.24f1, 2022.3.50f1, Unity 6 (6000.3.17f1)** 3개 버전 모두 `-warn:4 -warnaserror` 기준 **0 errors, 0 warnings** 실검증 완료. |
| **제3자 캐릭터 저작권 심사 반려** | 마케팅 이미지 4종(`KeyImage`, `CardImage`, `SocialMedia`, `Icon`) 전부 100% 오리지널 벡터·UI 그래픽으로 제작 (외부 IP 캐릭터 0건). |

---

## 2. 패키지 폴더 구조 확인 (`AssetStore_Package/`)

```text
AssetStore_Package/
├── Assets/
│   └── FBXRigGuard/                       <-- Unity에 그대로 복사해서 업로드할 폴더
│       ├── Editor/
│       │   ├── FBXRigGuard.Editor.asmdef
│       │   ├── FBXImportProfile.cs
│       │   ├── RiggingSafeBackupManager.cs
│       │   ├── RiggingSafeFBXPostprocessor.cs
│       │   ├── RiggingSafeFBXWindow.cs
│       │   └── RiggingSafeSnapshotCache.cs
│       ├── Documentation/
│       │   ├── FBXRigGuard_Manual_EN.md
│       │   └── FBXRigGuard_Manual_EN.pdf
│       ├── CHANGELOG.md
│       ├── LICENSE.txt
│       └── README.txt
├── StoreMarketing/                        <-- Publisher Portal 미디어 업로드용
│   ├── Icon_160x160.png
│   ├── CardImage_420x280.png
│   ├── KeyImage_1200x630.png
│   ├── SocialMedia_1200x630.png
│   └── STORE_LISTING_COPY_EN_KR.md
└── SUBMISSION_CHECKLIST.md
```

---

## 3. Publisher Portal 업로드 단계별 절차

### Step 1. 퍼블리셔 계정 & 세금/정산 설정 (유료 판매 필수)
1. [Unity Asset Store Publisher Portal](https://publisher.unity.com/) 접속 후 퍼블리셔 프로필 생성 (예: `Manho Yeom` 또는 `TA Yeom`).
2. **Payout Profile**에서 한국 거주 개인/사업자 기준 **W-8BEN 세금 서식** 제출 (미제출 시 미국 원천징수 30% 적용, 한미 조세조약 W-8BEN 제출 시 로열티 세율 경감).
3. 정산 계좌(해외송금 가능 은행 또는 PayPal) 등록.

### Step 2. 클린 Unity 2021.3 LTS 프로젝트에서 업로드 (중요!)
> **TIP:** Unity Asset Store는 **업로드한 Unity 버전 이상**에서만 다운로드가 가능합니다.
> 따라서 반드시 **Unity 2021.3 LTS** 빈 프로젝트에서 업로드해야 2021.3, 2022.3, Unity 6 사용자 모두 구매·설치할 수 있습니다.

1. Unity Hub에서 **Unity 2021.3.x LTS** 새 빈 3D 프로젝트 생성.
2. `AssetStore_Package/Assets/FBXRigGuard` 폴더를 새 프로젝트의 `Assets/` 아래로 복사.
3. Unity 상단 메뉴 **`Tools > FBX RigGuard`** 열어 정상 동작(EN/한 전환, 램프, 토글, 백업 버튼) 및 Console 경고 0건 확인.
4. Package Manager에서 공식 **`Asset Store Publishing Tools`** 설치.
5. Publisher Portal에서 새 Draft 생성 (`STORE_LISTING_COPY_EN_KR.md` 내용 복사·붙여넣기, `StoreMarketing/` 이미지 4종 업로드).
6. Unity 에디터 **`Asset Store Tools > Asset Store Uploader`** 실행 → `Assets/FBXRigGuard` 폴더만 선택 → 검증(Validator) 통과 후 Upload.

### Step 3. 시연 스크린샷 & 30초 데모 영상 촬영 (저작권 주의)
- **절대 금지:** 기존 회사/수업용 제3자 캐릭터(예: Helena 등)가 화면에 등장하면 심사에서 즉시 반려됩니다.
- **안전한 방법:**
  1. Unity 공식 무료 **Starter Assets - ThirdPerson**의 기본 로봇 아바타 또는 Blender/3ds Max에서 직접 만든 간단한 블록맨/로봇 리그 사용.
  2. (1) FBX 본 추가 덮어쓰기 시 기본 Unity에서 메시 깨짐 → (2) `FBX RigGuard` 1-Shot ON → (3) 덮어쓰기 즉시 정상 복구 & 콘솔 요약 → (4) `Restore Last Backup` 원클릭 복원 장면까지 30-45초 영문 UI로 녹화 후 YouTube에 올려 Store Media 링크로 등록.

### Step 4. 최종 제출 전 5초 점검
- [ ] `Assets/FBXRigGuard` 외 불필요한 테스트 씬/임시 FBX/타사 에셋이 포함되지 않았는가?
- [ ] Unity 2021.3 LTS에서 컴파일 에러·경고 0건인가?
- [ ] 패키지 내부 `Documentation/FBXRigGuard_Manual_EN.pdf`가 포함되어 있는가?
- [ ] 지원 이메일(`yoummanho@hanmail.net`)과 포트폴리오 URL(`https://ta-yeom.github.io`)이 정상 동작하는가?
- [ ] 제출 후 심사 소요 기간: 통상 **10-20 영업일** (반려 피드백 시 수정 재제출 가능).

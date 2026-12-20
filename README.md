# TA Scripts & Pipeline Tools

3D 애니메이션·리깅·이펙트 및 AI 이미지 시퀀스 제작 워크플로우를 자동화하기 위해 작성한 Technical Artist용 스크립트 및 확장 도구 모음입니다.

## 구성

### 1. [3DsMAX_Scripts](./3DsMAX_Scripts/)
3ds Max용 MAXScript 도구 모음 (`_YEOMTOOLS` 매크로 및 유틸리티). 상세 기능과 사용 조건은 [3DsMAX_Scripts/README.md](./3DsMAX_Scripts/README.md)를 참고하세요.

- [`_YEOMTOOLS-RemoveKeyFrame.mcr`](./3DsMAX_Scripts/_YEOMTOOLS-RemoveKeyFrame.mcr) — 지정 프레임 기준 키프레임 삭제 스프링매직대응
- [`_YEOMTOOLS-remove_Attributes.mcr`](./3DsMAX_Scripts/_YEOMTOOLS-remove_Attributes.mcr) — 선택 오브젝트의 사용자 정의 속성(`custAttributes`) 일괄 삭제
- [`_YEOMTOOLS-vertexcolor_pallet.mcr`](./3DsMAX_Scripts/_YEOMTOOLS-vertexcolor_pallet.mcr) — Editable Poly 버텍스 컬러(RGB) 및 알파 프리셋 팔레트 UI
- [`FileNameExtensionFix.ms`](./3DsMAX_Scripts/FileNameExtensionFix.ms) — Export 출력 파일 확장자 소문자 자동 변환 콜백 *(3ds Max 2020.1 Update(`MAXX-42278`)부터 기본 패치되어 이전 버전용으로 유지)*

### 2. [AfterEffect_Scripts](./AfterEffect_Scripts/)
Adobe After Effects용 ExtendScript(`.jsx`) 도구. 설치 및 권한 설정 방법은 [Make_SpriteSheet_README.txt](./AfterEffect_Scripts/Make_SpriteSheet_README.txt)를 참고하세요.

- [`Make_SpriteSheet.jsx`](./AfterEffect_Scripts/Make_SpriteSheet.jsx) — 활성 컴포지션 레이어를 1프레임 시퀀스로 자동 정렬하고 행/열/스케일 설정 UI로 고해상도 스프라이트 시트 생성 및 PNG 내보내기
- [`Paste_Clipboard_Layer.jsx`](./AfterEffect_Scripts/Paste_Clipboard_Layer.jsx) — Windows 클립보드 이미지를 PNG로 저장해 현재 컴포지션 최상단 레이어로 즉시 붙여넣기

### 3. [chatgpt_sequence_extension_v1_2_3](./chatgpt_sequence_extension_v1_2_3/)
ChatGPT 웹 기반 시퀀스 이미지 생성 워크플로우용 Chrome 확장 프로그램 (`ChatGPT Sequence Runner v1.2.3`, Manifest V3). 자세한 변경 사항은 [README.txt](./chatgpt_sequence_extension_v1_2_3/README.txt)를 참고하세요.

- **Bone Priority Mode**: Biped/Bone 가이드가 매칭된 프레임에 `CURRENT + BONE + MASTER`를 업로드해 골반·다리 좌우 식별 및 앞/뒤 가림(occlusion) 구조를 유지하면서 마스터 캐릭터 외형을 적용
- 프롬프트 프리뷰, Spatial Correction, 수동 저장 및 폴더 열기 지원

### 4. [Unity3D_Scripts](./Unity3D_Scripts/)
Unity Editor 자동화, 리깅 파이프라인 보호 및 연출 프리뷰 도구 모음입니다.

- [`fbxrigguard/`](./Unity3D_Scripts/fbxrigguard/) (`v1.3.0` / Asset Store `v2.0.0`) — 단일 GUI 툴박스(`Tools > FBX RigGuard`)·신호등 ON/OFF·1회 자동 복구 후 자동 OFF·2단계 GUID 고속 탐색으로 FBX 덮어쓰기 시 프리팹 리깅 파손을 방지하는 Unity Editor 파이프라인 ([README](./Unity3D_Scripts/fbxrigguard/README.md) · [CHANGELOG](./Unity3D_Scripts/fbxrigguard/CHANGELOG.md) · [설계 결정 문서](./Unity3D_Scripts/fbxrigguard/docs/DESIGN_DECISIONS.md))
  - [`AssetStore_Package/`](./Unity3D_Scripts/fbxrigguard/AssetStore_Package/) (`v2.0.0`) — Unity Asset Store 유료 제출용 패키지 (Editor `.asmdef`, EN/한 전환 UI, `Library/` 무손실 백업·원클릭 복원, 영구 JSON Diff 캐시, 영문 PDF 매뉴얼, 규격 마케팅 이미지 4종, [제출 체크리스트](./Unity3D_Scripts/fbxrigguard/AssetStore_Package/SUBMISSION_CHECKLIST.md))
  - [`RiggingSafeFBXWindow.cs`](./Unity3D_Scripts/fbxrigguard/Assets/Editor/RiggingSafePostprocessor/RiggingSafeFBXWindow.cs) — 신호등 상태 표시·iOS 슬라이드 스위치·짧은 버튼·한글 설명을 담은 Unity 테마 연동 GUI 툴박스 창
  - [`RiggingSafeFBXPostprocessor.cs`](./Unity3D_Scripts/fbxrigguard/Assets/Editor/RiggingSafePostprocessor/RiggingSafeFBXPostprocessor.cs) — 기본 상시 OFF, 1회/상시 자동 복구, 선택 FBX 즉시 복구, 2단계 GUID 고속 탐색 및 부모 프리팹 우선 정렬
  - [`FBXImportProfile.cs`](./Unity3D_Scripts/fbxrigguard/Assets/Editor/RiggingSafePostprocessor/FBXImportProfile.cs) — 선택적 폴더 필터 및 FBX 임포트 규칙 제어용 `ScriptableObject`
- [`com.ta.direction-tool/`](./Unity3D_Scripts/com.ta.direction-tool/) — Animation·VFX·Sound 연출 타이밍과 히트/피격 영역을 독립 프리뷰 씬에서 프레임 단위로 검증하는 UI Toolkit 기반 무종속성 Unity UPM 패키지 ([README](./Unity3D_Scripts/com.ta.direction-tool/README.md))
- [`Constraint_Tool.cs`](./Unity3D_Scripts/Constraint_Tool.cs) — 캐릭터 FBX 트위스트·보조본 계층 정리 및 `LookAt Constraint` 일괄 세팅 에디터 툴
- [`RenewPrefab.cs`](./Unity3D_Scripts/RenewPrefab.cs) — 캐릭터 FBX 교체 시 기존 프리팹의 머티리얼·Magica Cloth·콜라이더·Constraint 세팅을 새 FBX로 자동 이관하는 에디터 툴

### 5. [Shader](./Shader/)
Unity Amplify Shader / ShaderLab 및 3ds Max DirectX HLSL 셰이더 모음입니다.

- [`Shader/Unity3D/`](./Shader/Unity3D/) — 2D 임팩트 프레임(`pp_Impactframe_ASE.shader`), Ocean Water·Ripple, Particle Dissolve 시리즈, 2-Sided Dissolve, Mesh Glitch, Sprite Overlay 등 실무 VFX 셰이더 10종
- [`Shader/3dsmax/ba_outline_vertexalpha.fx`](./Shader/3dsmax/ba_outline_vertexalpha.fx) — Unity Poiyomi 툰 쉐이딩·Vertex Alpha 아웃라인·Fake SSS·RGBA 4채널 염색을 3ds Max 뷰포트에서 미리 확인하는 DirectX HLSL 셰이더

# TA Scripts & Pipeline Tools

3D 애니메이션·리깅·이펙트 및 AI 이미지 시퀀스 제작 워크플로우를 자동화하기 위해 작성한 Technical Artist용 스크립트 및 확장 도구 모음입니다.

## 구성

### 1. [3DsMAX_Scripts](./3DsMAX_Scripts/)
3ds Max용 MAXScript 도구 모음 (`_YEOMTOOLS` 매크로 및 유틸리티). 상세 기능과 사용 조건은 [3DsMAX_Scripts/README.md](./3DsMAX_Scripts/README.md)를 참고하세요.

- [`_YEOMTOOLS-Add_morpher_channel.mcr`](./3DsMAX_Scripts/_YEOMTOOLS-Add_morpher_channel.mcr) — Morpher 채널 스냅샷 추출 및 재구성
- [`_YEOMTOOLS-RemoveKeyFrame.mcr`](./3DsMAX_Scripts/_YEOMTOOLS-RemoveKeyFrame.mcr) — 지정 구간 내 배수 프레임 기준 키프레임 유지/삭제
- [`_YEOMTOOLS-remove_Attributes.mcr`](./3DsMAX_Scripts/_YEOMTOOLS-remove_Attributes.mcr) — 선택 노드의 사용자 정의 속성(`custAttributes`) 일괄 삭제
- [`_YEOMTOOLS-twistbones.mcr`](./3DsMAX_Scripts/_YEOMTOOLS-twistbones.mcr) — Biped 사지용 Twist Bone 체인 자동 생성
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

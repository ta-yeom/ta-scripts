ChatGPT Sequence Runner v1.2.3

핵심 변경
- v1.2.2 기준으로 수정
- Bone이 매칭된 프레임:
  Image 1 = CURRENT
  Image 2 = BONE / BIPED
  Image 3 = MASTER CHARACTER
- Bone이 없는 프레임:
  Image 1 = CURRENT
  Image 2 = MASTER CHARACTER
- Bone은 여전히 선택사항

Bone Priority Mode
- Image 2(BONE)를 골반/하반신 구조의 최우선 기준으로 지정
- 좌우 다리 identity 유지
- 다리 앞/뒤 depth order 유지
- screen-space occlusion order 유지
- 골반 방향, hip/knee/ankle/foot 위치 및 방향 유지
- 현재 작업용 Biped 색 규칙:
  GREEN = anatomical RIGHT LEG
  BLUE = anatomical LEFT LEG
- magenta 배경 및 Biped 색상/재질은 결과에 복사하지 않도록 지시

Appearance
- Bone 모드에서 Image 3(MASTER)는 외형 전용
- 헤어, 얼굴, 체형, 의상 디자인, 색감, 재질, 그림체 기준
- MASTER에 없는 긴 천/리본/망토/수영복 꼬리 추가 금지

기존 유지
- USER PROMPT
- 최종 전달 프롬프트 프리뷰
- optional Bone folder/files
- Spatial Correction
- 수동 저장
- Open Folder
- Log/Preview 접기 펼치기

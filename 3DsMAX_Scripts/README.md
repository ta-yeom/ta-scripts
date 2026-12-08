# 3DsMAX Scripts 기능 안내

3ds Max 작업 파이프라인을 보조하기 위해 제작·정리한 MAXScript 모음입니다.

- 구성 파일: `.mcr` 5개 (UI 카테고리: `_YEOMTOOLS`), `.ms` 1개

## 스크립트 목록

| 파일 | 기능 | 사용 조건·참고 |
| --- | --- | --- |
| [_YEOMTOOLS-Add_morpher_channel.mcr](./_YEOMTOOLS-Add_morpher_channel.mcr) | 기존 Morpher 채널의 변형 결과를 스냅샷 메시로 추출하고, 새 머리 메시에 Morpher 채널로 다시 구성합니다. | Morpher가 적용된 오브젝트를 대상으로 합니다. 아래 상세 설명 참고. |
| [_YEOMTOOLS-RemoveKeyFrame.mcr](./_YEOMTOOLS-RemoveKeyFrame.mcr) | 선택 오브젝트의 하위 애니메이션 컨트롤러를 찾아 프레임 번호의 배수 조건으로 키를 삭제합니다. | 활성 구간/사용자 구간과 Keep/Delete 모드를 지원합니다. |
| [_YEOMTOOLS-remove_Attributes.mcr](./_YEOMTOOLS-remove_Attributes.mcr) | 선택 노드에 대해 `custAttributes`로 조회되는 사용자 정의 속성을 모두 삭제합니다. | 일반 오브젝트 속성 전체나 수정자 전체를 삭제하는 기능은 아닙니다. |
| [_YEOMTOOLS-twistbones.mcr](./_YEOMTOOLS-twistbones.mcr) | 선택된 Biped에 연결된 좌우 위팔·아래팔·허벅지·종아리의 Twist Bone 체인을 생성합니다. | 부위별 개수 기본값 3, 0이면 해당 부위 생성을 생략합니다. |
| [_YEOMTOOLS-vertexcolor_pallet.mcr](./_YEOMTOOLS-vertexcolor_pallet.mcr) | 선택 버텍스의 RGB 채널 또는 알파에 프리셋 값을 입력하고 뷰포트 표시를 전환합니다. | Editable Poly의 버텍스 하위 선택 모드에서 동작합니다. |
| [FileNameExtensionFix.ms](./FileNameExtensionFix.ms) | `#postExport` 콜백을 등록해 Export 완료 직후 출력 파일의 확장자만 소문자로 변경합니다. | **3ds Max 2020.1 Update부터는 불필요**, 이전 버전에서는 여전히 사용 가능 (아래 참고). |

---

## 상세 설명

### Morpher 재구성 (`_YEOMTOOLS-Add_morpher_channel.mcr`)

- 1~99번 채널을 순서대로 처리하며 **처음 데이터가 없는 채널을 만나면 반복을 종료**합니다.
- 각 채널과 100번 채널을 100으로 설정해 메시를 추출하고, 개별 채널은 처리 후 0으로 되돌립니다.
- 마지막으로 100번 채널을 적용한 `new head` 스냅샷에 Morpher를 추가하고 추출한 메시들을 타깃으로 연결합니다.
- 참고: 원본 채널 값을 원상 복구하는 코드가 없으며, 검사식에 `undefiend` 오타가 있으므로 사용 전 주의가 필요합니다.

### 키 간격 정리 (`_YEOMTOOLS-RemoveKeyFrame.mcr`)

선택 오브젝트의 하위 트랙을 재귀적으로 순회하여 키를 정리합니다.

- **Keep (`Y=5`)**: 지정 범위 안에서 0, 5, 10, 15… 프레임의 기존 키만 남깁니다.
- **Delete (`X=2`)**: 지정 범위 안에서 0, 2, 4, 6… 프레임의 기존 키를 삭제합니다.
- 기준은 **시작 프레임으로부터의 간격이 아니라 절대 프레임 번호의 배수**입니다.
- 범위 밖 키는 유지하며, 새 키를 생성하거나 시간을 압축하지 않습니다.
- `with redraw off` 및 `undo` 블록으로 감싸 처리 속도와 실행 취소를 지원합니다.

### 사용자 정의 속성 삭제 (`_YEOMTOOLS-remove_Attributes.mcr`)

- 선택한 노드들에 연결된 `custAttributes`를 역순으로 모두 삭제합니다.
- 일반 오브젝트 속성이나 수정자(Modifier) 스택은 건드리지 않습니다.

### Twist Bone 생성 (`_YEOMTOOLS-twistbones.mcr`)

- 선택한 Biped 부품에서 루트를 수집하고 해당 Biped의 좌우 사지(UpperArm, ForeArm, Thigh, Calf)에 Twist Bone 체인을 생성합니다.
- Rotation List와 Script Controller로 회전을 분산하며, UI에서 부위별 본 개수를 조정할 수 있습니다.
- Skin 등록이나 버텍스 가중치 작업은 별도로 진행해야 합니다.

### 버텍스 컬러 팔레트 (`_YEOMTOOLS-vertexcolor_pallet.mcr`)

- RGB 중 활성화한 채널만 수정하고 나머지 채널은 기존 버텍스 색상을 유지합니다.
- 알파(`A`) 모드를 켜면 RGB 선택이 해제되며 알파용 맵 채널 `-2`를 수정합니다(RGB는 맵 채널 `0` 사용).
- 프리셋 버튼은 `0 ~ 1`로 표시되며 내부적으로는 `0 ~ 255` 범위로 적용됩니다.
- `VC_on` / `VA_on` / `V_OFF` 버튼으로 뷰포트의 버텍스 컬러 / 알파 표시 / 표시 끄기를 전환합니다.
- `baseObject`가 `Editable_Poly`이고 버텍스 하위 선택 모드(`subObjectLevel == 1`)일 때 동작합니다.

### FileNameExtensionFix (`FileNameExtensionFix.ms`)

Export 시 대문자 확장자(예: `.FBX`)로 저장되는 문제를 방지하기 위해 `#postExport` 콜백(`#CB_toLowerExt`)을 등록하여, 출력된 파일의 파일명 본문은 유지한 채 확장자만 소문자(`.fbx` 등)로 변경하는 스크립트입니다.

> **버전별 필요 여부 안내**
> - **3ds Max 2020.1 Update부터는 Export 시 확장자가 소문자로 고정되어 이 스크립트를 사용할 필요가 없습니다.**
>   - Autodesk 공식 릴리즈 노트 ([3ds Max 2020.1 Update Release Notes](https://help.autodesk.com/cloudhelp/2020/ENU/3dsMax-ReleaseNotes/files/2updates/3dsMax_ReleaseNotes_2updates_2020_1_html.html), 이슈 번호 `MAXX-42278`):
>     *"Fixed issue with changing the casing of existing files during file save and export. When saving or exporting to a new file, the extension of the new file will always be lower case. When saving or exporting to an existent file, the casing of that file name and extension are preserved."*
>   - 참고로 2020.1 이상에서도 이미 대문자 확장자로 존재하는 파일을 덮어쓸 때는 기존 대소문자가 유지됩니다.
> - **3ds Max 2020.1 이전 버전(3ds Max 2020 초기 버전, 2019 이하 등)에서는 여전히 사용 가능합니다.**

- **사용 방법**: 3ds Max에서 스크립트를 실행하거나, 시작 시 자동 적용하려면 3ds Max의 `scripts/Startup` 폴더에 배치합니다.
- 디렉터리의 기존 파일을 일괄 변경하는 도구가 아니라 Export 직후 출력 파일에 대해 동작합니다.

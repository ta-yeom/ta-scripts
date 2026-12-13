# 3DsMAX Scripts 기능 안내

3dsmax 작업 파이프라인을 보조하기 위해 제작·정리한 MAXScript 모음입니다.

- 구성 파일: `_YEOMTOOLS` `.mcr` 3개 (UI 카테고리: `_YEOMTOOLS`), `.ms` 1개

## 스크립트 목록

| 파일 | 버전 | 기능 | 사용 조건·참고 |
| --- | :---: | --- | --- |
| [_YEOMTOOLS-vertexcolor_pallet.mcr](./_YEOMTOOLS-vertexcolor_pallet.mcr) | `v1.1` | 선택 버텍스의 RGB 채널 또는 알파에 프리셋 값을 입력하고 뷰포트 표시를 전환합니다. | Editable Poly 버텍스 하위 선택 모드. `3dsmax Fake Poiyomi HLSL`과 연동해 아웃라인 weight 조절 가능. |
| [_YEOMTOOLS-RemoveKeyFrame.mcr](./_YEOMTOOLS-RemoveKeyFrame.mcr) | `v1.0` | 선택 오브젝트의 하위 애니메이션 컨트롤러를 찾아 프레임 번호의 배수 조건으로 키를 정리합니다. | 활성 구간/사용자 구간과 Keep/Delete 모드를 지원합니다. |
| [_YEOMTOOLS-remove_Attributes.mcr](./_YEOMTOOLS-remove_Attributes.mcr) | `v2.0` | 다중 선택 노드에 연결된 `custAttributes`(사용자 정의 속성)를 역순으로 일괄 삭제합니다. | 일반 오브젝트 속성이나 수정자 스택은 건드리지 않습니다. |
| [FileNameExtensionFix.ms](./FileNameExtensionFix.ms) | - | `#postExport` 콜백을 등록해 Export 완료 직후 출력 파일의 확장자만 소문자로 변경합니다. | **3dsmax 2020.1 Update부터는 불필요**, 이전 버전에서는 여전히 사용 가능 (아래 참고). |

---

## 상세 설명

### 버텍스 컬러 팔레트 (`_YEOMTOOLS-vertexcolor_pallet.mcr` · `v1.1`)

- RGB 중 활성화한 채널만 수정하고 나머지 채널은 기존 버텍스 색상을 유지합니다.
- 알파(`A`) 모드를 켜면 RGB 선택이 해제되며 알파용 맵 채널 `-2`를 수정합니다(RGB는 맵 채널 `0` 사용).
- 프리셋 버튼은 `0`–`1`로 표시되며 내부적으로는 `0`–`255` 범위로 적용됩니다.
- `VC_on` / `VA_on` / `V_OFF` 버튼으로 뷰포트의 버텍스 컬러 / 알파 표시 / 표시 끄기를 전환합니다.
- `baseObject`가 `Editable_Poly`이고 버텍스 하위 선택 모드(`subObjectLevel == 1`)일 때 동작합니다.
- `Shader/3dsmax/ba_outline_vertexalpha.fx`(`3dsmax Fake Poiyomi HLSL`)와 서로 연동해 캐릭터 아웃라인 weight(버텍스 알파) 값을 뷰포트에서 실시간 조절하는 데 사용합니다.

### 키 간격 정리 (`_YEOMTOOLS-RemoveKeyFrame.mcr` · `v1.0`)

선택 오브젝트의 하위 트랙을 재귀적으로 순회하여 키를 정리합니다.

- **Keep (`Y=5`)**: 지정 범위 안에서 0, 5, 10, 15… 프레임의 기존 키만 남깁니다.
- **Delete (`X=2`)**: 지정 범위 안에서 0, 2, 4, 6… 프레임의 기존 키를 삭제합니다.
- 기준은 **시작 프레임으로부터의 간격이 아니라 절대 프레임 번호의 배수**입니다.
- 범위 밖 키는 유지하며, 새 키를 생성하거나 시간을 압축하지 않습니다.
- `with redraw off` 및 `undo` 블록으로 감싸 처리 속도와 실행 취소를 지원합니다.

### 사용자 정의 속성 삭제 (`_YEOMTOOLS-remove_Attributes.mcr` · `v2.0`)

- 기존 단일 오브젝트 삭제 버전(`v1.0`)에서 다중 선택 일괄 삭제 및 노드 유효성 검사(`v2.0`)로 업그레이드한 스크립트입니다.
- 선택한 노드들에 연결된 `custAttributes`를 역순으로 모두 삭제하며, 일반 오브젝트 속성이나 수정자(Modifier) 스택은 건드리지 않습니다.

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

-- Updated: 2026-10-19
-- Version history: 2026-10-19 - Header documentation updated.
macroScript remove_Attributes
category:"_YEOMTOOLS"
ToolTip:"remove_Attributes"
(
    if selection.count == 0 then
    (
        messageBox "오브젝트가 선택되지 않았습니다."
    )
    else
    (
        for obj in selection do
        (
            if isKindOf obj Node then -- 객체가 유효한지 확인
            (
                local attrCount = custAttributes.count obj -- 올바른 속성으로 수정
                for i = attrCount to 1 by -1 do
                (
                    custAttributes.delete obj i
                )
            )
        )
    )
)

--------------------------------------------------------------------------------
-- Script      : _YEOMTOOLS - Remove Custom Attributes
-- Version     : v2.0
-- Author      : Manho Yeom (TA)
-- Category    : _YEOMTOOLS
-- Target      : 3dsmax (Mesh / Bone / Biped)
-- Description : Batch-deletes lingering Custom Attributes (custAttributes) in
--               reverse order from all selected nodes (e.g., after Blender/FBX
--               import) without touching standard properties or modifiers.
-- Updated     : 2026-12-14
-- History     :
--   v1.0 - Initial single-object Custom Attributes cleaner
--   v2.0 - Upgraded to multi-selection batch deletion with node validation
--          and reverse-index safe removal
--------------------------------------------------------------------------------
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

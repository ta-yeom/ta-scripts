--------------------------------------------------------------------------------
-- Script      : _YEOMTOOLS - Vertex Color Pallet
-- Version     : v1.1
-- Author      : Manho Yeom (TA)
-- Category    : _YEOMTOOLS
-- Target      : 3dsmax (Editable Poly / Vertex Sub-Object)
-- Description : Quick R/G/B/A Vertex Color & Vertex Alpha (0-1 preset) painter
--               with viewport VC_on / VA_on / V_OFF display toggles.
--               Works with 3dsmax Fake Poiyomi HLSL for outline weight control.
-- Updated     : 2026-12-14
-- History     :
--   v1.0 - Initial release (Vertex Color / Alpha 0-1 preset palette & viewport toggles)
--   v1.1 - Preserved untouched RGB channels (non-destructive color assembly) &
--          fixed empty map channel fallback to (0,0,0)
--------------------------------------------------------------------------------
macroScript vertexcolor_pallet
    category:"_YEOMTOOLS"
    toolTip:"vertexcolor_pallet"
    icon:#("PolyTools",15)
(
    global lsh_vertexcolor_pallet
    try(destroyDialog lsh_vertexcolor_pallet)catch()

    rollout lsh_vertexcolor_pallet "vertexcolor_pallet" width:175 height:210
    (
        button btn_rToggle "R" pos:[9,28]    width:35 height:25 align:#left
        button btn_gToggle "G" pos:[45,28]  width:35 height:25 align:#left
        button btn_bToggle "B" pos:[81,28]  width:35 height:25 align:#left
        button btn_aToggle "A" pos:[130,28] width:30 height:25 align:#left
        
        button btn_a "0"   pos:[9,59]   width:32 height:25 align:#left
        button btn_b "0.1" pos:[45,59]  width:32 height:25 align:#left
        button btn_c "0.2" pos:[81,59]  width:32 height:25 align:#left

        button btn_d "0.3" pos:[9,86]   width:32 height:25 align:#left
        button btn_e "0.4" pos:[45,86]  width:32 height:25 align:#left
        button btn_f "0.5" pos:[81,86]  width:32 height:25 align:#left

        button btn_g "0.6" pos:[9,111] width:32 height:25 align:#left
        button btn_h "0.7" pos:[45,111]width:32 height:25 align:#left
        button btn_i "0.8" pos:[81,111]width:32 height:25 align:#left

        button btn_j "0.9" pos:[9,136] width:32 height:25 align:#left
        button btn_k "1"   pos:[45,136]width:32 height:25 align:#left

        label lbl1 "vertex color" pos:[9,8] width:90 height:20 align:#left

        button btn_VCon "VC_on" pos:[10,163] width:48 height:40 align:#left
        button btn_VAon "VA_on" pos:[64,163] width:48 height:40 align:#left
        button btn_Voff "V_OFF" pos:[118,163] width:48 height:40 align:#left

        local r_active = false
        local g_active = false
        local b_active = false
        local alpha_active = false

        on btn_rToggle pressed do (
            if alpha_active then ( r_active = false; btn_rToggle.text = "R" )
            else ( r_active = not r_active; btn_rToggle.text = if r_active then "R on" else "R" )
        )

        on btn_gToggle pressed do (
            if alpha_active then ( g_active = false; btn_gToggle.text = "G" )
            else ( g_active = not g_active; btn_gToggle.text = if g_active then "G on" else "G" )
        )

        on btn_bToggle pressed do (
            if alpha_active then ( b_active = false; btn_bToggle.text = "B" )
            else ( b_active = not b_active; btn_bToggle.text = if b_active then "B on" else "B" )
        )

        on btn_aToggle pressed do (
            alpha_active = not alpha_active
            btn_aToggle.text = if alpha_active then "A on" else "A"
            if alpha_active then (
                r_active = g_active = b_active = false
                btn_rToggle.text = "R"; btn_gToggle.text = "G"; btn_bToggle.text = "B"
            )
        )

        ------------------------------------------------------------
        -- ?? 수정 1: 값을 못 읽어오면 흰색이 아니라 무조건 검은색(0,0,0)을 반환하여 인위적 덮어쓰기 방지
        ------------------------------------------------------------
        fn getPolyVertColor obj v chan =
        (
            local curCol = color 0 0 0
            try (
                if polyOp.getMapSupport obj chan then (
                    local fArray = (polyOp.getFacesUsingVert obj v) as array
                    if fArray.count > 0 then (
                        local f = fArray[1]
                        local fV = polyOp.getFaceVerts obj f
                        local mV = polyOp.getMapFace obj chan f
                        local vIdx = findItem fV v
                        if vIdx > 0 then (
                            local pt = polyOp.getMapVert obj chan mV[vIdx]
                            if classOf pt == Point3 or classOf pt == Point4 then (
                                local maxVal = amax #(pt.x, pt.y, pt.z)
                                local mult = if maxVal <= 1.0 then 255.0 else 1.0
                                curCol = color (pt.x * mult) (pt.y * mult) (pt.z * mult)
                            ) else if classOf pt == color then (
                                curCol = pt
                            )
                        )
                    )
                )
            ) catch()
            return curCol
        )

        ------------------------------------------------------------
        -- applyValue 함수
        ------------------------------------------------------------
        fn applyValue val =
        (
            if selection.count > 0 then
            (
                for theNode in selection do
                (
                    local theObj = theNode.baseObject
                    if classOf theObj == Editable_Poly do
                    (
                        local subLev = subObjectLevel
                        if (subLev == 1) then
                        (
                            local selVerts = polyOp.getVertSelection theObj
                            if not selVerts.isEmpty do
                            (
                                if alpha_active then
                                (
                                    if not (polyOp.getMapSupport theObj -2) do (
                                        polyOp.setMapSupport theObj -2 true
                                        try(polyOp.defaultMapFaces theObj -2)catch()
                                    )
                                    for v in selVerts do polyOp.setVertColor theObj -2 v (color val val val)
                                    update theNode
                                )
                                else if (r_active or g_active or b_active) then
                                (
                                    if not (polyOp.getMapSupport theObj 0) do (
                                        polyOp.setMapSupport theObj 0 true
                                        try(polyOp.defaultMapFaces theObj 0)catch()
                                    )
                                    
                                    for v in selVerts do
                                    (
                                        local curCol = getPolyVertColor theObj v 0
                                        
                                        -- ?? 수정 2: 기존 색상을 변형(Mutation)하지 않고, 새로운 컬러를 조립하여 강제 주입
                                        local newR = if r_active then val else curCol.r
                                        local newG = if g_active then val else curCol.g
                                        local newB = if b_active then val else curCol.b
                                        
                                        polyOp.setVertColor theObj 0 v (color newR newG newB)
                                    )
                                    update theNode 
                                )
                            )
                        )
                    )
                )
            )
        )

        on btn_a pressed do applyValue 0
        on btn_b pressed do applyValue 28
        on btn_c pressed do applyValue 51
        on btn_d pressed do applyValue 77
        on btn_e pressed do applyValue 102
        on btn_f pressed do applyValue 128
        on btn_g pressed do applyValue 150
        on btn_h pressed do applyValue 179
        on btn_i pressed do applyValue 204
        on btn_j pressed do applyValue 229
        on btn_k pressed do applyValue 255

        on btn_VCon pressed do (
            if selection.count > 0 do for obj in selection do (
                obj.vertexColorsShaded = on; obj.showVertexColors = on; obj.vertexColorType = 0; obj.vertexColorsShaded = off
            )
        )

        on btn_VAon pressed do (
            if selection.count > 0 do for obj in selection do (
                obj.vertexColorsShaded = on; obj.showVertexColors = on; obj.vertexColorType = 2; obj.vertexColorsShaded = off
            )
        )

        on btn_Voff pressed do (
            if selection.count > 0 do for obj in selection do (
                obj.vertexColorsShaded = on; obj.showVertexColors = off; obj.vertexColorsShaded = off
            )
        )
    )
    createDialog lsh_vertexcolor_pallet
)
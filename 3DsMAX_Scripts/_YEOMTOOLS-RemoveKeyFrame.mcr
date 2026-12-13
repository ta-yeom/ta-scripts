--------------------------------------------------------------------------------
-- Script      : _YEOMTOOLS - Key Sequence Deleter (RemoveKeyFrame)
-- Version     : v1.0
-- Author      : Manho Yeom (TA)
-- Category    : _YEOMTOOLS
-- Target      : 3dsmax (Bone / Biped / General Animated Nodes)
-- Description : Recursively traverses child animation controllers and keeps or
--               deletes keyframes at frame-number multiples within Active or
--               Custom time ranges (ideal for cleanup after Spring Magic bake).
-- Updated     : 2026-12-14
-- History     :
--   v1.0 - Initial release (Active/Custom range, Keep/Delete frame multiples,
--          with redraw off optimization & Undo support)
--------------------------------------------------------------------------------
macroScript RemoveKeyFrame
category:"_YEOMTOOLS"
ToolTip:"removeKeyFrame"
(
    global KeySeqDeleter 
    try(destroyDialog KeySeqDeleter)catch()

    rollout KeySeqDeleter "Key Sequence Deleter" width:280
    (
        group "Time Range" (
            radiobuttons rdo_timeRange "" labels:#("Active Time Segment", "Custom Range") default:1 columns:1 align:#left
            spinner spn_start "Start: " type:#integer range:[-99999,99999,0] enabled:false width:100 align:#center across:2 offset:[0,5]
            spinner spn_end "End: " type:#integer range:[-99999,99999,100] enabled:false width:100 align:#center offset:[0,5]
        )

        group "Action Mode" (
            radiobuttons rdo_actionMode "" labels:#("Do not delete frame (Y) - Keep", "Delete frame (X) - Delete") default:1 columns:1 align:#left
            spinner spn_y "Y Value: " type:#integer range:[1,9999,5] width:100 align:#center across:2 offset:[0,5]
            spinner spn_x "X Value: " type:#integer range:[1,9999,2] enabled:false width:100 align:#center offset:[0,5]
        )

        button btn_active "ACTIVE" width:240 height:35 align:#center offset:[0,10]

        -------------------------------------------------------
        -- 👇 추가된 서명 부분 (우측 하단 정렬, 은은한 회색)
        -------------------------------------------------------
        label lbl_author "Author : manho Y" align:#right offset:[-5, 10] color:(color 150 150 150)

        -- 재귀 탐색 함수 (안전성 유지 + 코드 간결화)
        fn getControllers track ctrlArray = (
            try (
                if track.controller != undefined and track.controller.keys != undefined do (
                    appendIfUnique ctrlArray track.controller
                )
            ) catch()
            try (
                for i = 1 to track.numsubs do getControllers track[i] ctrlArray
            ) catch()
        )

        on rdo_timeRange changed state do (
            spn_start.enabled = (state == 2)
            spn_end.enabled = (state == 2)
        )

        on rdo_actionMode changed state do (
            spn_y.enabled = (state == 1)
            spn_x.enabled = (state == 2)
        )

        on btn_active pressed do (
            if selection.count == 0 do (
                messageBox "스크립트를 적용할 오브젝트를 하나 이상 선택해주세요." title:"알림"
                return ()
            )

            local startF = if rdo_timeRange.state == 1 then animationRange.start.frame as integer else spn_start.value
            local endF = if rdo_timeRange.state == 1 then animationRange.end.frame as integer else spn_end.value

            -- 반복문 진입 전 실행 모드와 타겟 배수값을 미리 계산
            local isKeepMode = (rdo_actionMode.state == 1)
            local targetVal = if isKeepMode then spn_y.value else spn_x.value

            -- 💡 핵심 최적화: 연산 중 뷰포트 새로고침을 꺼서 속도를 극대화
            with redraw off 
            (
                undo "Delete Keys Sequence" on (
                    for obj in selection do (
                        local ctrls = #()
                        for i = 1 to obj.numsubs do getControllers obj[i] ctrls

                        -- where 조건으로 키가 있는 컨트롤러만 빠르게 순회
                        for c in ctrls where c.keys != undefined do (
                            
                            -- 키 삭제로 인한 인덱스 밀림 방지를 위해 역순 탐색
                            for i = c.keys.count to 1 by -1 do (
                                local k = c.keys[i]
                                if k != undefined do (
                                    local kFrame = k.time.frame as integer
                                    
                                    if kFrame >= startF and kFrame <= endF do (
                                        -- 현재 프레임이 배수인지 확인
                                        local isModZero = (mod kFrame targetVal == 0)
                                        
                                        -- Keep 모드면 배수가 아닐 때 삭제, Delete 모드면 배수일 때 삭제
                                        local shouldDelete = if isKeepMode then not isModZero else isModZero
                                        
                                        if shouldDelete do try(deleteKey c i)catch()
                                    )
                                )
                            )
                        )
                    )
                )
            )
            print "Key sequence deletion completed."
        )
    )

    createDialog KeySeqDeleter
)
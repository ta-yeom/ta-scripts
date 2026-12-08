(function main() {
    // 1. 현재 활성화된 컴포지션 검증
    var comp = app.project.activeItem;
    if (!(comp && comp instanceof CompItem)) {
        alert("스프라이트 시트로 만들 ROI 컴포지션을 선택/열어둔 상태에서 실행해 주세요.");
        return;
    }

    var origW = comp.width;
    var origH = comp.height;
    var fps = comp.frameRate;
    var layerCount = comp.numLayers;

    if (layerCount === 0) {
        alert("선택한 컴포지션에 레이어가 없습니다.");
        return;
    }

    // 2. 사용자 입력 대화상자(UI) 생성
    var dialog = new Window("dialog", "Auto High-Res Sprite Sheet Generator & Exporter");
    dialog.orientation = "column";
    dialog.alignChildren = ["fill", "top"];
    dialog.spacing = 10;
    dialog.margins = 16;

    // 정보 패널
    var infoGroup = dialog.add("panel", undefined, "컴포지션 정보");
    infoGroup.orientation = "column";
    infoGroup.alignChildren = ["left", "top"];
    infoGroup.add("statictext", undefined, "대상: " + comp.name);
    infoGroup.add("statictext", undefined, "단일 셀 크기 (ROI): " + origW + " x " + origH + " px");

    // 옵션 설정 패널
    var settingsGroup = dialog.add("panel", undefined, "배치 및 스케일 설정");
    settingsGroup.orientation = "column";
    settingsGroup.alignChildren = ["left", "top"];
    settingsGroup.spacing = 8;

    // 총 프레임 수
    var frameGroup = settingsGroup.add("group");
    frameGroup.add("statictext", undefined, "총 프레임 수: ");
    var frameInput = frameGroup.add("edittext", undefined, layerCount.toString());
    frameInput.characters = 5;

    // 가로 칸 수
    var colGroup = settingsGroup.add("group");
    colGroup.add("statictext", undefined, "가로 개수 (Cols): ");
    var colInput = colGroup.add("edittext", undefined, "4");
    colInput.characters = 5;

    // 세로 칸 수
    var rowGroup = settingsGroup.add("group");
    rowGroup.add("statictext", undefined, "세로 개수 (Rows): ");
    var rowInput = rowGroup.add("edittext", undefined, "3");
    rowInput.characters = 5;

    // 비율 (Scale %)
    var scaleGroup = settingsGroup.add("group");
    scaleGroup.add("statictext", undefined, "크기 스케일 (%):  ");
    var scaleInput = scaleGroup.add("edittext", undefined, "100");
    scaleInput.characters = 5;

    // 실시간 예상 해상도 표시 영역
    var resGroup = settingsGroup.add("group");
    resGroup.add("statictext", undefined, "예상 최종 해상도: ");
    var resOutput = resGroup.add("statictext", undefined, "0 x 0 px");

    function updatePredictedResolution() {
        var c = parseInt(colInput.text, 10);
        var r = parseInt(rowInput.text, 10);
        var s = parseFloat(scaleInput.text);

        if (!isNaN(c) && c > 0 && !isNaN(r) && r > 0 && !isNaN(s) && s > 0) {
            var scaleFactor = s / 100;
            var cellW = origW * scaleFactor;
            var cellH = origH * scaleFactor;
            var sheetW = Math.round(cellW * c);
            var sheetH = Math.round(cellH * r);

            resOutput.text = sheetW + " x " + sheetH + " px";
        } else {
            resOutput.text = "올바른 수치를 입력하세요";
        }
    }

    colInput.onChanging = updatePredictedResolution;
    rowInput.onChanging = updatePredictedResolution;
    scaleInput.onChanging = updatePredictedResolution;

    updatePredictedResolution();

    // 버튼 그룹
    var btnGroup = dialog.add("group");
    btnGroup.alignment = ["center", "bottom"];
    var okBtn = btnGroup.add("button", undefined, "시트 생성 및 PNG 내보내기", { name: "ok" });
    var cancelBtn = btnGroup.add("button", undefined, "취소", { name: "cancel" });

    // 3. 실행 로직
    if (dialog.show() === 1) {
        var totalFrames = parseInt(frameInput.text, 10);
        var cols = parseInt(colInput.text, 10);
        var rows = parseInt(rowInput.text, 10);
        var scale = parseFloat(scaleInput.text);

        if (isNaN(totalFrames) || totalFrames <= 0 || isNaN(cols) || cols <= 0 || isNaN(rows) || rows <= 0 || isNaN(scale) || scale <= 0) {
            alert("올바른 수치를 입력해 주세요.");
            return;
        }

        // 저장할 PNG 파일 경로 지정 팝업
        var saveFile = File.saveDialog("스프라이트 시트 PNG 저장 위치를 선택하세요", "PNG Image:*.png");
        if (!saveFile) return;

        app.beginUndoGroup("Create & Export Auto Sprite Sheet");

        // ★ [핵심 1] 유저가 수동으로 시퀀스 레이어를 하지 않아도, 스크립트가 강제로 1프레임씩 순차 정렬
        for (var k = 1; k <= comp.numLayers; k++) {
            var curLayer = comp.layer(k);
            var fIdx = k - 1;
            var tStart = fIdx / fps;
            var tEnd = (fIdx + 1) / fps;

            curLayer.startTime = tStart;
            curLayer.inPoint = tStart;
            curLayer.outPoint = tEnd;
        }
        comp.duration = Math.max(totalFrames, comp.numLayers) / fps;

        var scaleFactor = scale / 100;
        var cellW = origW * scaleFactor;
        var cellH = origH * scaleFactor;

        var sheetW = Math.round(cellW * cols);
        var sheetH = Math.round(cellH * rows);

        // 스프라이트 시트 컴포지션 생성 (1프레임)
        var sheetComp = app.project.items.addComp(
            comp.name + "_SpriteSheet",
            sheetW,
            sheetH,
            comp.pixelAspect,
            1 / fps,
            fps
        );

        // Grid 배치
        for (var r = 0; r < rows; r++) {
            for (var c = 0; c < cols; c++) {
                var frameIdx = r * cols + c;
                if (frameIdx >= totalFrames) continue;

                var layer = sheetComp.layers.add(comp);

                if (scale !== 100) {
                    layer.property("Transform").property("Scale").setValue([scale, scale]);
                }

                var x = (c * cellW) + (cellW / 2);
                var y = (r * cellH) + (cellH / 2);
                layer.property("Transform").property("Position").setValue([x, y]);

                layer.timeRemapEnabled = true;
                layer.property("Time Remap").expression = "framesToTime(" + frameIdx + ");";
            }
        }

        var finalPath = saveFile.fsName;
        if (!/\.png$/i.test(finalPath)) {
            finalPath = finalPath.replace(/\.[^\.]+$/, "") + ".png";
        }
        var targetFile = new File(finalPath);

        // ★ [핵심 2] PNG Direct Export (1순위: AE 내장 saveFrameToPng 사용)
        var renderSuccess = false;

        if (typeof sheetComp.saveFrameToPng === "function") {
            try {
                sheetComp.saveFrameToPng(0, targetFile);
                renderSuccess = true;
            } catch (e) {
                renderSuccess = false;
            }
        }

        // 내장 함수가 없는 구버전 AE용 Render Queue 백업 로직
        if (!renderSuccess) {
            var rqItem = app.project.renderQueue.items.add(sheetComp);
            var om = rqItem.outputModule(1);

            try { om.format = "PNG Sequence"; } catch (e1) {
                try { om.format = "PNG"; } catch (e2) {}
            }

            var templates = [
                "PNG with Alpha", 
                "PNG 이미지를 알파와 함께", 
                "Lossless with Alpha", 
                "알파가 포함된 무손실",
                "PNG Sequence",
                "PNG"
            ];
            for (var t = 0; t < templates.length; t++) {
                try {
                    om.applyTemplate(templates[t]);
                    break;
                } catch (e) {}
            }

            om.file = targetFile;
            app.project.renderQueue.render();
        }

        app.endUndoGroup();

        // 생성된 파일 검증 및 탐색기 자동 열기
        var actualFile = targetFile;
        if (!actualFile.exists) {
            var seqPath = finalPath.replace(/\.png$/i, "_00000.png");
            var seqFile = new File(seqPath);
            if (seqFile.exists) {
                seqFile.rename(targetFile.name);
                actualFile = targetFile;
            }
        }

        if (actualFile.exists) {
            if ($.os.indexOf("Windows") !== -1) {
                system.callSystem('explorer.exe /select,"' + actualFile.fsName.replace(/\//g, "\\") + '"');
            } else {
                system.callSystem('open -R "' + actualFile.fsName + '"');
            }
            alert("스프라이트 시트 PNG 렌더링 완료!\n저장 파일: " + actualFile.fsName);
        } else if (targetFile.parent.exists) {
            targetFile.parent.execute();
            alert("렌더링이 완료되었습니다. 내보낸 폴더를 확인해 주세요.");
        }
    }
})();
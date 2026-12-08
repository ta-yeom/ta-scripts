(function pasteFromClipboard() {
    var comp = app.project.activeItem;
    if (!(comp && comp instanceof CompItem)) {
        alert("이미지를 붙여넣을 컴포지션을 선택/열어둔 상태에서 실행해 주세요.");
        return;
    }

    // 임시 저장 파일 경로 설정
    var tempFolder = Folder.temp;
    var timeStamp = new Date().getTime();
    var tempFilePath = tempFolder.fsName + "\\ae_clip_" + timeStamp + ".png";
    var escapedPath = tempFilePath.replace(/\\/g, "\\\\");

    // PowerShell을 호출하여 클립보드의 이미지를 PNG 파일로 저장
    var psCommand = 'powershell.exe -NoProfile -Command "' +
        'Add-Type -AssemblyName System.Windows.Forms; ' +
        'Add-Type -AssemblyName System.Drawing; ' +
        'if ([System.Windows.Forms.Clipboard]::ContainsImage()) { ' +
        '    $img = [System.Windows.Forms.Clipboard]::GetImage(); ' +
        '    $img.Save(\'' + escapedPath + '\', [System.Drawing.Imaging.ImageFormat]::Png); ' +
        '    $img.Dispose(); ' +
        '    exit 0; ' +
        '} else { exit 1; }"';

    system.callSystem(psCommand);

    var tempFile = new File(tempFilePath);

    if (tempFile.exists) {
        app.beginUndoGroup("Paste Clipboard Image to Layer");

        // 프로젝트 패널로 파일 가져오기
        var importOpt = new ImportOptions(tempFile);
        var importedItem = app.project.importFile(importOpt);

        // 현재 컴포지션의 최상단 레이어로 추가
        var newLayer = comp.layers.add(importedItem);
        newLayer.moveToBeginning();

        app.endUndoGroup();
    } else {
        alert("클립보드에 복사된 이미지(캡처 데이터)가 없습니다.\n먼저 화면 캡처 후 실행해 주세요.");
    }
})();
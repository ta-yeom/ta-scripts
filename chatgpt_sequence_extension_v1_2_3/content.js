(() => {
  "use strict";

  const ROOT_ID = "cgpt-seq-runner-root";
  if (document.getElementById(ROOT_ID)) return;

  const CONFIG = {
    generationTimeoutMs: 240000,
    requestTurnTimeoutMs: 20000,
    assistantTurnTimeoutMs: 30000,
    sendReadyTimeoutMs: 30000,
    attachSettleMs: 500,
    uploadReadyStableMs: 800,
    frameDelayMs: 1500,
    pollMs: 250,
    assistantWarmupQuarantineMs: 8000,
    minResultElapsedMs: 5000,
    resultImageStableMs: 4000,
    finalReadyStableMs: 3000,
    preFrameIdleTimeoutMs: 60000,
    preFrameIdleStableMs: 1500,
    minResultWidth: 700,
    minResultHeight: 500,
    minResultPixels: 500000,
    correctionForegroundThreshold: 48,
    correctionFeatherStart: 18,
    correctionPreviewMaxItems: 12
  };

  const state = {
    masterFile: null,
    frames: [],
    running: false,
    paused: false,
    stopped: false,
    currentIndex: 0,
    successCount: 0,
    failCount: 0,
    frameTimes: [],
    startedAt: 0,
    folderFileCount: 0,
    manualFileCount: 0,
    inputFileCount: 0,
    ignoredFileCount: 0,
    targetWidth: null,
    targetHeight: null,
    flattenedFrameCache: new Map(),
    layoutCache: new Map(),
    currentLayout: null,
    correctionObjectUrls: [],
    correctionCount: 0,
    savedCount: 0,
    saveFolderName: "ChatGPT_Sequence_Runner/Corrected",
    correctedFrames: [],
    saveInProgress: false,
    lastSavedDownloadId: null,
    folderSelectionFiles: [],
    manualSelectionFiles: [],
    boneFolderSelectionFiles: [],
    boneManualSelectionFiles: [],
    boneFrames: [],
    boneFileCount: 0,
    boneMatchedCount: 0,
    boneMissingCount: 0,
    currentBoneFrame: null,
    userPrompt: "",
    lastConfirmedAssistantTurnKey: null,
    lastConfirmedAt: 0,
  };

  function buildAutoSpatialPrompt() {
    const targetSize = (
      state.targetWidth && state.targetHeight
        ? `${state.targetWidth}x${state.targetHeight}`
        : "the exact same resolution as Image 1"
    );

    const layout = state.currentLayout;
    const layoutBlock = layout ? `
SPATIAL LOCK FROM IMAGE 1 (measured from the source frame):
Canvas: ${layout.canvasWidth}x${layout.canvasHeight}px.
Character outer bounds: left=${layout.left}px, top=${layout.top}px, right=${layout.right}px, bottom=${layout.bottom}px.
Character bounds size: ${layout.width}x${layout.height}px.
Character center: x=${layout.centerX}px, y=${layout.centerY}px.
Normalized bounds: left=${layout.leftPct}%, top=${layout.topPct}%, right=${layout.rightPct}%, bottom=${layout.bottomPct}%.
Keep the entire character inside these same bounds. Match this position and size; do not choose a new placement.
` : "";

    if (state.currentBoneFrame) {
      return `
Edit Image 1 in place. Image 1 is the source frame and must remain the spatial and overall action base.
${layoutBlock}
Keep the exact ${targetSize} canvas from Image 1.
Keep the exact character position, scale, screen occupancy, empty margins, overall action, body height, and ground contact from Image 1.
Do not recenter, resize, zoom, recompose, crop, straighten, lift, or normalize the action.

IMAGE ROLE PRIORITY FOR THIS FRAME:
Image 1 = CURRENT source frame. Use it for canvas placement, overall action, framing, and motion silhouette.
Image 2 = BONE / BIPED pose guide. It is the AUTHORITATIVE structural reference for pelvis orientation, leg identity, leg angles, joint locations, and front/back overlap order.
Image 3 = MASTER CHARACTER. Use it ONLY for character appearance: hairstyle, face, body type, costume design, colors, materials, and art style.

LOWER-BODY BONE PRIORITY — HIGHEST PRIORITY:
For the pelvis and legs, Image 2 overrides any ambiguous visual interpretation from Image 1.
Preserve the anatomical identity of each leg exactly. Do not swap left and right legs. Do not mirror the leg assignment.
Preserve exactly the pelvis direction, hip joint positions, thigh directions, knee positions, knee bend directions, ankle positions, foot directions, and the front/back depth order of both legs from Image 2.
Preserve the screen-space occlusion order of the legs exactly.
If one leg is visually in front of the other in Image 2, that same leg must remain visually in front in the final image.
Where the legs cross or overlap, the foreground leg must occlude the background leg in the same order as Image 2.
Do not reinterpret which leg is closer to the camera.

BIPED COLOR CONVENTION USED BY THIS WORKFLOW:
GREEN leg = the character's anatomical RIGHT LEG.
BLUE leg = the character's anatomical LEFT LEG.
The GREEN RIGHT LEG is the foreground/front leg when Image 2 shows it in front.
The BLUE LEFT LEG is the background/back leg when Image 2 shows it behind.
Do not copy these guide colors into the final character.
Ignore the magenta background and all Biped rendering colors/materials completely.

APPEARANCE RULE:
Use Image 3 only for the character's design, hairstyle, costume, body proportions, skin tone, colors, materials, details, and art style.
Do not copy pose or framing from Image 3.
Do not invent long trailing cloth, ribbons, cape-like pieces, swimsuit tails, or wind-blown costume parts that are not present in Image 3.
If Image 3 has short fitted clothing, keep that clothing short and fitted even if Image 1 contains a long trailing silhouette.

Preserve the head direction and overall action from Image 1, but resolve pelvis, leg joints, left/right leg identity, and leg front/back ordering from Image 2.
White background only. Generate exactly one edited image.
      `.trim();
    }

    return `
Edit Image 1 in place. Image 1 is the source frame and must remain the spatial/pose base.
${layoutBlock}
Keep the exact ${targetSize} canvas from Image 1.
Keep the exact character position, scale, screen occupancy, empty margins, silhouette, body height, pose, and contact with the ground from Image 1.
Do not recenter, resize, zoom, recompose, crop, straighten, lift, or normalize the pose.
If the character in Image 1 is falling, collapsed, tilted, lowered, or lying down, keep that exact state.

Change only the character appearance to match Image 2.
Use Image 2 only for character design, proportions, colors, materials, details, and art style.
Do not copy the pose or framing from Image 2.

Preserve the head direction, leg directions and joint placement, antenna directions, mandible shape, abdomen direction, and overall silhouette from Image 1.

White background only. Generate exactly one edited image.
    `.trim();
  }

  function buildFramePrompt() {
    const autoPrompt = buildAutoSpatialPrompt();
    const userPrompt = String(state.userPrompt || "").trim();
    if (!userPrompt) return autoPrompt;
    return `${autoPrompt}

USER CREATIVE / APPEARANCE INSTRUCTIONS (Korean):
${userPrompt}`.trim();
  }

  function updatePromptPreview() {
    const preview = $("seq-auto-prompt-preview");
    if (!preview) return;
    preview.value = buildFramePrompt();
  }


  const root = document.createElement("section");
  root.id = ROOT_ID;
  root.innerHTML = `
    <div class="seq-titlebar">
      <strong>Sequence Runner v1.2.3</strong>
      <button id="seq-collapse" title="접기">−</button>
    </div>

    <div id="seq-body">
      <label class="seq-label">
        <div class="seq-label-head"><span>🖼️ MASTER CHARACTER</span><span class="seq-click-hint">클릭하여 선택</span></div>
        <input id="seq-master" type="file" accept="image/png,image/jpeg,image/webp">
      </label>

      <label class="seq-label">
        <div class="seq-label-head"><span>📁 PNG SEQUENCE FOLDER</span><span class="seq-click-hint">폴더 선택</span></div>
        <input id="seq-folder" type="file" accept="image/png" webkitdirectory multiple>
      </label>

      <label class="seq-label">
        <div class="seq-label-head"><span>🖼️ PNG FRAME FILES</span><span class="seq-click-hint">개별 PNG 선택 가능</span></div>
        <input id="seq-files" type="file" accept="image/png" multiple>
      </label>

      <label class="seq-label">
        <div class="seq-label-head"><span>🦴 BONE SEQUENCE FOLDER (선택)</span><span class="seq-click-hint">없어도 정상 작동</span></div>
        <input id="seq-bone-folder" type="file" accept="image/png" webkitdirectory multiple>
      </label>

      <label class="seq-label">
        <div class="seq-label-head"><span>🦴 BONE FRAME FILES (선택)</span><span class="seq-click-hint">개별 bone PNG 선택</span></div>
        <input id="seq-bone-files" type="file" accept="image/png" multiple>
      </label>

      <label class="seq-label">
        <div class="seq-label-head"><span>💾 SAVE LOCATION (Downloads 기준)</span><span class="seq-click-hint">경로 입력 / 폴더 열기</span></div>
        <input id="seq-save-folder" type="text" value="ChatGPT_Sequence_Runner/Corrected" spellcheck="false" placeholder="예: MyProject/Ant_Die">
        <div class="seq-inline-buttons">
          <button id="seq-open-save-folder" type="button">📂 OPEN FOLDER</button>
          <button id="seq-save-corrected" type="button" disabled>💾 SAVE CORRECTED (0)</button>
        </div>
      </label>

      <label class="seq-label">
        <div class="seq-label-head"><span>✍️ USER PROMPT (한글 입력 가능)</span><span class="seq-click-hint">외형/스타일/강조사항 입력</span></div>
        <textarea id="seq-user-prompt" rows="6" placeholder="예: 외형과 재질은 MASTER CHARACTER를 따르고, CURRENT의 포즈와 실루엣을 유지해줘."></textarea>
      </label>

      <div class="seq-rule" id="seq-prompt-preview-box">
        <div class="seq-section-head">
          <b>📋 최종 전달 프롬프트 프리뷰 (읽기 전용)</b>
          <button id="seq-prompt-toggle" type="button" title="프롬프트 프리뷰 접기/펼치기">▸</button>
        </div>
        <div id="seq-prompt-preview-panel" style="display:none;">
          <textarea id="seq-auto-prompt-preview" rows="12" readonly></textarea>
        </div>
      </div>

      <div class="seq-stats">
        <div>Selected Files <b id="seq-folder-count">0</b></div>
        <div>PNG Frames <b id="seq-frame-count">0</b></div>
        <div>Bone Files <b id="seq-bone-count">0</b></div>
        <div>Bone Matched <b id="seq-bone-matched">0</b></div>
        <div>Bone Missing <b id="seq-bone-missing">0</b></div>
        <div>Target Size <b id="seq-target-size">-</b></div>
        <div>Current <b id="seq-current">-</b></div>
        <div>Success <b id="seq-success">0</b></div>
        <div>Fail <b id="seq-fail">0</b></div>
        <div>Average <b id="seq-average">-</b></div>
        <div>ETA <b id="seq-eta">-</b></div>
        <div>Ignored <b id="seq-ignored">0</b></div>
      </div>

      <div class="seq-progress-track"><div id="seq-progress-bar"></div></div>
      <div class="seq-state">State: <b id="seq-state-text">IDLE</b></div>

      <div class="seq-buttons">
        <button id="seq-start">START</button>
        <button id="seq-pause" disabled>PAUSE</button>
        <button id="seq-stop" disabled>STOP</button>
      </div>

      <label class="seq-checkbox">
        <input id="seq-stop-on-fail" type="checkbox">
        실패/Timeout 시 즉시 전체 중단
      </label>

      <div class="seq-rule" id="seq-log-box">
        <div class="seq-section-head">
          <b>Log</b>
          <button id="seq-log-toggle" type="button" title="로그 접기/펼치기">▾</button>
        </div>
        <div id="seq-log-panel"><pre id="seq-log"></pre></div>
      </div>

      <div class="seq-rule" id="seq-correction-box">
        <div class="seq-section-head">
          <b>Spatial Correction Preview</b>
          <button id="seq-correction-toggle" type="button" title="보정 이미지 접기/펼치기">▾</button>
        </div>
        <span id="seq-correction-status">아직 보정 결과 없음</span>
        <div id="seq-correction-panel">
          <div id="seq-correction-gallery" style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px;margin-top:8px;"></div>
        </div>
      </div>
    </div>
  `;
  document.documentElement.appendChild(root);

  const $ = (id) => root.querySelector(`#${id}`);
  const masterInput = $("seq-master");
  const folderInput = $("seq-folder");
  const boneFolderInput = $("seq-bone-folder");
  const saveFolderInput = $("seq-save-folder");
  const filesInput = $("seq-files");
  const boneFilesInput = $("seq-bone-files");
  const userPromptInput = $("seq-user-prompt");
  const startButton = $("seq-start");
  const pauseButton = $("seq-pause");
  const stopButton = $("seq-stop");
  const collapseButton = $("seq-collapse");
  const promptToggleButton = $("seq-prompt-toggle");
  const logToggleButton = $("seq-log-toggle");
  const correctionToggleButton = $("seq-correction-toggle");
  const saveCorrectedButton = $("seq-save-corrected");
  const openSaveFolderButton = $("seq-open-save-folder");
  const stopOnFailCheckbox = $("seq-stop-on-fail");
  const logBox = $("seq-log");

  function log(message) {
    const stamp = new Date().toLocaleTimeString("ko-KR", { hour12: false });
    const line = `[${stamp}] ${message}`;
    console.log("[SequenceRunner]", message);
    logBox.textContent += `${line}\n`;
    logBox.scrollTop = logBox.scrollHeight;
  }

  function setRunnerState(text) {
    $("seq-state-text").textContent = text;
  }

  function naturalParts(name) {
    return name.split(/(\d+)/).map((value) => /^\d+$/.test(value) ? Number(value) : value.toLowerCase());
  }

  function naturalCompare(a, b) {
    const aa = naturalParts(a.name);
    const bb = naturalParts(b.name);
    const count = Math.max(aa.length, bb.length);

    for (let i = 0; i < count; i += 1) {
      if (aa[i] === undefined) return -1;
      if (bb[i] === undefined) return 1;
      if (aa[i] === bb[i]) continue;
      if (typeof aa[i] === "number" && typeof bb[i] === "number") return aa[i] - bb[i];
      return String(aa[i]).localeCompare(String(bb[i]));
    }
    return 0;
  }

  function formatDuration(ms) {
    const seconds = Math.max(0, Math.round(ms / 1000));
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const secs = seconds % 60;
    if (hours > 0) return `${hours}h ${minutes}m`;
    if (minutes > 0) return `${minutes}m ${secs}s`;
    return `${secs}s`;
  }

  function normalizeFrameMatchStem(name) {
    return String(name || "")
      .toLowerCase()
      .replace(/\.[^.]+$/, "")
      .replace(/\s*\(\d+\)$/, "")
      .replace(/(^|[_\-\s])(bone|biped|rig|skeleton)(?=$|[_\-\s])/g, "$1")
      .replace(/[_\-\s]+/g, "_")
      .replace(/^_+|_+$/g, "");
  }

  function frameNumberKey(name) {
    const stem = String(name || "").replace(/\.[^.]+$/, "").replace(/\s*\(\d+\)$/, "");
    const matches = stem.match(/\d+/g);
    if (!matches || !matches.length) return "";
    return String(parseInt(matches[matches.length - 1], 10));
  }

  function findBoneFrameForFrame(frame) {
    if (!frame || !state.boneFrames.length) return null;
    const exactKey = normalizeFrameMatchStem(frame.name);
    for (const bone of state.boneFrames) {
      if (normalizeFrameMatchStem(bone.name) === exactKey) return bone;
    }

    const numberKey = frameNumberKey(frame.name);
    if (!numberKey) return null;
    const candidates = state.boneFrames.filter((bone) => frameNumberKey(bone.name) === numberKey);
    return candidates.length === 1 ? candidates[0] : null;
  }

  function refreshBoneMatchStats() {
    state.boneMatchedCount = 0;
    for (const frame of state.frames) {
      if (findBoneFrameForFrame(frame)) state.boneMatchedCount += 1;
    }
    state.boneMissingCount = Math.max(0, state.frames.length - state.boneMatchedCount);
  }

  function updateStats() {
    $("seq-folder-count").textContent = state.inputFileCount;
    $("seq-frame-count").textContent = state.frames.length;
    $("seq-ignored").textContent = state.ignoredFileCount;
    const boneCount = $("seq-bone-count"); if (boneCount) boneCount.textContent = state.boneFileCount;
    const boneMatched = $("seq-bone-matched"); if (boneMatched) boneMatched.textContent = state.boneMatchedCount;
    const boneMissing = $("seq-bone-missing"); if (boneMissing) boneMissing.textContent = state.boneMissingCount;
    $("seq-success").textContent = state.successCount;
    $("seq-fail").textContent = state.failCount;
    $("seq-target-size").textContent = state.targetWidth && state.targetHeight ? `${state.targetWidth}x${state.targetHeight}` : "-";
    $("seq-current").textContent = state.running && state.currentIndex < state.frames.length ? `${state.currentIndex + 1}/${state.frames.length}` : "-";

    const done = state.successCount + state.failCount;
    const percent = state.frames.length > 0 ? Math.min(100, Math.round((done / state.frames.length) * 100)) : 0;
    $("seq-progress-bar").style.width = `${percent}%`;

    if (state.frameTimes.length > 0) {
      const averageMs = state.frameTimes.reduce((a, b) => a + b, 0) / state.frameTimes.length;
      $("seq-average").textContent = `${(averageMs / 1000).toFixed(1)}s`;
      const remaining = Math.max(0, state.frames.length - done);
      $("seq-eta").textContent = formatDuration(averageMs * remaining);
    } else {
      $("seq-average").textContent = "-";
      $("seq-eta").textContent = "-";
    }
  }

  function updateCorrectionStatus() {
    const status = $('seq-correction-status');
    if (!status) return;
    const pending = state.correctedFrames.filter((entry) => !entry.saved).length;
    status.textContent = `보정 완료 ${state.correctionCount} 프레임 / 저장 대기 ${pending} 프레임 / 저장 완료 ${state.savedCount} 프레임`;
  }

  function refreshSaveControls() {
    const pending = state.correctedFrames.filter((entry) => !entry.saved).length;
    if (saveCorrectedButton) {
      saveCorrectedButton.disabled = pending === 0 || state.saveInProgress;
      saveCorrectedButton.textContent = state.saveInProgress
        ? `💾 SAVING... (${pending})`
        : `💾 SAVE CORRECTED (${pending})`;
    }
  }

  async function refreshFramesFromInputs({ logSelection = true } = {}) {
    const folderFiles = [...(state.folderSelectionFiles || [])];
    const manualFiles = [...(state.manualSelectionFiles || [])];
    const allFiles = [...folderFiles, ...manualFiles];
    const unique = [];
    const seen = new Set();

    for (const file of allFiles) {
      const key = `${file.name}__${file.size}__${file.lastModified}`;
      if (seen.has(key)) continue;
      seen.add(key);
      unique.push(file);
    }

    state.folderFileCount = folderFiles.length;
    state.manualFileCount = manualFiles.length;
    state.inputFileCount = unique.length;
    state.frames = unique.filter((file) => file.name.toLowerCase().endsWith('.png')).sort(naturalCompare);
    state.ignoredFileCount = unique.length - state.frames.length;

    const boneFolderFiles = [...(state.boneFolderSelectionFiles || [])];
    const boneManualFiles = [...(state.boneManualSelectionFiles || [])];
    const boneUnique = [];
    const boneSeen = new Set();
    for (const file of [...boneFolderFiles, ...boneManualFiles]) {
      const key = `${file.name}__${file.size}__${file.lastModified}`;
      if (boneSeen.has(key)) continue;
      boneSeen.add(key);
      boneUnique.push(file);
    }
    state.boneFrames = boneUnique.filter((file) => file.name.toLowerCase().endsWith('.png')).sort(naturalCompare);
    state.boneFileCount = state.boneFrames.length;
    refreshBoneMatchStats();

    state.targetWidth = null;
    state.targetHeight = null;
    state.flattenedFrameCache.clear();
    state.layoutCache.clear();
    state.currentLayout = null;

    if (state.frames.length > 0) {
      try {
        const size = await readImageSize(state.frames[0]);
        state.targetWidth = size.width;
        state.targetHeight = size.height;
        if (logSelection) {
          log(`Sequence: ${state.frames.length} PNG`);
          log(`Target size from first PNG: ${state.targetWidth}x${state.targetHeight}`);
          log('CURRENT PNG transparency will be flattened to white opaque before upload.');
        }
      } catch (error) {
        if (logSelection) {
          log(`Sequence: ${state.frames.length} PNG`);
          log(`해상도 읽기 실패: ${String(error?.message || error)}`);
        }
      }
    } else if (logSelection) {
      log('Sequence: 0 PNG');
    }

    if (logSelection) {
      log(`SOURCE SELECTION: folder=${state.folderFileCount} / files=${state.manualFileCount} / unique total=${state.inputFileCount}`);
      if (state.ignoredFileCount > 0) log(`Ignored non-PNG files: ${state.ignoredFileCount}`);
      log(`BONE SELECTION: folder=${state.boneFolderSelectionFiles.length} / files=${state.boneManualSelectionFiles.length} / total=${state.boneFileCount}`);
      log(`BONE MATCHED: ${state.boneMatchedCount} / BONE MISSING: ${state.boneMissingCount}`);
    }

    updateStats();
    updatePromptPreview();
  }

  async function sleep(ms) {
    const step = 100;
    for (let elapsed = 0; elapsed < ms; elapsed += step) {
      if (state.stopped) throw new Error("STOPPED");
      while (state.paused) {
        await new Promise((resolve) => setTimeout(resolve, 150));
        if (state.stopped) throw new Error("STOPPED");
      }
      await new Promise((resolve) => setTimeout(resolve, Math.min(step, ms - elapsed)));
    }
  }

  function getMain() {
    return document.querySelector("main") || document.querySelector('[role="main"]') || document.body;
  }

  function isVisible(element) {
    return Boolean(element && element.isConnected && element.getClientRects().length > 0);
  }

  function getPromptBox() {
    const direct = document.querySelector("#prompt-textarea");
    if (direct && !direct.closest(`#${ROOT_ID}`)) return direct;

    const editables = [...document.querySelectorAll('div[contenteditable="true"]')];
    const editable = editables.find((element) => !element.closest(`#${ROOT_ID}`) && isVisible(element));
    if (editable) return editable;

    const textareas = [...document.querySelectorAll("textarea")];
    return textareas.find((element) => !element.closest(`#${ROOT_ID}`) && isVisible(element)) || null;
  }

  function getSendButton() {
    const selectors = [
      'button[data-testid="send-button"]',
      'button[aria-label="Send prompt"]',
      'button[aria-label*="Send"]',
      'button[aria-label*="전송"]',
    ];
    for (const selector of selectors) {
      const candidates = [...document.querySelectorAll(selector)];
      const found = candidates.find((element) => !element.closest(`#${ROOT_ID}`) && isVisible(element) && !element.disabled);
      if (found) return found;
    }
    return null;
  }

  function getComposerContainer() {
    const box = getPromptBox();
    if (!box) return null;

    const direct = (
      box.closest('[data-testid="composer"]')
      || box.closest('[data-testid*="composer"]')
      || box.closest("form")
    );
    if (direct) return direct;

    // Fallback: prompt box 주변의 작은 범위까지만 사용한다.
    // 페이지 전체 Stop 버튼을 검색하면 과거/다른 UI를 BUSY로 오인할 수 있다.
    let current = box.parentElement;
    for (let i = 0; i < 6 && current; i += 1) {
      if (current.querySelector?.('button[data-testid="send-button"], button[aria-label*="Send"], button[aria-label*="전송"]')) {
        return current;
      }
      current = current.parentElement;
    }

    return box.parentElement || null;
  }

  function getStopGeneratingButton() {
    const composer = getComposerContainer();
    if (!composer) return null;

    const selectors = [
      'button[data-testid="stop-button"]',
      'button[aria-label="Stop generating"]',
      'button[aria-label="Stop streaming"]',
      'button[aria-label*="Stop generating"]',
      'button[aria-label*="Stop streaming"]',
      'button[aria-label*="생성 중지"]',
      'button[aria-label*="응답 중지"]',
    ];

    for (const selector of selectors) {
      const found = [...composer.querySelectorAll(selector)].find(isVisible);
      if (found) return found;
    }

    return null;
  }

  function isComposerUploadBusy() {
    const composer = getComposerContainer();
    if (!composer) return false;

    const busyNodes = [...composer.querySelectorAll(
      '[aria-busy="true"], [data-state="loading"], [data-loading="true"]'
    )];
    if (busyNodes.some(isVisible)) return true;

    const text = String(composer.innerText || composer.textContent || "")
      .replace(/\s+/g, " ")
      .trim()
      .toLowerCase();

    return (
      text.includes("업로드 중")
      || text.includes("업로드하는 중")
      || text.includes("uploading")
    );
  }

  function getChatFileInput() {
    const inputs = [...document.querySelectorAll('input[type="file"]')].filter((input) => !input.closest(`#${ROOT_ID}`));
    if (inputs.length === 0) return null;
    return inputs.find((input) => input.multiple || String(input.accept || "").includes("image")) || inputs[inputs.length - 1];
  }

  async function waitForChatFileInput(timeoutMs = 6000) {
    const started = performance.now();
    while (performance.now() - started < timeoutMs) {
      const input = getChatFileInput();
      if (input) return input;
      await sleep(100);
    }
    throw new Error("ChatGPT 파일 input을 찾지 못했습니다.");
  }

  function getTurnElementForRoleNode(roleNode) {
    if (!roleNode) return null;

    const testTurn = roleNode.closest('[data-testid^="conversation-turn-"]');
    if (testTurn) return testTurn;

    const article = roleNode.closest("article");
    if (article) {
      const roles = [...article.querySelectorAll('[data-message-author-role]')];
      if (roles.length === 1) return article;
    }

    // 마지막 fallback은 role node 근처의 작은 범위까지만 허용한다.
    // v0.2.5/0.2.6처럼 main까지 넓게 올라가면 USER 첨부 이미지를
    // ASSISTANT 결과 이미지로 잘못 소유시키는 문제가 생길 수 있다.
    let current = roleNode;
    for (let i = 0; i < 6; i += 1) {
      const parent = current.parentElement;
      if (!parent) break;
      const roles = [...parent.querySelectorAll('[data-message-author-role]')];
      if (roles.length !== 1 || roles[0] !== roleNode) break;
      current = parent;
    }
    return current;
  }

  function getTurnKey(turnElement, roleNode) {
    if (!turnElement || !roleNode) return null;
    const testId = turnElement.getAttribute("data-testid");
    if (testId && testId.startsWith("conversation-turn-")) return `testid:${testId}`;

    const messageId = (
      roleNode.getAttribute("data-message-id")
      || turnElement.getAttribute("data-message-id")
      || roleNode.closest('[data-message-id]')?.getAttribute("data-message-id")
    );
    if (messageId) return `message:${messageId}`;

    return null;
  }

  function getConversationTurns() {
    const roleNodes = [...getMain().querySelectorAll('[data-message-author-role]')]
      .filter((node) => !node.closest(`#${ROOT_ID}`));

    const seenElements = new Set();
    const turns = [];

    for (const roleNode of roleNodes) {
      const role = roleNode.getAttribute("data-message-author-role");
      if (role !== "user" && role !== "assistant") continue;

      const element = getTurnElementForRoleNode(roleNode);
      if (!element || seenElements.has(element)) continue;
      seenElements.add(element);

      turns.push({
        element,
        roleNode,
        role,
        key: getTurnKey(element, roleNode),
      });
    }

    return turns;
  }

  function getAssistantTurns() {
    return getConversationTurns().filter((turn) => turn.role === "assistant");
  }

  function getAssistantCount() {
    return getAssistantTurns().length;
  }

  function getUserCount() {
    return getConversationTurns().filter((turn) => turn.role === "user").length;
  }

  function captureTurnBaseline() {
    const turns = getConversationTurns();
    return {
      turnCount: turns.length,
      userCount: turns.filter((turn) => turn.role === "user").length,
      assistantCount: turns.filter((turn) => turn.role === "assistant").length,
      turnKeys: new Set(turns.map((turn) => turn.key).filter(Boolean)),
      turnElements: new Set(turns.map((turn) => turn.element)),
    };
  }

  function isTurnNewAgainstBaseline(turn, baseline, indexInCurrentTurns = -1) {
    if (!turn) return false;
    if (turn.key) return !baseline.turnKeys.has(turn.key);
    if (baseline.turnElements.has(turn.element)) return false;

    // key가 없는 구형/fallback DOM에서는 대화의 끝에 새로 추가된 turn만 인정한다.
    return indexInCurrentTurns >= baseline.turnCount;
  }

  function findCurrentTurnIndex(identity, turns) {
    if (!identity) return -1;
    if (identity.key) {
      const byKey = turns.findIndex((turn) => turn.key === identity.key);
      if (byKey >= 0) return byKey;
    }
    return turns.findIndex((turn) => turn.element === identity.element);
  }

  function resolveTurnRecord(identity) {
    if (!identity) return null;

    // IMPORTANT: 이미지 생성 중 ChatGPT가 내부 role node를 잠시 제거하거나
    // 교체해도 outer conversation-turn 자체는 그대로 남는 경우가 있다.
    // v0.2.7은 getConversationTurns()만 다시 스캔했기 때문에 role node가 사라지는
    // 순간 이미 확보한 Assistant turn을 잃어버리고 WAIT_ASSISTANT_REMOUNT에 고착될 수 있었다.

    // 1) stable key가 있으면 role node와 무관하게 outer DOM을 직접 찾는다.
    // React 전환 순간 같은 testid가 잠깐 중복될 수 있으므로 visible한 새 node를 우선한다.
    if (identity.key?.startsWith('testid:')) {
      const testId = identity.key.slice('testid:'.length);
      const matches = [...document.querySelectorAll('[data-testid]')]
        .filter((element) => !element.closest(`#${ROOT_ID}`) && element.getAttribute('data-testid') === testId);
      const direct = matches.find(isVisible) || matches[matches.length - 1] || null;
      if (direct) {
        return {
          ...identity,
          element: direct,
          roleNode: direct.querySelector?.('[data-message-author-role]') || null,
        };
      }
    }

    if (identity.key?.startsWith('message:')) {
      const messageId = identity.key.slice('message:'.length);
      const matches = [...document.querySelectorAll('[data-message-id]')]
        .filter((element) => !element.closest(`#${ROOT_ID}`) && element.getAttribute('data-message-id') === messageId);
      const directRole = matches.find(isVisible) || matches[matches.length - 1] || null;
      if (directRole) {
        const directTurn = getTurnElementForRoleNode(directRole) || directRole;
        return {
          ...identity,
          element: directTurn,
          roleNode: directRole,
        };
      }
    }

    // 2) key 없는 fallback DOM에서는 이미 확보한 outer element가 살아 있으면 그대로 유지한다.
    if (identity.element?.isConnected && !identity.element.closest(`#${ROOT_ID}`)) {
      return {
        ...identity,
        element: identity.element,
        roleNode: identity.roleNode?.isConnected
          ? identity.roleNode
          : identity.element.querySelector?.('[data-message-author-role]') || null,
      };
    }

    // 3) 마지막 fallback은 현재 role 기반 turn 목록에서 같은 identity를 찾는다.
    const turns = getConversationTurns();
    const index = findCurrentTurnIndex(identity, turns);
    return index >= 0 ? turns[index] : null;
  }

  async function waitForNewUserTurnAfterSend(baseline) {
    const started = performance.now();

    while (performance.now() - started < CONFIG.requestTurnTimeoutMs) {
      const turns = getConversationTurns();
      const candidates = turns.filter((turn, index) => (
        turn.role === "user"
        && isTurnNewAgainstBaseline(turn, baseline, index)
      ));

      if (candidates.length > 0) return candidates[candidates.length - 1];

      // data-testid/message-id가 없는 DOM fallback.
      const users = turns.filter((turn) => turn.role === "user");
      if (users.length > baseline.userCount) return users[users.length - 1];

      await sleep(CONFIG.pollMs);
    }

    throw new Error("REQUEST_USER_TURN_TIMEOUT");
  }

  async function waitForAssistantTurnAfterUser(userTurn, baseline) {
    const started = performance.now();

    while (performance.now() - started < CONFIG.assistantTurnTimeoutMs) {
      const turns = getConversationTurns();
      const userIndex = findCurrentTurnIndex(userTurn, turns);

      if (userIndex >= 0) {
        for (let i = userIndex + 1; i < turns.length; i += 1) {
          const turn = turns[i];
          if (turn.role !== "assistant") continue;
          if (!isTurnNewAgainstBaseline(turn, baseline, i)) continue;
          return turn;
        }
      }

      await sleep(CONFIG.pollMs);
    }

    throw new Error("REQUEST_ASSISTANT_TURN_TIMEOUT");
  }

  function getLatestAssistantTurnRecord() {
    const turns = getConversationTurns();
    for (let i = turns.length - 1; i >= 0; i -= 1) {
      if (turns[i].role === "assistant") return turns[i];
    }
    return null;
  }

  function getImageEditMarkerCountIn(container) {
    if (!container) return 0;

    const elements = [...container.querySelectorAll('button, a, [role="button"]')];
    return elements.filter((element) => {
      if (!isVisible(element)) return false;

      const text = (element.innerText || element.textContent || "").trim().toLowerCase();
      const aria = (element.getAttribute("aria-label") || "").trim().toLowerCase();
      const title = (element.getAttribute("title") || "").trim().toLowerCase();

      return (
        text.includes("이미지 편집")
        || text === "편집"
        || text.includes("edit image")
        || aria.includes("이미지 편집")
        || aria.includes("edit image")
        || title.includes("이미지 편집")
        || title.includes("edit image")
      );
    }).length;
  }

  function isLargeResultImage(img) {
    if (!img || !img.isConnected || !img.complete) return false;
    if (img.closest(`#${ROOT_ID}`)) return false;
    if (img.closest('[data-seq-corrected-preview="1"]')) return false;

    const width = Number(img.naturalWidth || 0);
    const height = Number(img.naturalHeight || 0);
    const pixels = width * height;
    const src = String(img.currentSrc || img.src || "");

    if (!src) return false;
    if (src.startsWith("data:image/svg")) return false;
    if (width < CONFIG.minResultWidth) return false;
    if (height < CONFIG.minResultHeight) return false;
    if (pixels < CONFIG.minResultPixels) return false;

    return true;
  }

  function resultImageSignature(img) {
    if (!img) return "";
    return [
      img.currentSrc || img.src || "",
      img.naturalWidth || 0,
      img.naturalHeight || 0,
    ].join("|");
  }

  function getImageSemanticText(img) {
    if (!img) return "";
    const parts = [
      img.getAttribute("alt"),
      img.getAttribute("aria-label"),
      img.getAttribute("title"),
      img.getAttribute("data-testid"),
      img.parentElement?.getAttribute("data-testid"),
    ];
    return parts.filter(Boolean).join(" ").toLowerCase();
  }

  function looksLikeUploadedOrReferenceImage(img) {
    const semantic = getImageSemanticText(img);
    return (
      semantic.includes("uploaded")
      || semantic.includes("upload")
      || semantic.includes("attachment")
      || semantic.includes("첨부")
      || semantic.includes("업로드")
      || semantic.includes("reference image")
      || semantic.includes("참조 이미지")
    );
  }

  function looksLikeGeneratedImage(img) {
    const semantic = getImageSemanticText(img);
    return (
      semantic.includes("generated image")
      || semantic.includes("image generated")
      || semantic.includes("generated-image")
      || semantic.includes("생성된 이미지")
      || semantic.includes("생성 이미지")
      || semantic.includes("결과 이미지")
    );
  }

  function getLargeImagesInTurn(turnElement) {
    if (!turnElement) return [];
    return [...turnElement.querySelectorAll("img")].filter(isLargeResultImage);
  }

  function findLocalImageActionScope(img, turnElement) {
    if (!img || !turnElement) return null;

    let current = img.parentElement;
    for (let i = 0; i < 12 && current; i += 1) {
      if (current === turnElement) break;
      if (getImageEditMarkerCountIn(current) > 0) return current;
      current = current.parentElement;
    }

    // fallback 1: 큰 이미지 wrapper 주변의 형제 액션 영역까지 좁게 확인한다.
    const wrapper = img.parentElement;
    if (wrapper) {
      const parent = wrapper.parentElement;
      if (parent) {
        const siblings = [...parent.children].filter((node) => node !== wrapper);
        const siblingHit = siblings.find((node) => getImageEditMarkerCountIn(node) > 0);
        if (siblingHit) return parent;
      }
    }

    // fallback 2: assistant turn 전체에 큰 이미지가 하나뿐일 때만
    // turn-level 편집 marker와 이미지를 연결한다.
    const largeImages = getLargeImagesInTurn(turnElement);
    if (largeImages.length === 1 && largeImages[0] === img && getImageEditMarkerCountIn(turnElement) > 0) {
      return turnElement;
    }

    return null;
  }

  function hasActiveImageGenerationStatus(turnContainer) {
    if (!turnContainer) return false;

    const text = String(turnContainer.innerText || turnContainer.textContent || "")
      .replace(/\s+/g, " ")
      .trim()
      .toLowerCase();

    const phrases = [
      "더 자세한 이미지를 생성하는 중",
      "이미지를 생성하는 중",
      "이미지 생성 중",
      "이미지를 만드는 중",
      "generating image",
      "creating image",
      "rendering image"
    ];

    if (phrases.some((phrase) => text.includes(phrase))) return true;

    const busyElements = [
      ...turnContainer.querySelectorAll(
        '[aria-busy="true"], [data-state="loading"], [data-loading="true"]'
      )
    ];

    return busyElements.some(isVisible);
  }

  function isPreFrameGenerationBlocked() {
    const latestAssistant = getLatestAssistantTurnRecord();
    if (latestAssistant && hasActiveImageGenerationStatus(latestAssistant.element)) return true;

    const stopButton = getStopGeneratingButton();
    if (!stopButton) return false;

    // 최종 결과를 이미 구조적으로 확인한 같은 Assistant turn이라면
    // 늦게 사라지는 Stop 버튼만으로 다음 프레임을 막지 않는다.
    if (
      latestAssistant
      && state.lastConfirmedAssistantTurnKey
      && latestAssistant.key
      && latestAssistant.key === state.lastConfirmedAssistantTurnKey
      && performance.now() - state.lastConfirmedAt >= 1000
    ) {
      return false;
    }

    return true;
  }

  function classifyFailure(text) {
    const lower = String(text || "").toLowerCase();
    const safetyKeywords = [
      "can't help with that", "can't assist with that", "cannot help with that", "cannot assist with that",
      "안전 정책", "정책상", "도와드릴 수 없습니다", "도움을 드릴 수 없습니다", "부적절한 이미지", "콘텐츠 정책",
    ];
    const transientKeywords = [
      "something went wrong", "there was an error generating", "network error", "문제가 발생했습니다", "오류가 발생했습니다", "다시 시도하세요",
    ];
    if (safetyKeywords.some((keyword) => lower.includes(keyword))) return "safety";
    if (transientKeywords.some((keyword) => lower.includes(keyword))) return "transient";
    return null;
  }

  function isDuplicateUploadDialogVisible() {
    const elements = [...document.querySelectorAll("div, section, dialog")].filter(isVisible);
    return elements.some((element) =>
      String(element.innerText || element.textContent || "").includes("이미 이 파일을 업로드했습니다")
    );
  }

  async function throwIfDuplicateUploadDialogExists() {
    if (!isDuplicateUploadDialogVisible()) return;

    const button = [...document.querySelectorAll("button")]
      .filter((element) => !element.closest(`#${ROOT_ID}`) && isVisible(element))
      .find((element) => {
        const text = String(element.innerText || element.textContent || "").trim().toLowerCase();
        return text === "확인" || text === "ok";
      });

    if (button) {
      button.click();
      await sleep(200);
    }

    // 팝업만 닫고 계속 보내면 MASTER/CURRENT 중 하나가 누락된 상태로
    // 생성 요청을 소비할 수 있으므로 안전하게 전체 중단한다.
    throw new Error("DUPLICATE_UPLOAD_DIALOG");
  }

  async function waitForComposerIdleBeforeFrame() {
    const started = performance.now();
    let idleCandidateAt = null;

    while (performance.now() - started < CONFIG.preFrameIdleTimeoutMs) {
      if (state.stopped) throw new Error("STOPPED");
      while (state.paused) await sleep(150);

      await throwIfDuplicateUploadDialogExists();

      const promptBox = getPromptBox();
      const ready = Boolean(
        promptBox
        && isVisible(promptBox)
        && promptBox.getAttribute("aria-disabled") !== "true"
      );
      const activeGeneration = isPreFrameGenerationBlocked();
      const uploadBusy = isComposerUploadBusy();

      if (!activeGeneration && !uploadBusy && ready) {
        if (idleCandidateAt === null) idleCandidateAt = performance.now();
        if (performance.now() - idleCandidateAt >= CONFIG.preFrameIdleStableMs) return;
      } else {
        idleCandidateAt = null;
      }

      await sleep(CONFIG.pollMs);
    }

    throw new Error("PRE_FRAME_COMPOSER_IDLE_TIMEOUT");
  }

  async function fileToImageBitmap(file) {
    return new Promise((resolve, reject) => {
      const url = URL.createObjectURL(file);
      const img = new Image();
      img.onload = () => {
        URL.revokeObjectURL(url);
        resolve(img);
      };
      img.onerror = () => {
        URL.revokeObjectURL(url);
        reject(new Error(`이미지 로드 실패: ${file.name}`));
      };
      img.src = url;
    });
  }

  async function readImageSize(file) {
    const image = await fileToImageBitmap(file);
    return {
      width: image.naturalWidth || image.width,
      height: image.naturalHeight || image.height,
    };
  }


  function roundPct(value) {
    return Math.round(value * 10) / 10;
  }

  async function measureCharacterLayout(file) {
    const cacheKey = `${file.name}__${file.size}__${file.lastModified}__layout_v1`;
    const cached = state.layoutCache.get(cacheKey);
    if (cached) return cached;

    const img = await fileToImageBitmap(file);
    const width = img.naturalWidth || img.width;
    const height = img.naturalHeight || img.height;

    const canvas = document.createElement("canvas");
    canvas.width = width;
    canvas.height = height;
    const ctx = canvas.getContext("2d", { willReadFrequently: true });
    ctx.clearRect(0, 0, width, height);
    ctx.drawImage(img, 0, 0);

    const imageData = ctx.getImageData(0, 0, width, height);
    const data = imageData.data;
    const pixelCount = width * height;

    // 투명 PNG인지 먼저 판별한다. 투명 픽셀이 충분하면 alpha 자체를 foreground 기준으로 쓴다.
    let transparentCount = 0;
    const sampleStep = Math.max(1, Math.floor(pixelCount / 200000));
    for (let i = 0; i < pixelCount; i += sampleStep) {
      if (data[i * 4 + 3] < 245) transparentCount += 1;
    }
    const sampled = Math.ceil(pixelCount / sampleStep);
    const hasUsefulTransparency = transparentCount / sampled > 0.01;

    let left = width;
    let top = height;
    let right = -1;
    let bottom = -1;

    const isForeground = (r, g, b, a) => {
      if (hasUsefulTransparency) return a >= 24;
      // 이미 흰 배경으로 합성된 PNG도 처리. 밝은 안티앨리어싱은 제외하고 실질적인 캐릭터 픽셀만 잡는다.
      if (a < 24) return false;
      const minC = Math.min(r, g, b);
      const maxC = Math.max(r, g, b);
      const distanceFromWhite = Math.max(255 - r, 255 - g, 255 - b);
      return distanceFromWhite >= 18 || minC < 242 || (maxC - minC) > 10;
    };

    for (let y = 0; y < height; y += 1) {
      for (let x = 0; x < width; x += 1) {
        const idx = (y * width + x) * 4;
        const r = data[idx];
        const g = data[idx + 1];
        const b = data[idx + 2];
        const a = data[idx + 3];
        if (!isForeground(r, g, b, a)) continue;
        if (x < left) left = x;
        if (x > right) right = x;
        if (y < top) top = y;
        if (y > bottom) bottom = y;
      }
    }

    // 검출 실패 시 전체 캔버스 좌표를 넣지 않는다. 잘못된 강제 지시보다 layout block 생략이 안전하다.
    if (right < left || bottom < top) {
      state.layoutCache.set(cacheKey, null);
      return null;
    }

    const boxWidth = right - left + 1;
    const boxHeight = bottom - top + 1;
    const areaRatio = (boxWidth * boxHeight) / (width * height);
    if (areaRatio > 0.92 || boxWidth < 8 || boxHeight < 8) {
      state.layoutCache.set(cacheKey, null);
      return null;
    }

    const layout = {
      canvasWidth: width,
      canvasHeight: height,
      left,
      top,
      right,
      bottom,
      width: boxWidth,
      height: boxHeight,
      centerX: Math.round((left + right) / 2),
      centerY: Math.round((top + bottom) / 2),
      leftPct: roundPct((left / width) * 100),
      topPct: roundPct((top / height) * 100),
      rightPct: roundPct((right / width) * 100),
      bottomPct: roundPct((bottom / height) * 100),
    };

    state.layoutCache.set(cacheKey, layout);
    return layout;
  }


  function clamp01(value) {
    return Math.max(0, Math.min(1, value));
  }

  function estimateCornerBackground(data, width, height) {
    const sampleSize = Math.max(4, Math.min(16, Math.floor(Math.min(width, height) * 0.015)));
    const corners = [
      [0, 0],
      [Math.max(0, width - sampleSize), 0],
      [0, Math.max(0, height - sampleSize)],
      [Math.max(0, width - sampleSize), Math.max(0, height - sampleSize)],
    ];

    let sumR = 0;
    let sumG = 0;
    let sumB = 0;
    let count = 0;

    for (const [sx, sy] of corners) {
      for (let y = sy; y < Math.min(height, sy + sampleSize); y += 1) {
        for (let x = sx; x < Math.min(width, sx + sampleSize); x += 1) {
          const idx = (y * width + x) * 4;
          const a = data[idx + 3];
          if (a < 16) continue;
          sumR += data[idx];
          sumG += data[idx + 1];
          sumB += data[idx + 2];
          count += 1;
        }
      }
    }

    if (!count) return { r: 255, g: 255, b: 255, lum: 255 };
    const r = sumR / count;
    const g = sumG / count;
    const b = sumB / count;
    return { r, g, b, lum: (r + g + b) / 3 };
  }

  function foregroundSignal(r, g, b, a, bg) {
    if (a < 8) return 0;
    const dr = r - bg.r;
    const dg = g - bg.g;
    const db = b - bg.b;
    const distance = Math.sqrt(dr * dr + dg * dg + db * db);
    const lum = (r + g + b) / 3;
    const darkness = Math.max(0, bg.lum - lum);
    const chroma = Math.max(r, g, b) - Math.min(r, g, b);
    return Math.max(distance, darkness * 1.5, chroma * 1.2);
  }

  function detectGeneratedBounds(imageData) {
    const { data, width, height } = imageData;
    const bg = estimateCornerBackground(data, width, height);
    const threshold = CONFIG.correctionForegroundThreshold;

    let left = width;
    let top = height;
    let right = -1;
    let bottom = -1;

    for (let y = 0; y < height; y += 1) {
      for (let x = 0; x < width; x += 1) {
        const idx = (y * width + x) * 4;
        const signal = foregroundSignal(
          data[idx], data[idx + 1], data[idx + 2], data[idx + 3], bg
        );
        if (signal < threshold) continue;
        if (x < left) left = x;
        if (x > right) right = x;
        if (y < top) top = y;
        if (y > bottom) bottom = y;
      }
    }

    if (right < left || bottom < top) return null;
    const boxWidth = right - left + 1;
    const boxHeight = bottom - top + 1;
    const areaRatio = (boxWidth * boxHeight) / (width * height);
    if (boxWidth < 16 || boxHeight < 16 || areaRatio > 0.92) return null;

    return {
      left,
      top,
      right,
      bottom,
      width: boxWidth,
      height: boxHeight,
      background: bg,
    };
  }

  function makeForegroundCutoutCanvas(sourceCanvas, bounds) {
    const ctx = sourceCanvas.getContext('2d', { willReadFrequently: true });
    const imageData = ctx.getImageData(bounds.left, bounds.top, bounds.width, bounds.height);
    const data = imageData.data;
    const bg = bounds.background;
    const featherStart = CONFIG.correctionFeatherStart;
    const fullForeground = CONFIG.correctionForegroundThreshold;

    for (let i = 0; i < data.length; i += 4) {
      const signal = foregroundSignal(data[i], data[i + 1], data[i + 2], data[i + 3], bg);
      const feather = clamp01((signal - featherStart) / Math.max(1, fullForeground - featherStart));
      data[i + 3] = Math.round(data[i + 3] * feather);
    }

    const cutout = document.createElement('canvas');
    cutout.width = bounds.width;
    cutout.height = bounds.height;
    const cutCtx = cutout.getContext('2d');
    cutCtx.putImageData(imageData, 0, 0);
    return cutout;
  }

  async function fetchImageDataUrlViaExtension(url) {
    if (!url) throw new Error('RESULT_IMAGE_URL_EMPTY');

    if (url.startsWith('data:')) return url;

    if (url.startsWith('blob:')) {
      const response = await fetch(url);
      if (!response.ok) throw new Error(`BLOB_FETCH_${response.status}`);
      const blob = await response.blob();
      return await new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve(String(reader.result || ''));
        reader.onerror = () => reject(new Error('BLOB_FILE_READER_FAIL'));
        reader.readAsDataURL(blob);
      });
    }

    return await new Promise((resolve, reject) => {
      if (!chrome?.runtime?.sendMessage) {
        reject(new Error('EXTENSION_MESSAGE_API_UNAVAILABLE'));
        return;
      }
      chrome.runtime.sendMessage({ type: 'SEQ_FETCH_IMAGE_DATA_URL', url }, (response) => {
        if (chrome.runtime.lastError) {
          reject(new Error(`BACKGROUND_FETCH_MESSAGE_FAIL: ${chrome.runtime.lastError.message}`));
          return;
        }
        if (!response?.ok || !response?.dataUrl) {
          reject(new Error(response?.error || 'BACKGROUND_FETCH_FAIL'));
          return;
        }
        resolve(response.dataUrl);
      });
    });
  }

  async function loadImageFromUrl(url) {
    return await new Promise((resolve, reject) => {
      const img = new Image();
      img.onload = () => resolve(img);
      img.onerror = () => reject(new Error('CORRECTION_IMAGE_LOAD_FAIL'));
      img.src = url;
    });
  }

  function normalizeSaveFolderName(value) {
    let raw = String(value || '').trim().replace(/\\/g, '/');
    raw = raw.replace(/^[a-zA-Z]:/, '');
    raw = raw.replace(/^\/+|\/+$/g, '');

    const parts = raw
      .split('/')
      .map((part) => part.trim())
      .filter(Boolean)
      .filter((part) => part !== '.' && part !== '..')
      .map((part) => part.replace(/[<>:\"|?*\x00-\x1F]/g, '_').replace(/[. ]+$/g, ''))
      .filter(Boolean);

    return parts.join('/');
  }

  function applySaveFolderFromUi({ persist = true } = {}) {
    const normalized = normalizeSaveFolderName(saveFolderInput?.value || state.saveFolderName);
    state.saveFolderName = normalized || 'ChatGPT_Sequence_Runner/Corrected';
    if (saveFolderInput) saveFolderInput.value = state.saveFolderName;
    if (persist) {
      try { localStorage.setItem('cgpt-seq-save-folder', state.saveFolderName); } catch (_) {}
    }
    return state.saveFolderName;
  }

  function sanitizeFileStem(name) {
    const stem = String(name || 'frame')
      .replace(/\.[^.]+$/, '')
      .replace(/[^a-zA-Z0-9._-]+/g, '_')
      .replace(/_+/g, '_')
      .replace(/^_+|_+$/g, '');
    return stem || 'frame';
  }

  function blobToDataUrl(blob) {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result || ''));
      reader.onerror = () => reject(new Error('BLOB_TO_DATA_URL_FAIL'));
      reader.readAsDataURL(blob);
    });
  }

  async function saveCorrectedEntry(entry) {
    if (!entry?.blob) throw new Error('SAVE_BLOB_MISSING');
    if (entry.saved) return entry;

    applySaveFolderFromUi();

    const safeStem = sanitizeFileStem(entry.frameName);
    const filename = `${state.saveFolderName}/${safeStem}_corrected.png`;
    const dataUrl = entry.dataUrl || await blobToDataUrl(entry.blob);
    entry.dataUrl = dataUrl;

    const response = await new Promise((resolve, reject) => {
      chrome.runtime.sendMessage({
        type: 'SEQ_SAVE_CORRECTED_IMAGE',
        filename,
        dataUrl,
      }, (response) => {
        if (chrome.runtime.lastError) {
          reject(new Error(`BACKGROUND_SAVE_MESSAGE_FAIL: ${chrome.runtime.lastError.message}`));
          return;
        }
        if (!response?.ok) {
          reject(new Error(response?.error || 'SAVE_RESPONSE_NOT_OK'));
          return;
        }
        resolve(response);
      });
    });

    entry.saved = true;
    entry.savedFilename = filename;
    entry.downloadId = response.downloadId;
    state.lastSavedDownloadId = response.downloadId || state.lastSavedDownloadId;
    state.savedCount = state.correctedFrames.filter((item) => item.saved).length;
    updateCorrectionStatus();
    refreshSaveControls();
    log(`CORRECTED_IMAGE_SAVED: ${filename} | downloadId=${response.downloadId}`);
    return entry;
  }

  async function saveAllCorrectedFrames() {
    if (state.saveInProgress) return;
    if (!state.correctedFrames.length) {
      log('SAVE_SKIPPED: 보정된 이미지가 아직 없습니다.');
      return;
    }

    const pending = state.correctedFrames.filter((entry) => !entry.saved);
    if (!pending.length) {
      log('SAVE_SKIPPED: 저장할 새 보정 이미지가 없습니다.');
      return;
    }

    state.saveInProgress = true;
    refreshSaveControls();
    try {
      log(`SAVE_ALL_START: ${pending.length} frame(s) -> Downloads/${state.saveFolderName}/`);
      for (const entry of pending) {
        await saveCorrectedEntry(entry);
      }
      log(`SAVE_ALL_DONE: ${pending.length} frame(s) saved.`);
    } catch (error) {
      log(`SAVE_ALL_FAIL: ${error?.message || error}`);
      throw error;
    } finally {
      state.saveInProgress = false;
      refreshSaveControls();
      updateCorrectionStatus();
    }
  }

  async function openSaveFolder() {
    return await new Promise((resolve, reject) => {
      chrome.runtime.sendMessage({
        type: 'SEQ_OPEN_SAVE_FOLDER',
        downloadId: state.lastSavedDownloadId || null,
      }, (response) => {
        if (chrome.runtime.lastError) {
          reject(new Error(`OPEN_FOLDER_MESSAGE_FAIL: ${chrome.runtime.lastError.message}`));
          return;
        }
        if (!response?.ok) {
          reject(new Error(response?.error || 'OPEN_FOLDER_RESPONSE_NOT_OK'));
          return;
        }
        log(`OPEN_SAVE_FOLDER: ${response.mode || 'requested'}`);
        resolve(response);
      });
    });
  }

  function addCorrectionPreview(blob, meta) {
    const gallery = $('seq-correction-gallery');
    if (!gallery) return;

    const objectUrl = URL.createObjectURL(blob);
    state.correctionObjectUrls.push(objectUrl);

    const entry = {
      frameName: meta.frameName,
      generatedBounds: meta.generatedBounds,
      targetBounds: meta.targetBounds,
      blob,
      objectUrl,
      saved: false,
      savedFilename: '',
      downloadId: null,
      dataUrl: null,
    };
    state.correctedFrames.push(entry);

    const item = document.createElement('div');
    item.setAttribute('data-seq-corrected-preview', '1');
    item.style.cssText = 'border:1px solid rgba(255,255,255,.12);border-radius:6px;padding:4px;background:rgba(255,255,255,.03);';

    const image = document.createElement('img');
    image.src = objectUrl;
    image.alt = `Corrected ${meta.frameName}`;
    image.style.cssText = 'width:100%;height:auto;display:block;background:white;border-radius:4px;cursor:pointer;';
    image.title = '클릭하면 보정 이미지를 새 탭에서 미리보기';
    image.addEventListener('click', () => window.open(objectUrl, '_blank', 'noopener'));

    const caption = document.createElement('div');
    caption.style.cssText = 'font-size:10px;line-height:1.3;margin-top:3px;word-break:break-all;opacity:.8;';
    caption.textContent = `${meta.frameName} | gen ${meta.generatedBounds.width}x${meta.generatedBounds.height} → src ${meta.targetBounds.width}x${meta.targetBounds.height}`;

    item.appendChild(image);
    item.appendChild(caption);
    gallery.appendChild(item);

    while (gallery.children.length > CONFIG.correctionPreviewMaxItems) {
      gallery.removeChild(gallery.firstElementChild);
    }

    state.correctionCount += 1;
    updateCorrectionStatus();
    refreshSaveControls();
  }

  async function createSpatialCorrectionPreview(resultImage, targetLayout, frameName) {
    if (!resultImage || !targetLayout) throw new Error('CORRECTION_INPUT_MISSING');
    const srcUrl = String(resultImage.currentSrc || resultImage.src || '');
    if (!srcUrl) throw new Error('CORRECTION_RESULT_SRC_MISSING');

    const dataUrl = await fetchImageDataUrlViaExtension(srcUrl);
    const sourceImage = await loadImageFromUrl(dataUrl);
    const sourceWidth = sourceImage.naturalWidth || sourceImage.width;
    const sourceHeight = sourceImage.naturalHeight || sourceImage.height;
    if (!sourceWidth || !sourceHeight) throw new Error('CORRECTION_RESULT_SIZE_INVALID');

    const sourceCanvas = document.createElement('canvas');
    sourceCanvas.width = sourceWidth;
    sourceCanvas.height = sourceHeight;
    const sourceCtx = sourceCanvas.getContext('2d', { willReadFrequently: true });
    sourceCtx.drawImage(sourceImage, 0, 0);

    const sourceData = sourceCtx.getImageData(0, 0, sourceWidth, sourceHeight);
    const generatedBounds = detectGeneratedBounds(sourceData);
    if (!generatedBounds) throw new Error('CORRECTION_GENERATED_BBOX_NOT_FOUND');

    const cutout = makeForegroundCutoutCanvas(sourceCanvas, generatedBounds);
    const targetWidth = targetLayout.canvasWidth || state.targetWidth || sourceWidth;
    const targetHeight = targetLayout.canvasHeight || state.targetHeight || sourceHeight;

    const outputCanvas = document.createElement('canvas');
    outputCanvas.width = targetWidth;
    outputCanvas.height = targetHeight;
    const outCtx = outputCanvas.getContext('2d', { alpha: false });
    outCtx.fillStyle = '#FFFFFF';
    outCtx.fillRect(0, 0, targetWidth, targetHeight);

    // Prototype objective: spatial stability first. X/Y are independently scaled so the
    // corrected foreground occupies the exact CURRENT bounding box.
    outCtx.drawImage(
      cutout,
      0, 0, cutout.width, cutout.height,
      targetLayout.left, targetLayout.top, targetLayout.width, targetLayout.height
    );

    const blob = await new Promise((resolve, reject) => {
      outputCanvas.toBlob((value) => value ? resolve(value) : reject(new Error('CORRECTION_CANVAS_TO_BLOB_FAIL')), 'image/png');
    });

    addCorrectionPreview(blob, {
      frameName,
      generatedBounds,
      targetBounds: targetLayout,
    });


    const sx = targetLayout.width / generatedBounds.width;
    const sy = targetLayout.height / generatedBounds.height;
    log(
      `SPATIAL_CORRECTION: generated bbox=${generatedBounds.left},${generatedBounds.top}-${generatedBounds.right},${generatedBounds.bottom} `
      + `size=${generatedBounds.width}x${generatedBounds.height} -> target bbox=${targetLayout.left},${targetLayout.top}-${targetLayout.right},${targetLayout.bottom} `
      + `size=${targetLayout.width}x${targetLayout.height} scaleX=${sx.toFixed(3)} scaleY=${sy.toFixed(3)}`
    );

    return { generatedBounds, targetLayout, blob };
  }

  async function flattenPngToWhiteOpaque(file) {
    const cacheKey = `${file.name}__${file.size}__${file.lastModified}`;
    const cached = state.flattenedFrameCache.get(cacheKey);
    if (cached) return cached;

    const img = await fileToImageBitmap(file);
    const width = img.naturalWidth || img.width;
    const height = img.naturalHeight || img.height;

    const canvas = document.createElement("canvas");
    canvas.width = width;
    canvas.height = height;

    const ctx = canvas.getContext("2d", { alpha: false });
    ctx.fillStyle = "#FFFFFF";
    ctx.fillRect(0, 0, width, height);
    ctx.drawImage(img, 0, 0);

    const blob = await new Promise((resolve, reject) => {
      canvas.toBlob((result) => {
        if (result) resolve(result);
        else reject(new Error(`흰색 불투명화 실패: ${file.name}`));
      }, "image/png");
    });

    const flattened = new File([blob], file.name, {
      type: "image/png",
      lastModified: file.lastModified,
    });

    state.flattenedFrameCache.set(cacheKey, flattened);
    return flattened;
  }

  async function attachReferenceFiles(masterFile, currentFrame, boneFrame = null) {
    const input = await waitForChatFileInput();
    const dataTransfer = new DataTransfer();
    const flattenedFrame = await flattenPngToWhiteOpaque(currentFrame);

    dataTransfer.items.add(flattenedFrame);
    if (boneFrame) {
      // Bone Priority Mode: CURRENT -> BONE -> MASTER
      dataTransfer.items.add(boneFrame);
      dataTransfer.items.add(masterFile);
    } else {
      // Legacy fallback: CURRENT -> MASTER
      dataTransfer.items.add(masterFile);
    }

    try { input.value = ""; } catch (_) {}

    input.files = dataTransfer.files;
    input.dispatchEvent(new Event("input", { bubbles: true }));
    input.dispatchEvent(new Event("change", { bubbles: true }));

    await sleep(CONFIG.attachSettleMs);

    if (boneFrame) {
      log(`첨부 input 설정 완료 [BONE PRIORITY]: 1=${currentFrame.name} (white opaque), 2=${boneFrame.name} (BONE), 3=MASTER`);
    } else {
      log(`첨부 input 설정 완료: 1=${currentFrame.name} (white opaque), 2=MASTER | BONE=OFF`);
    }
  }

  function setPromptText(text) {
    const box = getPromptBox();
    if (!box) throw new Error("ChatGPT 입력창을 찾지 못했습니다.");

    box.focus();

    if (box instanceof HTMLTextAreaElement || box instanceof HTMLInputElement) {
      const proto = box instanceof HTMLTextAreaElement ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
      const setter = Object.getOwnPropertyDescriptor(proto, "value")?.set;
      if (setter) setter.call(box, text);
      else box.value = text;

      box.dispatchEvent(new InputEvent("input", {
        bubbles: true,
        inputType: "insertText",
        data: text,
      }));
      return;
    }

    box.innerHTML = "";
    box.textContent = text;
    box.dispatchEvent(new InputEvent("input", {
      bubbles: true,
      inputType: "insertText",
      data: text,
    }));
  }

  async function waitForSendReady() {
    const started = performance.now();
    let readySince = null;

    while (performance.now() - started < CONFIG.sendReadyTimeoutMs) {
      await throwIfDuplicateUploadDialogExists();

      const button = getSendButton();
      const uploadBusy = isComposerUploadBusy();

      if (button && !uploadBusy) {
        if (readySince === null) readySince = performance.now();
        if (performance.now() - readySince >= CONFIG.uploadReadyStableMs) return button;
      } else {
        readySince = null;
      }

      await sleep(150);
    }
    throw new Error("SEND_OR_UPLOAD_READY_TIMEOUT");
  }

  function isBusy() {
    return Boolean(getStopGeneratingButton());
  }

  function formatTurnKey(turn) {
    if (!turn) return "-";
    return turn.key || "no-key";
  }

  function formatImageDiagnostic(img) {
    if (!img) return "-";
    const semantic = getImageSemanticText(img).replace(/\s+/g, " ").trim();
    const label = semantic ? semantic.slice(0, 90) : "no-semantic-label";
    return `${img.naturalWidth || 0}x${img.naturalHeight || 0} | ${label}`;
  }

  async function waitGenerationComplete(baseline) {
    const started = performance.now();
    let lastStateLog = "";
    let busySeen = false;
    let busyWasActive = false;
    let busyEndedAfterSeen = false;
    let assistantStatusSeen = false;
    let assistantStatusWasActive = false;
    let assistantStatusEndedAfterSeen = false;
    let generationSignalLogged = false;
    let generationEndLogged = false;
    let transientErrorLogged = false;
    let imageStableSince = null;
    let finalReadySince = null;
    let lastImageSignature = "";
    let mismatchSince = null;
    let lastDiagnosticAt = 0;
    const rejectedLogged = new Set();

    const logStateOnce = (value) => {
      if (lastStateLog !== value) {
        lastStateLog = value;
        setRunnerState(value);
        log(`STATE -> ${value}`);
      }
    };

    const observeBusy = () => {
      const active = isBusy();
      if (active) {
        busySeen = true;
        busyWasActive = true;
      } else if (busySeen && busyWasActive) {
        busyWasActive = false;
        busyEndedAfterSeen = true;
      }
      return active;
    };

    const getLifecycleEnded = () => {
      const anyLifecycleSeen = busySeen || assistantStatusSeen;
      if (!anyLifecycleSeen) return false;

      const busyDone = !busySeen || busyEndedAfterSeen;
      const assistantDone = !assistantStatusSeen || assistantStatusEndedAfterSeen;
      return busyDone && assistantDone;
    };

    logStateOnce("SENT");
    observeBusy();

    // 1) 이번 Send로 실제 USER turn이 생겼는지 먼저 확정한다.
    const userTurn = await waitForNewUserTurnAfterSend(baseline);
    observeBusy();
    log(`REQUEST_USER_TURN: ${formatTurnKey(userTurn)}`);
    logStateOnce("REQUEST_ACCEPTED");

    // 2) 그 USER turn 뒤에 생긴 ASSISTANT turn만 이번 요청의 소유자로 인정한다.
    // 이후 role node가 사라져도 resolveTurnRecord()가 outer conversation-turn을 직접 유지한다.
    const assistantTurnIdentity = await waitForAssistantTurnAfterUser(userTurn, baseline);
    observeBusy();
    log(`REQUEST_ASSISTANT_TURN: ${formatTurnKey(assistantTurnIdentity)}`);
    logStateOnce("NEW_ASSISTANT_TURN");

    const turnBornAt = performance.now();
    const warmupEndsAt = turnBornAt + CONFIG.assistantWarmupQuarantineMs;
    const warmupImageStates = new Map();
    const permanentlyExcludedSignatures = new Set();

    const rememberWarmupImage = (img, turnElement) => {
      const signature = resultImageSignature(img);
      if (!signature) return;
      const previous = warmupImageStates.get(signature) || {
        hadEditMarker: false,
        uploadedLike: false,
      };
      previous.hadEditMarker = previous.hadEditMarker || Boolean(findLocalImageActionScope(img, turnElement));
      previous.uploadedLike = previous.uploadedLike || (
        looksLikeUploadedOrReferenceImage(img) && !looksLikeGeneratedImage(img)
      );
      warmupImageStates.set(signature, previous);
    };

    const initialTurn = resolveTurnRecord(assistantTurnIdentity) || assistantTurnIdentity;
    for (const img of getLargeImagesInTurn(initialTurn.element)) {
      rememberWarmupImage(img, initialTurn.element);
    }
    if (warmupImageStates.size > 0) {
      log(`ASSISTANT_TURN_INITIAL_IMAGES warmup=${warmupImageStates.size}`);
    }

    while (performance.now() - started < CONFIG.generationTimeoutMs) {
      if (state.stopped) throw new Error("STOPPED");
      while (state.paused) await sleep(150);

      await throwIfDuplicateUploadDialogExists();
      const busyNow = observeBusy();

      const elapsed = performance.now() - started;
      const currentTurn = resolveTurnRecord(assistantTurnIdentity);
      if (!currentTurn) {
        logStateOnce("WAIT_ASSISTANT_REMOUNT");
        await sleep(CONFIG.pollMs);
        continue;
      }

      const turnElement = currentTurn.element;
      const turnStatusActive = hasActiveImageGenerationStatus(turnElement);
      if (turnStatusActive) {
        assistantStatusSeen = true;
        assistantStatusWasActive = true;
      } else if (assistantStatusSeen && assistantStatusWasActive) {
        assistantStatusWasActive = false;
        assistantStatusEndedAfterSeen = true;
      }

      const failure = classifyFailure(turnElement.innerText || turnElement.textContent || "");
      if (failure === "safety") throw new Error("SAFETY_BLOCK");
      // ChatGPT 이미지 생성에서는 도중에 "문제가 발생했습니다. 다시 시도하세요"가 잠깐 보이면서도
      // 이미지 tool 결과가 정상 완성되는 경우가 있다. 자동 Retry는 하지 않되, transient 문구만으로
      // 즉시 프레임을 버리지 않고 실제 결과/lifecycle을 끝까지 확인한다.
      if (failure === "transient" && !transientErrorLogged) {
        transientErrorLogged = true;
        log("TRANSIENT_UI_ERROR_SEEN: 결과 이미지가 완성되는지 계속 확인 (자동 Retry 없음)");
      }

      const lifecycleSeen = busySeen || assistantStatusSeen;
      const lifecycleEnded = getLifecycleEnded();

      if (lifecycleSeen && !generationSignalLogged) {
        generationSignalLogged = true;
        log(`GENERATION_SIGNAL: busy=${busySeen ? 1 : 0} turnStatus=${assistantStatusSeen ? 1 : 0}`);
      }
      if (lifecycleEnded && !generationEndLogged) {
        generationEndLogged = true;
        log(`GENERATION_END_SIGNAL: busyEnded=${busyEndedAfterSeen ? 1 : 0} turnStatusEnded=${assistantStatusEndedAfterSeen ? 1 : 0}`);
      }

      const largeImages = getLargeImagesInTurn(turnElement);

      // Assistant turn 직후의 이미지는 CURRENT/Master clone, placeholder,
      // 또는 실제 결과의 초기 preview일 수 있다. 따라서 이 구간에서는
      // 완료 판정을 하지 않고 "초기 상태"만 기록한다.
      if (performance.now() < warmupEndsAt) {
        for (const img of largeImages) rememberWarmupImage(img, turnElement);
        logStateOnce("ASSISTANT_WARMUP");
        await sleep(CONFIG.pollMs);
        continue;
      }

      let resultImage = null;
      const candidates = [];

      for (const img of largeImages) {
        const signature = resultImageSignature(img);
        if (!signature) continue;
        if (permanentlyExcludedSignatures.has(signature)) continue;

        if (looksLikeUploadedOrReferenceImage(img) && !looksLikeGeneratedImage(img)) {
          permanentlyExcludedSignatures.add(signature);
          if (!rejectedLogged.has(signature)) {
            rejectedLogged.add(signature);
            log(`IMAGE_REJECT uploaded/reference | ${formatImageDiagnostic(img)}`);
          }
          continue;
        }

        const actionScope = findLocalImageActionScope(img, turnElement);
        const generatedSemantic = looksLikeGeneratedImage(img);
        if (!actionScope) {
          if (!rejectedLogged.has(signature)) {
            rejectedLogged.add(signature);
            const why = generatedSemantic ? "generated-semantic-but-no-linked-edit-marker" : "no-linked-edit-marker";
            log(`IMAGE_WAIT ${why} | ${formatImageDiagnostic(img)}`);
          }
          continue;
        }

        const warmupState = warmupImageStates.get(signature);
        if (warmupState?.uploadedLike) {
          permanentlyExcludedSignatures.add(signature);
          continue;
        }

        // warmup 때부터 edit marker가 이미 붙어 있던 이미지는 remount/reference일 수 있다.
        // 다만 현재 요청의 Assistant turn 안에서 같은 시그니처가 유지되며 이후 안정화되는 경우는
        // 실제 결과일 수 있으므로 완전 배제하지 않고, 오직 업로드/참조 흔적만 영구 제외한다.

        candidates.push(img);
      }

      if (candidates.length > 0) {
        candidates.sort((a, b) => (
          (b.naturalWidth * b.naturalHeight)
          - (a.naturalWidth * a.naturalHeight)
        ));
        resultImage = candidates[0];
      }

      // 디버그용 저빈도 진단. 다음 UI 변경이 생겨도 어느 조건에서 막혔는지 알 수 있게 한다.
      if (elapsed >= 10000 && performance.now() - lastDiagnosticAt >= 10000) {
        lastDiagnosticAt = performance.now();
        log(
          `DETECTOR_DIAG: turn=1 images=${largeImages.length} candidates=${candidates.length} `
          + `turnEditMarkers=${getImageEditMarkerCountIn(turnElement)} busyNow=${busyNow ? 1 : 0} `
          + `busySeen=${busySeen ? 1 : 0} busyEnded=${busyEndedAfterSeen ? 1 : 0} `
          + `turnStatusNow=${turnStatusActive ? 1 : 0} turnStatusSeen=${assistantStatusSeen ? 1 : 0}`
        );
      }

      if (
        resultImage
        && elapsed >= CONFIG.minResultElapsedMs
      ) {
        const signature = resultImageSignature(resultImage);

        if (signature !== lastImageSignature) {
          lastImageSignature = signature;
          imageStableSince = performance.now();
          finalReadySince = null;
          mismatchSince = null;
          logStateOnce("RESULT_IMAGE_CANDIDATE");
          log(`RESULT CANDIDATE: ${formatImageDiagnostic(resultImage)}`);
        } else if (
          imageStableSince !== null
          && performance.now() - imageStableSince >= CONFIG.resultImageStableMs
        ) {
          const localActionScope = findLocalImageActionScope(resultImage, turnElement);
          const stillLinkedAsResult = Boolean(localActionScope);

          if (!stillLinkedAsResult) {
            finalReadySince = null;
            mismatchSince = null;
            logStateOnce("WAIT_RESULT_EDIT_MARKER");
          } else {
            const width = Number(resultImage.naturalWidth || 0);
            const height = Number(resultImage.naturalHeight || 0);
            const exactTarget = !(
              state.targetWidth
              && state.targetHeight
              && (width !== state.targetWidth || height !== state.targetHeight)
            );

            // ChatGPT 웹 UI의 <img>.naturalWidth / naturalHeight는 최종 생성 파일의
            // 원본 픽셀 해상도가 아니라 화면용 CDN preview 크기일 수 있다.
            // 예: 1600x1200 출력 요청 결과가 DOM에서는 1448x1086으로 노출될 수 있음.
            // 따라서 v1.0부터 DOM preview size mismatch는 완료 실패 조건으로 사용하지 않는다.
            // 목표 해상도 지시는 프롬프트에 계속 유지하고, 여기서는 진단 로그만 남긴다.
            if (!exactTarget && mismatchSince === null) {
              mismatchSince = performance.now();
              log(`PREVIEW SIZE NOTE: DOM=${width}x${height}, prompt target=${state.targetWidth}x${state.targetHeight} (non-fatal)`);
            }

            if (finalReadySince === null) {
              finalReadySince = performance.now();
              logStateOnce("FINAL_READY_CANDIDATE");
              log("FINAL_READY_SIGNAL: linked 이미지 편집 action 확인");
            }

            if (performance.now() - finalReadySince >= CONFIG.finalReadyStableMs) {
              state.lastConfirmedAssistantTurnKey = currentTurn.key || assistantTurnIdentity.key || null;
              state.lastConfirmedAt = performance.now();

              if (state.currentLayout) {
                logStateOnce("SPATIAL_CORRECTION");
                try {
                  const currentFrame = state.frames[state.currentIndex];
                  await createSpatialCorrectionPreview(
                    resultImage,
                    state.currentLayout,
                    currentFrame?.name || `frame_${state.currentIndex + 1}`
                  );
                } catch (correctionError) {
                  log(`SPATIAL_CORRECTION_FAIL: ${correctionError?.message || correctionError}`);
                }
              } else {
                log("SPATIAL_CORRECTION_SKIP: source bbox unavailable");
              }

              logStateOnce("COMPLETE");
              return {
                elapsedMs: performance.now() - started,
                detector: "paired user->assistant outer-turn + linked image-edit action + stable final image + spatial correction preview",
                imageWidth: width,
                imageHeight: height,
                assistantTurnKey: currentTurn.key || assistantTurnIdentity.key || null,
              };
            }
          }
        }
      } else if (lifecycleSeen) {
        const turnMarkerCount = getImageEditMarkerCountIn(turnElement);
        if (turnMarkerCount > 0) {
          logStateOnce("WAIT_RESULT_IMAGE");
        } else {
          logStateOnce("WAIT_RESULT_EDIT_MARKER");
        }
      }

      // transient UI 오류가 있고 생성 lifecycle도 끝났는데 결과 이미지 자체가 전혀 없다면
      // 정상 결과가 없는 명확한 실패로 처리한다. 자동 Retry는 하지 않는다.
      if (
        transientErrorLogged
        && lifecycleEnded
        && elapsed >= 15000
        && largeImages.length === 0
      ) {
        throw new Error("CHATGPT_GENERATION_ERROR_NO_RESULT");
      }

      await sleep(CONFIG.pollMs);
    }

    throw new Error("RESULT_DETECTION_TIMEOUT");
  }

  async function runFrame(index) {
    const frame = state.frames[index];
    if (!frame) throw new Error("Frame 없음");

    log(`${index + 1}/${state.frames.length} ${frame.name}`);
    state.currentBoneFrame = findBoneFrameForFrame(frame);
    log(state.currentBoneFrame
      ? `Reference [BONE PRIORITY]: 1=CURRENT / 2=BONE (${state.currentBoneFrame.name}) / 3=MASTER`
      : "Reference: 1=CURRENT / 2=MASTER | BONE=OFF");

    state.currentLayout = await measureCharacterLayout(frame);
    updatePromptPreview();
    if (state.currentLayout) {
      const l = state.currentLayout;
      log(`SOURCE LAYOUT: bbox=${l.left},${l.top}-${l.right},${l.bottom} size=${l.width}x${l.height} center=${l.centerX},${l.centerY}`);
    } else {
      log("SOURCE LAYOUT: detection unavailable; visual source only");
    }

    await waitForComposerIdleBeforeFrame();

    setRunnerState("ATTACHING");
    await attachReferenceFiles(state.masterFile, frame, state.currentBoneFrame);

    setRunnerState("PROMPT");
    setPromptText(buildFramePrompt());

    const sendButton = await waitForSendReady();

    // Send 직전의 대화 turn 경계만 baseline으로 저장한다.
    // 이미지 src/global DOM baseline은 사용하지 않는다.
    const baseline = captureTurnBaseline();
    log(`TURN BASELINE: turns=${baseline.turnCount} user=${baseline.userCount} assistant=${baseline.assistantCount}`);

    setRunnerState("SEND");
    sendButton.click();

    return await waitGenerationComplete(baseline);
  }

  async function runSequence() {
    if (state.running) return;
    if (!state.masterFile) {
      alert("MASTER CHARACTER 이미지를 선택하세요.");
      return;
    }
    if (!state.frames.length) {
      alert("PNG 시퀀스 폴더 또는 개별 PNG 이미지를 선택하세요.");
      return;
    }

    applySaveFolderFromUi();

    state.running = true;
    state.paused = false;
    state.stopped = false;
    state.currentIndex = 0;
    state.successCount = 0;
    state.failCount = 0;
    state.frameTimes = [];
    state.startedAt = performance.now();
    state.lastConfirmedAssistantTurnKey = null;
    state.lastConfirmedAt = 0;
    state.correctionCount = 0;
    state.savedCount = 0;
    state.saveInProgress = false;
    state.lastSavedDownloadId = null;
    const correctionGallery = $('seq-correction-gallery');
    if (correctionGallery) correctionGallery.innerHTML = '';
    state.correctedFrames = [];
    for (const url of state.correctionObjectUrls) {
      try { URL.revokeObjectURL(url); } catch (_) {}
    }
    state.correctionObjectUrls = [];
    updateCorrectionStatus();
    refreshSaveControls();

    startButton.disabled = true;
    pauseButton.disabled = false;
    stopButton.disabled = false;

    log("================================");
    log(`START | Frames=${state.frames.length}`);
    log("MODE = CURRENT + MASTER; when BONE is matched use CURRENT + BONE + MASTER (Bone Priority Mode)");
    log("CURRENT PREPROCESS = WHITE OPAQUE FLATTEN");
    log("PREVIOUS = OFF");
    log("AUTO RETRY = OFF");
    log(`SAVE = MANUAL AFTER RUN | Downloads/${state.saveFolderName}/`);
    log("COMPLETION = v1.0 stable detector + post-generation bbox spatial correction preview");
    log("GLOBAL LARGE IMG BASELINE = OFF");
    if (state.targetWidth && state.targetHeight) log(`TARGET SIZE = ${state.targetWidth}x${state.targetHeight}`);
    log("================================");

    try {
      for (state.currentIndex = 0; state.currentIndex < state.frames.length; state.currentIndex += 1) {
        if (state.stopped) break;
        updateStats();

        const started = performance.now();
        try {
          const result = await runFrame(state.currentIndex);
          const elapsed = performance.now() - started;
          state.successCount += 1;
          state.frameTimes.push(elapsed);
          log(`완료 ${(elapsed / 1000).toFixed(1)}초 | ${result.detector} | ${result.imageWidth}x${result.imageHeight}`);
          updateStats();
        } catch (error) {
          const code = String(error?.message || error);
          if (code.includes("STOPPED")) throw error;
          state.failCount += 1;
          updateStats();
          setRunnerState("FAILED");
          log(`FRAME FAIL: ${code}`);
          const unsafeToContinue = (
            code.includes("RESULT_DETECTION_TIMEOUT")
            || code.includes("PRE_FRAME_COMPOSER_IDLE_TIMEOUT")
            || code.includes("REQUEST_USER_TURN_TIMEOUT")
            || code.includes("REQUEST_ASSISTANT_TURN_TIMEOUT")
            || code.includes("SEND_OR_UPLOAD_READY_TIMEOUT")
            || code.includes("DUPLICATE_UPLOAD_DIALOG")
            || code.includes("RESULT_SIZE_MISMATCH")
            || code.includes("ChatGPT 파일 input을 찾지 못했습니다")
          );

          if (unsafeToContinue) {
            log("현재 ChatGPT 상태를 확정할 수 없어 안전하게 전체 중단");
            state.stopped = true;
            break;
          }

          if (stopOnFailCheckbox.checked) {
            log("실패 시 중단 옵션 ON -> 시퀀스 종료");
            state.stopped = true;
            break;
          }

          log("명확한 생성 오류 프레임만 건너뜀 -> 다음 프레임");
        }

        if (!state.stopped) {
          setRunnerState("FRAME_SETTLE");
          await sleep(CONFIG.frameDelayMs);
        }
      }
    } catch (error) {
      const code = String(error?.message || error);
      if (!code.includes("STOPPED")) log(`RUN ERROR: ${code}`);
    } finally {
      const elapsed = performance.now() - state.startedAt;
      state.running = false;
      state.paused = false;
      startButton.disabled = false;
      pauseButton.disabled = true;
      stopButton.disabled = true;
      pauseButton.textContent = "PAUSE";
      setRunnerState("IDLE");
      log("================================");
      log(`END | Success=${state.successCount} Fail=${state.failCount} Time=${formatDuration(elapsed)}`);
      log("================================");
      updateStats();
    }
  }

  try {
    const savedFolder = localStorage.getItem('cgpt-seq-save-folder');
    if (savedFolder) state.saveFolderName = normalizeSaveFolderName(savedFolder) || state.saveFolderName;
  } catch (_) {}
  try {
    const savedUserPrompt = localStorage.getItem('cgpt-seq-user-prompt');
    if (typeof savedUserPrompt === 'string') state.userPrompt = savedUserPrompt;
  } catch (_) {}
  if (saveFolderInput) saveFolderInput.value = state.saveFolderName;
  if (userPromptInput) userPromptInput.value = state.userPrompt;
  updatePromptPreview();

  saveFolderInput?.addEventListener('change', () => {
    const folder = applySaveFolderFromUi();
    log(`SAVE SUBFOLDER: Downloads/${folder}/`);
  });

  userPromptInput?.addEventListener('input', () => {
    state.userPrompt = userPromptInput.value || '';
    try { localStorage.setItem('cgpt-seq-user-prompt', state.userPrompt); } catch (_) {}
    updatePromptPreview();
  });

  masterInput.addEventListener("change", () => {
    state.masterFile = masterInput.files?.[0] || null;
    if (state.masterFile) log(`MASTER: ${state.masterFile.name}`);
  });

  folderInput.addEventListener("change", async () => {
    state.folderSelectionFiles = [...(folderInput.files || [])];
    log(`FOLDER INPUT: ${state.folderSelectionFiles.length} file(s)`);
    await refreshFramesFromInputs();
  });

  filesInput?.addEventListener("change", async () => {
    state.manualSelectionFiles = [...(filesInput.files || [])];
    log(`INDIVIDUAL FILE INPUT: ${state.manualSelectionFiles.length} file(s)`);
    await refreshFramesFromInputs();
  });

  boneFolderInput?.addEventListener("change", async () => {
    state.boneFolderSelectionFiles = [...(boneFolderInput.files || [])];
    log(`BONE FOLDER INPUT: ${state.boneFolderSelectionFiles.length} file(s)`);
    await refreshFramesFromInputs();
  });

  boneFilesInput?.addEventListener("change", async () => {
    state.boneManualSelectionFiles = [...(boneFilesInput.files || [])];
    log(`BONE FILE INPUT: ${state.boneManualSelectionFiles.length} file(s)`);
    await refreshFramesFromInputs();
  });

  startButton.addEventListener("click", runSequence);

  pauseButton.addEventListener("click", () => {
    if (!state.running) return;
    state.paused = !state.paused;
    pauseButton.textContent = state.paused ? "RESUME" : "PAUSE";
    log(state.paused ? "PAUSE" : "RESUME");
  });

  stopButton.addEventListener("click", () => {
    state.stopped = true;
    state.paused = false;
    log("STOP 요청");
  });

  collapseButton.addEventListener("click", () => {
    const body = $("seq-body");
    const collapsed = body.style.display === "none";
    body.style.display = collapsed ? "block" : "none";
    collapseButton.textContent = collapsed ? "−" : "+";
  });

  promptToggleButton?.addEventListener("click", () => {
    const panel = $("seq-prompt-preview-panel");
    if (!panel) return;
    const collapsed = panel.style.display === "none";
    panel.style.display = collapsed ? "block" : "none";
    promptToggleButton.textContent = collapsed ? "▾" : "▸";
  });

  logToggleButton?.addEventListener("click", () => {
    const panel = $("seq-log-panel");
    if (!panel) return;
    const collapsed = panel.style.display === "none";
    panel.style.display = collapsed ? "block" : "none";
    logToggleButton.textContent = collapsed ? "▾" : "▸";
  });

  correctionToggleButton?.addEventListener("click", () => {
    const panel = $("seq-correction-panel");
    if (!panel) return;
    const collapsed = panel.style.display === "none";
    panel.style.display = collapsed ? "block" : "none";
    correctionToggleButton.textContent = collapsed ? "▾" : "▸";
  });

  saveCorrectedButton?.addEventListener("click", async () => {
    try {
      await saveAllCorrectedFrames();
    } catch (_) {}
  });

  openSaveFolderButton?.addEventListener("click", async () => {
    try {
      await openSaveFolder();
    } catch (error) {
      log(`OPEN_SAVE_FOLDER_FAIL: ${error?.message || error}`);
    }
  });

  updateStats();
  updateCorrectionStatus();
  refreshSaveControls();
  updatePromptPreview();
  setRunnerState("IDLE");
  log("Extension v1.2.3 loaded.");
})();

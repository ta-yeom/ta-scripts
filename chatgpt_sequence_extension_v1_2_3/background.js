'use strict';

function arrayBufferToBase64(buffer) {
  const bytes = new Uint8Array(buffer);
  const chunkSize = 0x8000;
  let binary = '';
  for (let i = 0; i < bytes.length; i += chunkSize) {
    const chunk = bytes.subarray(i, Math.min(i + chunkSize, bytes.length));
    binary += String.fromCharCode(...chunk);
  }
  return btoa(binary);
}

chrome.runtime.onMessage.addListener((message, _sender, sendResponse) => {
  if (message?.type !== 'SEQ_FETCH_IMAGE_DATA_URL') return false;

  (async () => {
    try {
      const url = String(message.url || '');
      if (!/^https:\/\//i.test(url)) {
        throw new Error('Only HTTPS result image URLs are allowed');
      }

      const response = await fetch(url, {
        method: 'GET',
        credentials: 'include',
        cache: 'no-store',
        redirect: 'follow',
      });

      if (!response.ok) {
        throw new Error(`HTTP_${response.status}`);
      }

      const contentType = response.headers.get('content-type') || 'image/png';
      if (!contentType.toLowerCase().startsWith('image/')) {
        throw new Error(`NOT_IMAGE_${contentType}`);
      }

      const buffer = await response.arrayBuffer();
      if (!buffer.byteLength) throw new Error('EMPTY_IMAGE_RESPONSE');
      if (buffer.byteLength > 25 * 1024 * 1024) throw new Error('IMAGE_TOO_LARGE');

      const base64 = arrayBufferToBase64(buffer);
      sendResponse({
        ok: true,
        dataUrl: `data:${contentType};base64,${base64}`,
      });
    } catch (error) {
      sendResponse({
        ok: false,
        error: error?.message || String(error),
      });
    }
  })();

  return true;
});

chrome.runtime.onMessage.addListener((message, _sender, sendResponse) => {
  if (message?.type !== 'SEQ_SAVE_CORRECTED_IMAGE') return false;

  (async () => {
    try {
      const filename = String(message.filename || '').trim();
      const dataUrl = String(message.dataUrl || '');
      if (!filename) throw new Error('SAVE_FILENAME_MISSING');
      if (!/^data:image\//i.test(dataUrl)) throw new Error('SAVE_DATA_URL_INVALID');

      chrome.downloads.download({
        url: dataUrl,
        filename,
        saveAs: false,
        conflictAction: 'uniquify',
      }, (downloadId) => {
        if (chrome.runtime.lastError) {
          sendResponse({ ok: false, error: chrome.runtime.lastError.message || 'DOWNLOAD_FAILED' });
          return;
        }
        if (typeof downloadId !== 'number') {
          sendResponse({ ok: false, error: 'DOWNLOAD_ID_MISSING' });
          return;
        }
        sendResponse({ ok: true, downloadId });
      });
    } catch (error) {
      sendResponse({ ok: false, error: error?.message || String(error) });
    }
  })();

  return true;
});

chrome.runtime.onMessage.addListener((message, _sender, sendResponse) => {
  if (message?.type !== 'SEQ_OPEN_SAVE_FOLDER') return false;

  try {
    const downloadId = Number(message.downloadId || 0);

    if (downloadId > 0 && typeof chrome.downloads.show === 'function') {
      chrome.downloads.show(downloadId);
      sendResponse({ ok: true, mode: 'show-last-saved-file' });
      return false;
    }

    if (typeof chrome.downloads.showDefaultFolder === 'function') {
      chrome.downloads.showDefaultFolder();
      sendResponse({ ok: true, mode: 'show-default-downloads-folder' });
      return false;
    }

    sendResponse({ ok: false, error: 'OPEN_FOLDER_NOT_SUPPORTED' });
  } catch (error) {
    sendResponse({ ok: false, error: error?.message || String(error) });
  }

  return false;
});

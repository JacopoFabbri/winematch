import { Injectable } from '@angular/core';

/** Longest side of the photo given to the OCR: phone photos are 12+ MP, and more pixels only make it slower. */
const MAX_SIDE = 2000;

/**
 * Reads the text of a label in the browser with Tesseract (WebAssembly): the photo never leaves the device, and
 * nothing is paid per scan. The engine (~4 MB) and the English model (~3 MB, Latin letters, good enough for
 * names on labels) are served by the site itself from /ocr/ and loaded only on the first scan; the browser keeps
 * the model in IndexedDB. Open point (phase 7): a vision provider on the server for the labels the OCR misreads.
 */
@Injectable({ providedIn: 'root' })
export class LabelReader {
  /** The text of the photo (possibly empty); `progress` receives 0-100 while the text is read. */
  async read(photo: Blob, progress: (percent: number) => void): Promise<string> {
    const { createWorker } = await import('tesseract.js');
    const base = document.baseURI;
    const worker = await createWorker('eng', 1, {
      workerPath: new URL('ocr/worker.min.js', base).href,
      corePath: new URL('ocr/core', base).href,
      langPath: new URL('ocr/lang', base).href,
      workerBlobURL: false,
      logger: (message) => {
        if (message.status === 'recognizing text') {
          progress(Math.round(message.progress * 100));
        }
      },
    });
    try {
      const { data } = await worker.recognize(await shrink(photo));
      return data.text.trim();
    } finally {
      await worker.terminate();
    }
  }
}

/** The photo reduced to MAX_SIDE (and turned by its EXIF orientation), or the photo itself if it is small. */
async function shrink(photo: Blob): Promise<Blob> {
  const bitmap = await createImageBitmap(photo, { imageOrientation: 'from-image' });
  try {
    const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));
    if (scale === 1) {
      return photo;
    }
    const canvas = document.createElement('canvas');
    canvas.width = Math.round(bitmap.width * scale);
    canvas.height = Math.round(bitmap.height * scale);
    canvas.getContext('2d')?.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    return await new Promise<Blob>((resolve) => canvas.toBlob((blob) => resolve(blob ?? photo), 'image/png'));
  } finally {
    bitmap.close();
  }
}

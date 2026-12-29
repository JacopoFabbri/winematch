const PREFIX = 'winematch:safety:v1:';
/** Enough for a QR that fills a good part of the photo; larger only costs time. */
const MAX_SIDE = 1200;

/** The safety code as a QR code, black on white in both themes (a scanner needs the contrast). */
export async function safetyQrImage(code: string): Promise<string> {
  const { renderSVG } = await import('uqr');
  return `data:image/svg+xml,${encodeURIComponent(renderSVG(PREFIX + code, { ecc: 'M', border: 2 }))}`;
}

/** The safety code in a photo of the other person's QR; null when there is none. The photo never leaves the browser. */
export async function readSafetyQr(photo: Blob): Promise<string | null> {
  const bitmap = await createImageBitmap(photo, { imageOrientation: 'from-image' });
  const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));
  const width = Math.round(bitmap.width * scale);
  const height = Math.round(bitmap.height * scale);
  const context = new OffscreenCanvas(width, height).getContext('2d');
  if (!context) {
    throw new Error('Canvas 2D not available.');
  }

  context.drawImage(bitmap, 0, 0, width, height);
  bitmap.close();
  return decodeSafetyQr(context.getImageData(0, 0, width, height).data, width, height);
}

export async function decodeSafetyQr(pixels: Uint8ClampedArray, width: number, height: number): Promise<string | null> {
  const { default: jsQR } = await import('jsqr');
  const text = jsQR(pixels, width, height)?.data;
  return text?.startsWith(PREFIX) ? text.slice(PREFIX.length) : null;
}

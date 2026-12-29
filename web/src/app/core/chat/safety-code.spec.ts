import { encode } from 'uqr';
import { groupsOf, safetyCodeOf } from './safety-code';
import { decodeSafetyQr } from './safety-qr';

const ANNA = { userId: 'anna', signaturePublicKey: new Uint8Array([1, 2, 3]) };
const BRUNO = { userId: 'bruno', signaturePublicKey: new Uint8Array([4, 5, 6]) };

function pixelsOf(text: string): { data: Uint8ClampedArray; side: number } {
  const qr = encode(text, { ecc: 'M', border: 4 });
  const scale = 6;
  const side = qr.size * scale;
  const data = new Uint8ClampedArray(side * side * 4).fill(255);
  for (let y = 0; y < side; y++) {
    for (let x = 0; x < side; x++) {
      if (qr.data[Math.floor(y / scale)][Math.floor(x / scale)]) {
        data.set([0, 0, 0], (y * side + x) * 4);
      }
    }
  }
  return { data, side };
}

describe('safety code', () => {
  it('is 60 digits, the same whatever the order of the devices', async () => {
    const code = await safetyCodeOf([ANNA, BRUNO]);

    expect(code).toMatch(/^\d{60}$/);
    expect(await safetyCodeOf([BRUNO, ANNA])).toBe(code);
    expect(groupsOf(code)).toHaveLength(12);
    expect(groupsOf(code).join('')).toBe(code);
  });

  it('changes with a key, its owner or one more device', async () => {
    const codes = await Promise.all([
      safetyCodeOf([ANNA, BRUNO]),
      safetyCodeOf([ANNA, { ...BRUNO, signaturePublicKey: new Uint8Array([4, 5, 7]) }]),
      safetyCodeOf([ANNA, { ...BRUNO, userId: 'carla' }]),
      safetyCodeOf([ANNA, BRUNO, { userId: 'bruno', signaturePublicKey: new Uint8Array([9]) }]),
    ]);

    expect(new Set(codes).size).toBe(4);
  });

  it('is read back from its QR, and other QR codes are not taken for one', async () => {
    const code = await safetyCodeOf([ANNA, BRUNO]);
    const ours = pixelsOf(`winematch:safety:v1:${code}`);
    const other = pixelsOf('https://example.org');

    expect(await decodeSafetyQr(ours.data, ours.side, ours.side)).toBe(code);
    expect(await decodeSafetyQr(other.data, other.side, other.side)).toBeNull();
  });
});

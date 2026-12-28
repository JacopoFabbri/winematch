import { encodeContent, MAX_TEXT_LENGTH, parseContent } from './chat-content';

function bytes(value: unknown): Uint8Array {
  return new TextEncoder().encode(JSON.stringify(value));
}

describe('chat content', () => {
  it('reads back what was encoded', () => {
    const photo = { t: 'photo', fileId: 'f', key: 'k', iv: 'i', width: 10, height: 20, mime: 'image/jpeg' } as const;
    expect(parseContent(encodeContent({ t: 'text', body: 'ciao' }))).toEqual({ t: 'text', body: 'ciao' });
    expect(parseContent(encodeContent(photo))).toEqual(photo);
  });

  it('treats anything unexpected from the other side as unreadable', () => {
    expect(parseContent(new TextEncoder().encode('not json'))).toBeNull();
    expect(parseContent(bytes({ t: 'text', body: 3 }))).toBeNull();
    expect(parseContent(bytes({ t: 'photo', fileId: 'f', key: 'k', iv: 'i', width: 1, height: 1, mime: 'text/html' }))).toBeNull();
    expect(parseContent(bytes({ t: 'video' }))).toBeNull();
  });

  it('keeps only known fields and cuts long texts', () => {
    const parsed = parseContent(bytes({ t: 'text', body: 'x'.repeat(MAX_TEXT_LENGTH + 10), extra: '<script>' }));
    expect(parsed).toEqual({ t: 'text', body: 'x'.repeat(MAX_TEXT_LENGTH) });
  });
});

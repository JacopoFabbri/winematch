/** A device of the chat's MLS group: whose it is and the key it signs with. */
export interface GroupDevice {
  readonly userId: string;
  readonly signaturePublicKey: Uint8Array;
}

const DOMAIN = 'winematch safety code v1';
const GROUPS = 12;
const BYTES_PER_GROUP = 5;
const DIGITS_PER_GROUP = 5;

/**
 * The code two people compare to know nobody sits between them: 60 digits (about 199 bits) from the signature keys of
 * every device in the group, the same on both sides because the group is the same. It is computed from the keys the
 * messages are really encrypted for, not from the server's device list. Any device added, removed or replaced
 * changes it, on either side.
 */
export async function safetyCodeOf(devices: readonly GroupDevice[]): Promise<string> {
  const encoder = new TextEncoder();
  const entries = devices.map((d) => `${d.userId}\n${hexOf(d.signaturePublicKey)}`).sort(byCodeUnits);
  // JSON of plain strings: no two different lists give the same bytes.
  const input = encoder.encode(JSON.stringify([DOMAIN, ...entries]));
  const hash = new Uint8Array(await crypto.subtle.digest('SHA-512', input));
  let code = '';
  for (let group = 0; group < GROUPS; group++) {
    let value = 0;
    for (let i = 0; i < BYTES_PER_GROUP; i++) {
      value = value * 256 + hash[group * BYTES_PER_GROUP + i];
    }

    code += String(value % 10 ** DIGITS_PER_GROUP).padStart(DIGITS_PER_GROUP, '0');
  }

  return code;
}

/** Groups of five digits, easy to read aloud. */
export function groupsOf(code: string): readonly string[] {
  return code.match(/.{1,5}/g) ?? [];
}

function hexOf(bytes: Uint8Array): string {
  return Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join('');
}

/** Not localeCompare: both sides must sort the same way whatever their language. */
function byCodeUnits(a: string, b: string): number {
  return a < b ? -1 : a > b ? 1 : 0;
}

import { EventAnswer } from '../api/events.models';

export const ANSWER_LABELS: Readonly<Record<EventAnswer, string>> = {
  Going: $localize`:@@event.going:Partecipo`,
  Maybe: $localize`:@@event.maybe:Forse`,
  NotGoing: $localize`:@@event.notGoing:Non partecipo`,
};

export const EVENT_ANSWERS: readonly EventAnswer[] = ['Going', 'Maybe', 'NotGoing'];

/** "sab 1 mar 2027, 19:00 – 22:00", or with both dates when the event ends on another day. */
export function eventWhen(startsAt: string, endsAt: string | null, locale: string): string {
  const start = new Date(startsAt);
  const full = new Intl.DateTimeFormat(locale, { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' });
  if (!endsAt) {
    return full.format(start);
  }
  const end = new Date(endsAt);
  const sameDay = start.toDateString() === end.toDateString();
  const endFormat = sameDay ? new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit' }) : full;
  return `${full.format(start)} – ${endFormat.format(end)}`;
}

/** The value of an <input type="datetime-local"> for an ISO date, in the browser's time zone. */
export function toLocalInput(iso: string | null): string {
  if (!iso) {
    return '';
  }
  const date = new Date(iso);
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 16);
}

/** An <input type="datetime-local"> value (browser time zone) as an ISO date with offset; empty is null. */
export function fromLocalInput(value: string): string | null {
  return value ? new Date(value).toISOString() : null;
}

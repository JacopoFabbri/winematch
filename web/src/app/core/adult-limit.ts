/** Latest birth date of an adult today (yyyy-mm-dd): the date pickers do not offer later days. */
export function adultLimit(): string {
  const today = new Date();
  const limit = new Date(Date.UTC(today.getFullYear() - 18, today.getMonth(), today.getDate()));
  return limit.toISOString().slice(0, 10);
}

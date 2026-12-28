import { countries, countryName } from './countries';

describe('countries', () => {
  it('names the countries in the language of the build, sorted by name', () => {
    const list = countries('it');
    expect(list.find((c) => c.code === 'DE')?.name).toBe('Germania');
    const names = list.map((c) => c.name);
    expect(names).toEqual([...names].sort((a, b) => a.localeCompare(b, 'it')));
  });

  it('falls back to the code for an unknown one', () => {
    expect(countryName('IT', 'en')).toBe('Italy');
    expect(countryName('not-a-code', 'en')).toBe('not-a-code');
  });
});

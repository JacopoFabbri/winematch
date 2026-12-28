import { drinkDetails } from './drink-labels';

describe('drink labels', () => {
  it('joins the details that are present', () => {
    expect(drinkDetails({ producer: 'Gaja', style: null, country: 'IT' })).toBe('Gaja · IT');
  });

  it('is empty without details', () => {
    expect(drinkDetails({ producer: null, style: null, country: null })).toBe('');
  });
});

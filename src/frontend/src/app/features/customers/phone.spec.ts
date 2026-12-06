import { formatPhone, normalizePhone } from './phone';

describe('phone', () => {
  // CustomerTests in the API has the same examples.
  it('keeps the area code and the number, as the API stores them', () => {
    expect(normalizePhone('5133334444')).toBe('5133334444');
    expect(normalizePhone('(51) 3333-4444')).toBe('5133334444');
    expect(normalizePhone('051 99999 0000')).toBe('51999990000');
    expect(normalizePhone('+55 51 99999-0000')).toBe('51999990000');
    expect(normalizePhone('55 51 3333 4444')).toBe('5133334444');
  });

  it('rejects a number without area code or with other characters', () => {
    expect(normalizePhone('99999-0000')).toBeNull();
    expect(normalizePhone('(51) 99999-00000')).toBeNull();
    expect(normalizePhone('(00) 9999-0000')).toBeNull();
    expect(normalizePhone('51 9999a0000')).toBeNull();
    expect(normalizePhone('51/99999-0000')).toBeNull();
  });

  it('shows mobile and landline numbers the way people write them', () => {
    expect(formatPhone('51999990000')).toBe('(51) 99999-0000');
    expect(formatPhone('5133334444')).toBe('(51) 3333-4444');
    expect(formatPhone(null)).toBe('');
  });
});

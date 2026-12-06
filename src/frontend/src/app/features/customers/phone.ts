// Mirrors Customer.NormalizePhone in the API. Nothing keeps the two in sync automatically.

import { AbstractControl, ValidationErrors } from '@angular/forms';

const SEPARATORS = /[\s().+-]/g;

/**
 * The area code and the number, as the API stores them, or null when the text is not a Brazilian
 * phone. Accepts spaces, parentheses, hyphens, the country code and a leading zero.
 */
export function normalizePhone(phone: string): string | null {
  let digits = phone.replace(SEPARATORS, '');
  if (!/^\d+$/.test(digits)) {
    return null;
  }

  if ((digits.length === 12 || digits.length === 13) && digits.startsWith('55')) {
    digits = digits.slice(2);
  } else if ((digits.length === 11 || digits.length === 12) && digits.startsWith('0')) {
    digits = digits.slice(1);
  }

  return (digits.length === 10 || digits.length === 11) && !digits.startsWith('0') ? digits : null;
}

/**
 * Puts the area code in parentheses and separates the last four digits. Anything else is shown as
 * it is.
 */
export function formatPhone(digits: string | null): string {
  if (!digits || !/^\d{10,11}$/.test(digits)) {
    return digits ?? '';
  }

  const areaCode = digits.slice(0, 2);
  const number = digits.slice(2);
  const split = number.length - 4;
  return `(${areaCode}) ${number.slice(0, split)}-${number.slice(split)}`;
}

/** An empty field is fine; anything typed must be a phone with area code. */
export function phoneValidator(control: AbstractControl<string | null>): ValidationErrors | null {
  const value = control.value?.trim() ?? '';
  return value === '' || normalizePhone(value) !== null ? null : { phoneFormat: true };
}

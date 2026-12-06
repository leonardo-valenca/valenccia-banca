import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

// Mirrors Identity's PasswordOptions in Infrastructure/DependencyInjection.cs, so the rule is shown
// before the request is sent. Nothing keeps the two in sync automatically.
export const strongPasswordValidator: ValidatorFn = (
  control: AbstractControl,
): ValidationErrors | null => {
  const value = control.value as string;
  if (!value) {
    return null;
  }

  const isValid =
    value.length >= 8 &&
    value.length <= 128 &&
    /[A-Z]/.test(value) &&
    /[a-z]/.test(value) &&
    /[0-9]/.test(value) &&
    /[^A-Za-z0-9]/.test(value);

  return isValid ? null : { weakPassword: true };
};

export function passwordsMatchValidator(passwordField: string, confirmField: string): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const password = group.get(passwordField)?.value;
    const confirmPassword = group.get(confirmField)?.value;

    return password === confirmPassword ? null : { passwordsMismatch: true };
  };
}

// Mirrors the NotEqual rule in ChangePasswordCommandValidator.
export function passwordsDifferentValidator(currentField: string, newField: string): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const currentPassword = group.get(currentField)?.value;
    const newPassword = group.get(newField)?.value;

    return currentPassword && newPassword && currentPassword === newPassword
      ? { samePassword: true }
      : null;
  };
}

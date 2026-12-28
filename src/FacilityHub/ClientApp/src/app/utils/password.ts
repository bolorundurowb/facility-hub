export const passwordRegex = /^(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d\s]).{8,}$/;

export const passwordHelpText =
  'Use at least 8 characters, including a capital letter, a number and a special character.';

export interface PasswordChecks {
  length: boolean;
  capital: boolean;
  number: boolean;
  special: boolean;
}

export function getPasswordChecks(password?: string): PasswordChecks {
  const value = password ?? '';

  return {
    length: value.length >= 8,
    capital: /[A-Z]/.test(value),
    number: /\d/.test(value),
    special: /[^a-zA-Z\d\s]/.test(value),
  };
}

export function passwordMeetsRules(password?: string): boolean {
  return !!password && passwordRegex.test(password);
}

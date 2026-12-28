export function getUserDisplayName(user: { firstName?: string | null; lastName?: string | null; emailAddress?: string | null } | null | undefined): string {
  const firstName = normaliseNamePart(user?.firstName);
  const lastName = normaliseNamePart(user?.lastName);
  const fullName = `${firstName} ${lastName}`.trim();

  if (fullName) {
    return fullName;
  }

  return (user?.emailAddress ?? '').trim();
}

function normaliseNamePart(value?: string | null): string {
  const trimmed = (value ?? '').trim();

  if (!trimmed || trimmed.toLowerCase() === 'null') {
    return '';
  }

  return trimmed;
}

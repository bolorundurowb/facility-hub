const dateFormatter = createFormatter({
  day: 'numeric',
  month: 'short',
  year: 'numeric',
});

const timeFormatter = createFormatter({
  hour: 'numeric',
  minute: '2-digit',
  hour12: true,
});

export function formatDate(value?: string | Date | null): string {
  const date = toDate(value);
  return date ? dateFormatter.format(date) : '';
}

export function formatDateTime(value?: string | Date | null): string {
  const date = toDate(value);

  if (!date) {
    return '';
  }

  return `${dateFormatter.format(date)}, ${timeFormatter.format(date).toLowerCase()}`;
}

function createFormatter(options: Intl.DateTimeFormatOptions): Intl.DateTimeFormat {
  try {
    return new Intl.DateTimeFormat('en-NG', options);
  } catch {
    return new Intl.DateTimeFormat('en-GB', options);
  }
}

function toDate(value?: string | Date | null): Date | null {
  if (!value) {
    return null;
  }

  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? null : date;
}

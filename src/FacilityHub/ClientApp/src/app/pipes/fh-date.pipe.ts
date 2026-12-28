import { Pipe, PipeTransform } from '@angular/core';
import { formatDate, formatDateTime } from '../utils/dates';

@Pipe({
  name: 'fhDate',
  standalone: false
})
export class FhDatePipe implements PipeTransform {
  transform(value?: string | Date | null, includeTime = false): string {
    return includeTime ? formatDateTime(value) : formatDate(value);
  }
}
